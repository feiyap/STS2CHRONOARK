using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 7 暴风雨：2费 攻击 罕见。
/// 造成 5/7 点伤害 2 次，每有 1 张手牌额外造成 1 次伤害；
/// 此后二选一：丢弃手中最右边的 2 张牌 / 丢弃手中费用最高的 2 张牌。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanTempest()
    : JohanCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, ValueProp.Move),
        new RepeatVar(2)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var handCards = Owner.PlayerCombatState?.Hand?.Cards.Where(c => c != this).ToList() ?? [];
        var hitCount = DynamicVars.Repeat.IntValue + handCards.Count;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(hitCount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        var currentHand = Owner.PlayerCombatState?.Hand?.Cards.Where(c => c != this).ToList() ?? [];
        if (currentHand.Count == 0 || CombatState == null)
            return;

        var optRight = CombatState.CreateCard<JohanTempestDiscardRightOption>(Owner);
        var optHighest = CombatState.CreateCard<JohanTempestDiscardHighestOption>(Owner);
        var chosen = await CardSelectCmd.FromChooseACardScreen(
            choiceContext,
            [optRight, optHighest],
            Owner,
            canSkip: false);

        List<CardModel> toDiscard = chosen is JohanTempestDiscardHighestOption
            ? currentHand.OrderByDescending(c => c.EnergyCost.GetResolved()).Take(2).ToList()
            : currentHand.TakeLast(2).ToList();

        if (toDiscard.Count > 0)
        {
            await CardCmd.Discard(choiceContext, toDiscard);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
    }
}
