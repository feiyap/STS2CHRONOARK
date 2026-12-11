using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;
using STS2RitsuLib.Utils;

namespace ChronoArk.Assets;

/// <summary>
/// 超时空方舟美术资源路径解析与静态怪物视觉构建助手。
/// </summary>
internal static class ChronoArkAssetHelper
{
    private const string CardsRoot = $"{Entry.ResPath}/images/cards";
    private const string PowersRoot = $"{Entry.ResPath}/images/powers";
    private const string EnchantmentsRoot = $"{Entry.ResPath}/images/enchantments";
    private const string RelicsRoot = $"{Entry.ResPath}/images/relics";
    private const string MonstersRoot = $"{Entry.ResPath}/images/monsters";
    private const string EventsRoot = $"{Entry.ResPath}/images/events";

    private static readonly ConditionalWeakTable<Sprite2D, Tween> ActiveBreathTweens = new();

    private static readonly MethodInfo? CreatureUpdateBoundsMethod = typeof(NCreature).GetMethod(
        "UpdateBounds",
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
        binder: null,
        types: [typeof(Node)],
        modifiers: null);

    internal static CardAssetProfile Card(string cardClassName, CardType fallbackType)
    {
        var path = $"{CardsRoot}/{cardClassName}.png";
        if (GodotResourcePath.ResourceExists(path))
        {
            return new CardAssetProfile(PortraitPath: path);
        }

        return fallbackType switch
        {
            CardType.Attack => ContentAssetProfiles.Card("silent", "strike_silent"),
            CardType.Power => ContentAssetProfiles.Card("silent", "accuracy"),
            _ => ContentAssetProfiles.Card("silent", "defend_silent")
        };
    }

    internal static PowerAssetProfile Power(string powerClassName, string fallbackVanillaSlug)
    {
        var path = $"{PowersRoot}/{powerClassName}.png";
        return GodotResourcePath.ResourceExists(path)
            ? new PowerAssetProfile(IconPath: path, BigIconPath: path)
            : ContentAssetProfiles.Power(fallbackVanillaSlug);
    }

    internal static EnchantmentAssetProfile Enchantment(string enchantmentClassName, string fallbackVanillaSlug)
    {
        var path = $"{EnchantmentsRoot}/{enchantmentClassName}.png";
        return GodotResourcePath.ResourceExists(path)
            ? new EnchantmentAssetProfile(IconPath: path)
            : ContentAssetProfiles.Enchantment(fallbackVanillaSlug);
    }

    internal static RelicAssetProfile Relic(string relicClassName, string fallbackVanillaSlug)
    {
        var path = $"{RelicsRoot}/{relicClassName}.png";
        return GodotResourcePath.ResourceExists(path)
            ? new RelicAssetProfile(IconPath: path, IconOutlinePath: path, BigIconPath: path)
            : ContentAssetProfiles.Relic(fallbackVanillaSlug);
    }

    internal static EventAssetProfile Event(string eventClassName, string fallbackVanillaSlug)
    {
        var baseProfile = ContentAssetProfiles.Event(fallbackVanillaSlug);
        var path = $"{EventsRoot}/{eventClassName}.png";
        return GodotResourcePath.ResourceExists(path)
            ? baseProfile with { InitialPortraitPath = path }
            : baseProfile;
    }

    /// <summary>
    /// 基于透明抠图立绘创建统一比例的 <see cref="NCreatureVisuals" />，自动对齐底边、碰撞框、意图锚点并附加轻微呼吸起伏。
    /// </summary>
    internal static NCreatureVisuals? CreateMonsterVisuals(string monsterClassName, float targetHeight = 320f)
    {
        var texture = LoadMonsterTexture(monsterClassName);
        if (texture == null)
            return null;

        var visualsRoot = RitsuGodotNodeFactories.CreateFromResource<NCreatureVisuals>(texture);
        ApplyStaticMonsterTexture(visualsRoot, texture, targetHeight);
        return visualsRoot;
    }

