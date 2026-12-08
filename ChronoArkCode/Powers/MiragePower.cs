using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 海市蜃楼：固定 1 层、持续 2 回合（下个回合结束前），所有带有「保留」关键词的手牌获得重放 1（额外打出 1 次）。
/// </summary>
[RegisterPower]
public sealed class MiragePower : TimedStackPowerBase
{
    protected override int DefaultDurationTurns => 2;
    protected override int? GetMaxStacks() => 1;

    public override PowerType Type => PowerType.Buff;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(MiragePower), "blur");

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        var ownerPlayer = Owner.Player ?? Owner.PetOwner;
        if (ownerPlayer == null || card.Owner != ownerPlayer || !card.Keywords.Contains(CardKeyword.Retain))
            return playCount;

        return playCount + 1;
    }
}
