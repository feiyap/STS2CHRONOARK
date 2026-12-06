using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace ChronoArk.Cards.Selena;

/// <summary>赛琳娜专属卡牌基类（持有者固定为赛琳娜）。</summary>
public abstract class SelenaCardBase(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true)
    : ChronoArkCardBase(baseCost, type, rarity, target, showInCardLibrary)
{
    public override string? OwnerInvestigatorId => InvestigatorRegistry.SelenaId;
}
