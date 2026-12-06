using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 海市蜃楼：下个回合结束前（2 回合），所有带有「保留」关键词的手牌获得重放 1（额外打出 1 次）。
/// </summary>
[RegisterPower]
public sealed class MiragePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(MiragePower), "blur");

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        var ownerPlayer = Owner.Player ?? Owner.PetOwner;
        if (ownerPlayer == null || card.Owner != ownerPlayer || !card.Keywords.Contains(CardKeyword.Retain))
            return playCount;

        return playCount + 1;
    }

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
