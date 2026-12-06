using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 烈焰箭：每层使「近身射击」附带给予 1 层灼烧；回合结束时移除 1 层。
/// </summary>
[RegisterPower]
public sealed class FlamingArrowPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(FlamingArrowPower), "accuracy");

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || Amount <= 0)
            return;

        await PowerCmd.Decrement(this);
    }
}
