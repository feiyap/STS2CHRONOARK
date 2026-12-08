using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Audio;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Powers;

/// <summary>
/// 统一「痛苦伤害」结算服务：
/// - 对非攻击类痛苦伤害（日炎、灼烧、出血、残暴的痛苦、舞动的草叶）统一触发紫色伤害跳字与《超时空方舟》原版痛苦伤害音效。
/// </summary>
internal static class PainDamageService
{
    private const string PainSfxResPath = $"{Entry.ResPath}/audio/pain_damage.wav";
    internal const string PainVfxMetaKey = "chrono_ark_pain_damage";

    private static int _painScopeDepth;
    private static string? _resolvedAudioDiskPath;
    private static bool _audioExtractAttempted;

    internal static bool IsDealingPainDamage => _painScopeDepth > 0;

    internal static async Task DealPainDamageAsync(
        PlayerChoiceContext choiceContext,
        Creature target,
        decimal amount,
        Creature? dealer = null)
    {
        if (amount <= 0m || target.IsDead)
            return;

        PlayPainDamageSfx();

        _painScopeDepth++;
        try
        {
            await CreatureCmd.Damage(
                choiceContext,
                target,
                amount,
                ValueProp.Unblockable | ValueProp.Unpowered,
                dealer,
                null,
                null);
        }
        finally
        {
            _painScopeDepth--;
        }
    }

    internal static void PlayPainDamageSfx()
    {
        if (NonInteractiveMode.IsActive || CombatManager.Instance.IsEnding)
            return;

        try
        {
            var diskPath = EnsurePainSfxOnDisk();
            if (!string.IsNullOrWhiteSpace(diskPath))
            {
                var settings = SaveManager.Instance.SettingsSave;
                var volume = Math.Clamp(settings.VolumeMaster * settings.VolumeSfx * 1.25f, 0f, 1f);
                if (volume <= 0.001f)
                    return;

                var result = GameAudioService.Shared.PlayOneShot(
                    AudioSource.File(diskPath),
                    new AudioPlaybackOptions
                    {
                        Volume = volume,
                        Scope = AudioLifecycleScope.Room,
                        CooldownMs = 45,
                        DebugName = "chrono_ark_pain_damage"
                    });

                if (result.Status is AudioPlayStatus.Started or AudioPlayStatus.SkippedCooldown)
                    return;
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"播放原版痛苦伤害音效失败，将回退至原版音效: {ex.Message}");
        }

        SfxCmd.Play("event:/sfx/characters/attack_fire", 0.55f);
    }

    private static string? EnsurePainSfxOnDisk()
    {
        if (_audioExtractAttempted)
            return _resolvedAudioDiskPath;

        _audioExtractAttempted = true;
        try
        {
            if (!Godot.FileAccess.FileExists(PainSfxResPath))
                return null;

            var bytes = Godot.FileAccess.GetFileAsBytes(PainSfxResPath);
            if (bytes == null || bytes.Length == 0)
                return null;

            var globalPath = Path.Combine(OS.GetUserDataDir(), "chrono_ark_sfx", "pain_damage.wav");
            var dir = Path.GetDirectoryName(globalPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(globalPath, bytes);
            _resolvedAudioDiskPath = globalPath;
            return _resolvedAudioDiskPath;
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"导出痛苦伤害音效缓存文件失败: {ex.Message}");
            return null;
        }
    }
}

/// <summary>
/// 标记痛苦伤害期间生成的 <see cref="NDamageNumVfx" />，使其渲染为紫色伤害数字。
/// </summary>
public sealed class PainDamageCreateVfxPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_pain_damage_create_vfx";
    public static string Description => "Tag NDamageNumVfx spawned during ChronoArk pain damage";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NDamageNumVfx), nameof(NDamageNumVfx.Create), [typeof(Vector2), typeof(int)])
    ];

    public static void Postfix(NDamageNumVfx? __result)
    {
        if (__result != null && PainDamageService.IsDealingPainDamage)
        {
            __result.SetMeta(PainDamageService.PainVfxMetaKey, true);
        }
    }
}

/// <summary>
/// 替换带有痛苦伤害标记的 <see cref="NDamageNumVfx.AnimVfx" /> 颜色动画，呈现《超时空方舟》原版亮紫色痛苦伤害跳字。
/// </summary>
public sealed class PainDamageAnimVfxPatch : IPatchMethod
{
    private static readonly Color PainStartColor = new(0.95f, 0.68f, 1.0f, 1f);
    private static readonly Color PainMainColor = new(0.76f, 0.34f, 1.0f, 1f);
    private static readonly Color PainOutlineColor = new(0.24f, 0.04f, 0.42f, 1f);

    public static string PatchId => "chrono_ark_pain_damage_anim_vfx";
    public static string Description => "Render ChronoArk pain damage floating numbers in vivid purple";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NDamageNumVfx), nameof(NDamageNumVfx.AnimVfx))
    ];

    public static bool Prefix(NDamageNumVfx __instance, ref Task __result)
    {
        if (!__instance.HasMeta(PainDamageService.PainVfxMetaKey))
            return true;

        __result = AnimPainVfxAsync(__instance);
        return false;
    }

    private static async Task AnimPainVfxAsync(NDamageNumVfx vfx)
    {
        if (vfx.GetNodeOrNull<MegaLabel>("Label") is { } label)
        {
            label.AddThemeColorOverride("font_color", PainStartColor);
            label.AddThemeColorOverride("font_outline_color", PainOutlineColor);
        }

        vfx.Modulate = PainStartColor;
        vfx._tween = vfx.CreateTween().SetParallel();
        vfx._tween.TweenProperty(vfx, "modulate", PainMainColor, 0.45)
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Cubic);
        vfx._tween.TweenProperty(vfx, "modulate:a", 0f, 2.0)
            .SetEase(Tween.EaseType.In)
            .SetTrans(Tween.TransitionType.Quad);
        vfx._tween.TweenProperty(vfx, "scale", Vector2.One, 1.2)
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Quad)
            .From(Vector2.One * 2.5f);
        await vfx._tween.AwaitFinished(vfx);
        vfx.QueueFreeSafely();
    }
}
