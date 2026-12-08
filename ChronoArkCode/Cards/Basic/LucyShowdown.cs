using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Basic;

/// <summary>
/// 摊牌：0 费技能，保留、消耗（超时空方舟赌场 DLC 可选）。
/// 握在手中时为所有手牌随机赋予红心/黑桃/梅花；打出时根据最后出手的 2 张（升级后最多 4 张）牌的花色触发扑克牌型效果。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class LucyShowdown()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, ValueProp.Unpowered)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override bool ShouldGlowGoldInternal
    {
        get
        {
            if (CombatState == null || Owner == null)
                return false;

            var suits = ChronoArkCombatTracker.For(Owner).GetLastPlayedSuits(IsUpgraded ? 4 : 2);
            return EvaluatePokerTier(suits, IsUpgraded) >= PokerTier.Pair;
        }
    }

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        new HoverTip(
            new LocString("cards", "CHRONO_ARK_SHOWDOWN_TIP_BASIC.title"),
            new LocString("cards", "CHRONO_ARK_SHOWDOWN_TIP_BASIC.description")),
        new HoverTip(
            new LocString("cards", "CHRONO_ARK_SHOWDOWN_TIP_UPGRADED.title"),
            new LocString("cards", "CHRONO_ARK_SHOWDOWN_TIP_UPGRADED.description"))
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var tracker = ChronoArkCombatTracker.For(Owner);
        var window = IsUpgraded ? 4 : 2;
        var suits = tracker.GetLastPlayedSuits(window);

        var tier = EvaluatePokerTier(suits, IsUpgraded);
        var (drawCount, energyGain, hits) = tier switch
        {
            PokerTier.FourOfAKind => (3, 3, 4),
            PokerTier.ThreeOrTwoPair => (2, 2, 3),
            PokerTier.Pair => (1, 1, 2),
            _ => (0, 1, 1)
        };

        if (drawCount > 0)
            await CardPileCmd.Draw(choiceContext, drawCount, Owner);

        if (energyGain > 0)
            await PlayerCmd.GainEnergy(energyGain, Owner);

        for (var i = 0; i < hits; i++)
        {
            var target = Owner.RunState.Rng.CombatTargets.NextItem(CombatState?.HittableEnemies ?? []);
            if (target == null)
                break;

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(target)
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
    }

    private enum PokerTier
    {
        None = 0,
        Pair = 1,
        ThreeOrTwoPair = 2,
        FourOfAKind = 3
    }

    private static PokerTier EvaluatePokerTier(IReadOnlyList<PokerSuit> suits, bool upgraded)
    {
        if (suits.Count < 2)
            return PokerTier.None;

        var counts = suits.GroupBy(s => s).Select(g => g.Count()).OrderByDescending(c => c).ToList();
        var top = counts[0];
        var pairs = counts.Count(c => c >= 2);

        if (upgraded)
        {
            if (top >= 4)
                return PokerTier.FourOfAKind;
            if (top >= 3 || pairs >= 2)
                return PokerTier.ThreeOrTwoPair;
        }

        return top >= 2 ? PokerTier.Pair : PokerTier.None;
    }
}
