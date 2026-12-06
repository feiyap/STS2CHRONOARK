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
/// 1 烈焰箭：1费 攻击 普通。对所有敌人造成 5/7 点伤害，给予 1 层灼烧，自身获得 2 层烈焰箭。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanFlamingArrow()
    : JohanCardBase(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, ValueProp.Move),
        new PowerVar<BurnPower>(1),
        new PowerVar<FlamingArrowPower>(2)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = (CombatState?.HittableEnemies ?? []).Where(e => e.IsAlive).ToList();

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .Execute(choiceContext);

        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        foreach (var enemy in enemies.Where(e => e.IsAlive))
        {
            await PowerCmd.Apply<BurnPower>(choiceContext, enemy, DynamicVars["BurnPower"].BaseValue, caster, this);
        }

        await PowerCmd.Apply<FlamingArrowPower>(choiceContext, caster, DynamicVars["FlamingArrowPower"].BaseValue, caster, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
    }
}
