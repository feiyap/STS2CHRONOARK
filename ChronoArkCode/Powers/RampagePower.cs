using ChronoArk.Cards.Hein;
using ChronoArk.Investigators;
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
/// 暴走：重复释放下 1 个出手的初始费用为 2 及以下的牌（额外释放次数等于本能力层数）。
/// </summary>
[RegisterPower]
public sealed class RampagePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(RampagePower), "strength");

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (!Matches(card))
            return playCount;

        return playCount + Amount;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!Matches(cardPlay.Card))
            return;

        if (cardPlay.IsLastInSeries)
        {
            await PowerCmd.Remove(this);
        }
    }

    private bool Matches(CardModel card)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(card);
        return caster == Owner
            && card is not HeinRampage
            && !card.EnergyCost.CostsX
            && card.EnergyCost.Canonical <= 2;
    }
}
