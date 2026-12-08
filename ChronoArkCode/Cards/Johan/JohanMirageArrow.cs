using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 3 迷幻箭：3费 攻击 罕见。造成 10/12 点伤害 2 次；下 2/3 次「近身射击」耗能减少 1 点。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanMirageArrow()
    : JohanCardBase(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10, ValueProp.Move),
        new RepeatVar(2),
        new PowerVar<CloseRangeDiscountPower>(2)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(DynamicVars.Repeat.IntValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await PowerCmd.Apply<CloseRangeDiscountPower>(
            choiceContext,
            caster,
            DynamicVars["CloseRangeDiscountPower"].BaseValue,
            caster,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["CloseRangeDiscountPower"].UpgradeValueBy(1);
    }
}
