using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 2 乱刀斩：2费 攻击 普通。对生命值最低的敌人造成 22/28 点伤害，给予 1 层脆弱。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinMutilate()
    : HeinCardBase(2, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(22, ValueProp.Move),
        new PowerVar<FrailPower>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = (CombatState?.HittableEnemies ?? [])
            .Where(e => e.IsAlive)
            .OrderBy(e => e.CurrentHp)
            .FirstOrDefault();

        if (target == null)
            return;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .Execute(choiceContext);
        await PowerCmd.Apply<FrailPower>(choiceContext, target, DynamicVars["FrailPower"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
    }
}
