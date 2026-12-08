using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 灼烧：持续 3 回合；回合开始时，受到等同于层数的痛苦伤害。
/// </summary>
[RegisterPower]
public sealed class BurnPower : TimedStackPowerBase
{
    protected override int DefaultDurationTurns => 3;
    public override PowerType Type => PowerType.Debuff;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(BurnPower), "poison");

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != Owner.Side || Amount <= 0 || Owner.IsDead)
            return;

        Flash();
        await PainDamageService.DealPainDamageAsync(choiceContext, Owner, Amount);
    }
}
