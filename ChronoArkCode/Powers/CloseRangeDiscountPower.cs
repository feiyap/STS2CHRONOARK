using ChronoArk.Cards.Johan;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 迷幻箭减费：下 Amount 次打出的「近身射击」耗能减少 1 点。
/// </summary>
[RegisterPower]
public sealed class CloseRangeDiscountPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(CloseRangeDiscountPower), "free_attack");

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        if (card is JohanCloseRangeShot && MatchesOwner(card) && Amount > 0)
        {
            modifiedCost = Math.Max(0m, originalCost - 1m);
            return true;
        }

        modifiedCost = originalCost;
        return false;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not JohanCloseRangeShot || !MatchesOwner(cardPlay.Card) || !cardPlay.IsLastInSeries)
            return;

        if (Amount > 0)
        {
            await PowerCmd.Decrement(this);
        }
    }

    private bool MatchesOwner(CardModel card)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(card);
        return caster == Owner || card.Owner?.Creature == Owner;
    }
}