    /// <summary>
    /// 运行时替换已生成静态怪物的立绘贴图、缩放、呼吸动画与受击/意图碰撞框（例如三叠草刺猬脱叠变为普通草刺猬）。
    /// </summary>
    internal static bool TrySwapMonsterVisuals(Creature? creature, string monsterClassName, float targetHeight = 320f)
    {
        if (creature == null)
            return false;

        var creatureNode = NCombatRoom.Instance?.GetCreatureNode(creature);
        if (creatureNode == null || !GodotObject.IsInstanceValid(creatureNode))
            return false;

        var visuals = creatureNode.Visuals;
        if (visuals == null || !GodotObject.IsInstanceValid(visuals))
            return false;

        var texture = LoadMonsterTexture(monsterClassName);
        if (texture == null)
            return false;

        ApplyStaticMonsterTexture(visuals, texture, targetHeight);
        RefreshCreatureBounds(creatureNode, visuals);
        return true;
    }

    private static Texture2D? LoadMonsterTexture(string monsterClassName)
    {
        var path = $"{MonstersRoot}/{monsterClassName}.png";
        if (!GodotResourcePath.ResourceExists(path))
            return null;

        try
        {
            return PreloadManager.Cache.GetTexture2D(path);
        }
        catch
        {
            return ResourceLoader.Load<Texture2D>(path);
        }
    }

    private static void ApplyStaticMonsterTexture(NCreatureVisuals visualsRoot, Texture2D texture, float targetHeight)
    {
        var texSize = texture.GetSize();
        if (texSize.Y <= 0f)
            return;

        var scaleFactor = targetHeight / texSize.Y;
        var scaledW = Math.Max(140f, texSize.X * scaleFactor);
        var scaledH = targetHeight;

        if (visualsRoot.GetNodeOrNull<Sprite2D>("%Visuals") is { } sprite)
        {
            KillBreathTween(sprite);
            sprite.Texture = texture;
            sprite.Scale = new Vector2(scaleFactor, scaleFactor);
            sprite.Position = new Vector2(0f, -scaledH * 0.5f);

            if (sprite.IsInsideTree())
            {
                StartBreathTween(sprite, scaleFactor);
            }
            else
            {
                var capturedScale = scaleFactor;
                sprite.TreeEntered += () =>
                {
                    if (!GodotObject.IsInstanceValid(sprite))
                        return;

                    StartBreathTween(sprite, capturedScale);
                };
            }
        }

        var boundsW = scaledW * 1.08f;
        var boundsH = scaledH * 1.04f;
        if (visualsRoot.GetNodeOrNull<Control>("Bounds") is { } bounds)
        {
            bounds.Size = new Vector2(boundsW, boundsH);
            bounds.Position = new Vector2(-boundsW * 0.5f, -boundsH);
        }

        if (visualsRoot.GetNodeOrNull<Marker2D>("IntentPos") is { } intent)
        {
            intent.Position = new Vector2(0f, -boundsH - 36f);
        }

        if (visualsRoot.GetNodeOrNull<Marker2D>("%CenterPos") is { } center)
        {
            center.Position = new Vector2(0f, -boundsH * 0.5f);
        }
    }

    private static void KillBreathTween(Sprite2D sprite)
    {
        if (ActiveBreathTweens.TryGetValue(sprite, out var existing))
        {
            if (GodotObject.IsInstanceValid(existing))
            {
                existing.Kill();
            }

            ActiveBreathTweens.Remove(sprite);
        }
    }

    private static void StartBreathTween(Sprite2D sprite, float scaleFactor)
    {
        KillBreathTween(sprite);

        var tween = sprite.CreateTween();
        tween.SetLoops();
        var baseScale = new Vector2(scaleFactor, scaleFactor);
        var stretchedScale = new Vector2(scaleFactor * 1.018f, scaleFactor * 0.985f);
        tween.TweenProperty(sprite, "scale", stretchedScale, 1.35)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(sprite, "scale", baseScale, 1.35)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.InOut);

        ActiveBreathTweens.Add(sprite, tween);
    }

    private static void RefreshCreatureBounds(NCreature creatureNode, NCreatureVisuals visuals)
    {
        if (CreatureUpdateBoundsMethod == null)
            return;

        try
        {
            CreatureUpdateBoundsMethod.Invoke(creatureNode, [visuals]);
            Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(creatureNode) && GodotObject.IsInstanceValid(visuals))
                {
                    CreatureUpdateBoundsMethod.Invoke(creatureNode, [visuals]);
                }
            }).CallDeferred();
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"刷新怪物碰撞框失败: {ex.Message}");
        }
    }
}
