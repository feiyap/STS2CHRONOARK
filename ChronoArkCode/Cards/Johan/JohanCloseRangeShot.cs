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
/// 0 近身射击：1费 攻击 衍生，保留、消耗。造成 7（升级 10）点伤害；获得 1 层补充箭矢。
/// 若拥有「烈焰箭」能力，同时对目标施加等量层数的「灼烧」。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanCloseRangeShot()
    : JohanCardBase(1, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, ValueProp.Move),
        new PowerVar<ReplenishArrowsPower>(1)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        var flamingStacks = caster.GetPowerAmount<FlamingArrowPower>()
            + (caster != Owner.Creature ? Owner.Creature.GetPowerAmount<FlamingArrowPower>() : 0);
        if (flamingStacks > 0 && cardPlay.Target.IsAlive)
        {
            await PowerCmd.Apply<BurnPower>(choiceContext, cardPlay.Target, flamingStacks, caster, this);
        }

        await PowerCmd.Apply<ReplenishArrowsPower>(choiceContext, caster, DynamicVars["ReplenishArrowsPower"].BaseValue, caster, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
    }
}
