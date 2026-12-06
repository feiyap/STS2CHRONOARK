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
/// 4 屠戮之刃：2费 攻击 普通。对所有敌人造成 16/22 点伤害，给予 1 层脆弱。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinBloodyEdge()
    : HeinCardBase(2, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(16, ValueProp.Move),
        new PowerVar<FrailPower>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = (CombatState?.HittableEnemies ?? []).Where(e => e.IsAlive).ToList();
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .Execute(choiceContext);

        foreach (var enemy in enemies.Where(e => e.IsAlive))
        {
            await PowerCmd.Apply<FrailPower>(choiceContext, enemy, DynamicVars["FrailPower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
    }
}
