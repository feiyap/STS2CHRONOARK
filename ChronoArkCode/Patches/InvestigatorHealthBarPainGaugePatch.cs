using ChronoArk.Investigators;
using ChronoArk.Monsters.Investigators;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Combat.HealthBars;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 基于 RitsuLib 原生血条覆盖管线（<see cref="IHealthBarForecastSource" />）的调查员「体力极限」渲染源：
/// 使用 <see cref="HealthBarForecastGrowthDirection.OutwardFromCurrentHp" /> 从当前生命值向右无缝延伸，
/// 自动复用原版血条的圆角裁剪、材质与缩放表现。
/// </summary>
public sealed class InvestigatorPainGaugeForecastSource : IHealthBarForecastSource
{
    private static readonly Color PainGaugeColor = new(0.28f, 0.84f, 0.48f, 0.92f);

    public IEnumerable<HealthBarForecastSegment> GetHealthBarForecastSegments(HealthBarForecastContext context)
    {
        var creature = context.Creature;
        if (creature.Monster is not InvestigatorPetMonsterBase inv || creature.PetOwner is not { } owner)
            return [];

        var state = ChronoArkPartyService.GetMember(owner, inv.InvestigatorId);
        if (state == null || state.IsDead || !creature.IsAlive)
            return [];

        var visualHp = state.IsDeathsDoor ? 0 : Math.Clamp(state.CurrentHp, 0, state.MaxHp);
        var recoverable = Math.Clamp(state.PainGaugeHp, visualHp, state.MaxHp) - visualHp;
        if (recoverable <= 0)
            return [];

        return
        [
            new HealthBarForecastSegment(
                Amount: recoverable,
                Color: PainGaugeColor,
                Direction: HealthBarForecastGrowthDirection.OutwardFromCurrentHp,
                Order: 0,
                OverlayMaterial: null,
                OverlaySelfModulate: PainGaugeColor,
                AffectsHpLabel: false)
        ];
    }
}

/// <summary>
/// 调查员濒死态血条文本与刷新辅助补丁：
/// 体力极限绿色区段交由 RitsuLib 原生 <see cref="InvestigatorPainGaugeForecastSource" /> 绘制；
/// 本补丁仅在调查员处于濒死态（底层保底 1 HP 维持可治疗）时，将血条视觉前景归零并显示「0/MaxHp」。
/// </summary>
public sealed class InvestigatorHealthBarPainGaugePatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_investigator_health_bar_pain_gauge";
    public static string Description => "Display 0/MaxHp for investigators in Death's Door and refresh RitsuLib health-bar forecast overlays";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NHealthBar), nameof(NHealthBar.RefreshValues)),
        new(typeof(NHealthBar), "RefreshForeground"),
        new(typeof(NHealthBar), "RefreshText")
    ];

    public static void Postfix(NHealthBar __instance)
    {
        ApplyDeathsDoorVisuals(__instance);
    }

    internal static void RefreshHealthBarForPet(Creature? pet)
    {
        if (pet == null)
            return;

        var room = NCombatRoom.Instance;
        if (room == null || !GodotObject.IsInstanceValid(room))
            return;

        var creatureNode = room.GetCreatureNode(pet);
        if (creatureNode == null || !GodotObject.IsInstanceValid(creatureNode))
            return;

        var healthBar = creatureNode.GetNodeOrNull<NHealthBar>("%HealthBar")
            ?? FindHealthBarDescendant(creatureNode);
        if (healthBar != null && GodotObject.IsInstanceValid(healthBar))
        {
            healthBar.RefreshValues();
            ApplyDeathsDoorVisuals(healthBar);
        }
    }

    private static NHealthBar? FindHealthBarDescendant(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is NHealthBar hb)
                return hb;

            var nested = FindHealthBarDescendant(child);
            if (nested != null)
                return nested;
        }

        return null;
    }

    private static void ApplyDeathsDoorVisuals(NHealthBar bar)
    {
        if (!GodotObject.IsInstanceValid(bar))
            return;

        var creature = bar._creature;
        if (creature?.Monster is not InvestigatorPetMonsterBase inv || creature.PetOwner is not { } owner)
            return;

        var state = ChronoArkPartyService.GetMember(owner, inv.InvestigatorId);
        if (state == null || state.IsDead || !creature.IsAlive)
            return;

        if (!state.IsDeathsDoor)
        {
            // 从濒死态恢复后，还原血条前景可见性与默认字体颜色，避免残留红字/空条。
            if (bar._hpForeground != null && GodotObject.IsInstanceValid(bar._hpForeground))
                bar._hpForeground.Visible = true;

            if (bar._hpLabel != null && GodotObject.IsInstanceValid(bar._hpLabel))
                bar._hpLabel.RemoveThemeColorOverride("font_color");

            return;
        }

        if (bar._hpForeground != null && GodotObject.IsInstanceValid(bar._hpForeground))
            bar._hpForeground.Visible = false;

        if (bar._hpLabel != null && GodotObject.IsInstanceValid(bar._hpLabel))
        {
            bar._hpLabel.SetTextAutoSize($"0/{state.MaxHp}");
            bar._hpLabel.AddThemeColorOverride("font_color", new Color(1f, 0.42f, 0.42f));
        }
    }
}
