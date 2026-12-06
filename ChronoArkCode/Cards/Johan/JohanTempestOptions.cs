using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Entities.Cards;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>「暴风雨」二选一选项：丢弃手中最右边的 2 张牌。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanTempestDiscardRightOption()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false);

/// <summary>「暴风雨」二选一选项：丢弃手中费用最高的 2 张牌。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanTempestDiscardHighestOption()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false);
