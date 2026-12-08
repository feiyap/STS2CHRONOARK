using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 11 地狱箭：3费 攻击 稀有。
/// 造成 14/18 点伤害；每有 1 张手牌伤害增加 3/4 点；弃牌堆每有 1 张牌伤害增加 3/4 点；丢弃手中最右边的 1 张牌。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanHellArrow()
    : JohanCardBase(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    private const string PerCardKey = "PerCardDamage";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(14, ValueProp.Move),
        new DynamicVar(PerCardKey, 3m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var handCards = Owner.PlayerCombatState?.Hand?.Cards.Where(c => c != this).ToList() ?? [];
        var discardCount = Owner.PlayerCombatState?.DiscardPile?.Cards.Count ?? 0;
        var bonus = (handCards.Count + discardCount) * DynamicVars[PerCardKey].BaseValue;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue + bonus)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        var currentHand = Owner.PlayerCombatState?.Hand?.Cards.Where(c => c != this).ToList() ?? [];
        if (currentHand.Count > 0)
        {
            await CardCmd.Discard(choiceContext, currentHand[^1]);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars[PerCardKey].UpgradeValueBy(1);
    }
}
