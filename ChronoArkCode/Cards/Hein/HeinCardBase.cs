using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace ChronoArk.Cards.Hein;

public abstract class HeinCardBase(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true)
    : ChronoArkCardBase(baseCost, type, rarity, target, showInCardLibrary)
{
    public override string? OwnerInvestigatorId => InvestigatorRegistry.HeinId;
}
