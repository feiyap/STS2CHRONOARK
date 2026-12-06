using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace ChronoArk.Cards.Johan;

public abstract class JohanCardBase(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true)
    : ChronoArkCardBase(baseCost, type, rarity, target, showInCardLibrary)
{
    public override string? OwnerInvestigatorId => InvestigatorRegistry.JohanId;
}
