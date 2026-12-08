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
/// 1 血气斩：1费 攻击 普通。造成 9/12 点伤害，同时攻击除该目标外生命值最低的一个敌人；若只有一个目标，造成 4/6 点额外伤害；给予 1 层脆弱。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinBloodSlash()
    : HeinCardBase(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    private const string SoloBonusKey = "SoloBonus";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9, ValueProp.Move),
        new DynamicVar(SoloBonusKey, 4m),
        new PowerVar<FrailPower>(1)
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && CombatState.HittableEnemies.Count(e => e.IsAlive) == 1;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var otherEnemies = (CombatState?.HittableEnemies ?? [])
            .Where(e => e != cardPlay.Target && e.IsAlive)
            .OrderBy(e => e.CurrentHp)
            .ToList();

        var primaryDamage = DynamicVars.Damage.BaseValue + (otherEnemies.Count == 0 ? DynamicVars[SoloBonusKey].BaseValue : 0m);

        await DamageCmd.Attack(primaryDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
        await PowerCmd.Apply<FrailPower>(choiceContext, cardPlay.Target, DynamicVars["FrailPower"].BaseValue, Owner.Creature, this);

        if (otherEnemies.Count > 0)
        {
            var secondTarget = otherEnemies[0];
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(secondTarget)
                .Execute(choiceContext);
            await PowerCmd.Apply<FrailPower>(choiceContext, secondTarget, DynamicVars["FrailPower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars[SoloBonusKey].UpgradeValueBy(2);
    }
}
