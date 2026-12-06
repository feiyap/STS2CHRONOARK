using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace ChronoArk.Cards.Helia;

/// <summary>海拉专属卡牌基类（持有者固定为海拉）。</summary>
public abstract class HeliaCardBase(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true)
    : ChronoArkCardBase(baseCost, type, rarity, target, showInCardLibrary)
{
    public override string? OwnerInvestigatorId => InvestigatorRegistry.HeliaId;
}
