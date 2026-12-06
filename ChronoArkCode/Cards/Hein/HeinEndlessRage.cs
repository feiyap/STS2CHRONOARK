using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 11 无尽的愤怒：1费 攻击 罕见。
/// 造成 3/6 点伤害 + 相当于海因最大生命 10% 的额外伤害；海因失去 3 点生命，将此牌返回你的手牌。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinEndlessRage()
    : HeinCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string SelfHpLossKey = "SelfHpLoss";
    private bool _pendingReturnToHand;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(3, ValueProp.Move),
        new DynamicVar(SelfHpLossKey, 3m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var (_, max) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
        var bonus = (int)Math.Floor(max * 0.10m);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue + bonus)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        await ChronoArkPartyService.LoseHeinHpAsync(choiceContext, Owner, DynamicVars[SelfHpLossKey].IntValue);
        _pendingReturnToHand = true;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!_pendingReturnToHand || cardPlay.Card != this || !cardPlay.IsLastInSeries)
            return;

        _pendingReturnToHand = false;
        if (Owner.Creature.IsAlive && Pile?.Type != PileType.Hand && Pile?.Type != PileType.Exhaust)
        {
            await CardPileCmd.Add(this, PileType.Hand);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
    }
}
