using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 补充箭矢：达到 2 层时，移除并获得 1 点能量。
/// </summary>
[RegisterPower]
public sealed class ReplenishArrowsPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(ReplenishArrowsPower), "energized");

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        var player = Owner.Player ?? Owner.PetOwner;
        if (power != this || player == null || Amount < 2)
            return;

        var triggers = Amount / 2;
        if (triggers <= 0)
            return;

        Flash();
        await PowerCmd.ModifyAmount(choiceContext, this, -(triggers * 2), Owner, null);
        await PlayerCmd.GainEnergy(triggers, player);
    }
}
