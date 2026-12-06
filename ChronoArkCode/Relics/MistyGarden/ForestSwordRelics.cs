using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Relics.MistyGarden;

/// <summary>
/// 森林之剑（在「埋剑圣地」拔剑获得）：战斗开始时力量 +1；战胜多尔希爵士后升级为「真正的森林之剑」。
/// </summary>
[RegisterRelic(typeof(EventRelicPool))]
public sealed class ForestSwordRelic : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override RelicAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Relic(nameof(ForestSwordRelic), "burning_blood");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<StrengthPower>(1)
    ];

    public override async Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (Owner == null || side != CombatSide.Player || combatState.RoundNumber != 1)
            return;

        Flash();
        await PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            DynamicVars["StrengthPower"].BaseValue,
            Owner.Creature,
            null);
    }
}

/// <summary>
/// 真正的森林之剑（战胜多尔希爵士后由「森林之剑」升级）：
/// - 战斗开始时力量 +2；
/// - 当你的生命值将要降至 0 或以下时，回复到最大生命值的 50%（仅能起效 1 次；对露西同时复活所有调查员至 50% 血量）。
/// </summary>
[RegisterRelic(typeof(EventRelicPool))]
public sealed class TrueForestSwordRelic : ModRelicTemplate
{
    private bool _wasUsed;

    public override RelicRarity Rarity => RelicRarity.Event;
    public override bool IsUsedUp => _wasUsed;
    public override RelicAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Relic(nameof(TrueForestSwordRelic), "burning_blood");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<StrengthPower>(2),
        new HealVar(50m)
    ];

    [SavedProperty]
    public bool WasUsed
    {
        get => _wasUsed;
        set
        {
            AssertMutable();
            _wasUsed = value;
            if (IsUsedUp)
            {
                Status = RelicStatus.Disabled;
            }
        }
    }

    public override async Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (Owner == null || side != CombatSide.Player || combatState.RoundNumber != 1)
            return;

        Flash();
        await PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            DynamicVars["StrengthPower"].BaseValue,
            Owner.Creature,
            null);
    }

    public override bool ShouldDieLate(Creature creature)
    {
        if (Owner == null || creature != Owner.Creature || WasUsed)
            return true;

        return false;
    }

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (Owner == null || creature != Owner.Creature)
            return;

        Flash();
        WasUsed = true;

        // 兼容露西调查团：同时将所有阵亡调查员复活至 50% 最大生命。
        if (ChronoArkPartyService.GetNecklace(Owner) != null)
        {
            ChronoArkPartyService.ReviveAllDead(Owner, 0.50m, alsoHealAliveMissing: false);
        }

        var healTarget = Math.Max(1m, Math.Ceiling(creature.MaxHp * (DynamicVars.Heal.BaseValue / 100m)));
        var delta = Math.Max(1m, healTarget - creature.CurrentHp);
        await CreatureCmd.Heal(creature, delta);
    }
}
