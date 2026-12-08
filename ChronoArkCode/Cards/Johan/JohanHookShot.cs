using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 2 弯钩射击：1费 攻击 普通。造成 9/13 点伤害；若场上有爪牙敌人，对非爪牙敌人额外造成 9/13 点伤害。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanHookShot()
    : JohanCardBase(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9, ValueProp.Move)
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null
        && CombatState.HittableEnemies.Any(e => e.IsAlive && e.HasPower<MinionPower>())
        && CombatState.HittableEnemies.Any(e => e.IsAlive && !e.HasPower<MinionPower>());

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var hasMinion = (CombatState?.HittableEnemies ?? []).Any(e => e.IsAlive && e.HasPower<MinionPower>());

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (!hasMinion)
            return;

        if (!cardPlay.Target.HasPower<MinionPower>() && cardPlay.Target.IsAlive)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .Execute(choiceContext);
        }
        else
        {
            var nonMinions = (CombatState?.HittableEnemies ?? [])
                .Where(e => e.IsAlive && !e.HasPower<MinionPower>())
                .ToList();
            foreach (var enemy in nonMinions)
            {
                await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                    .FromCard(this, cardPlay)
                    .Targeting(enemy)
                    .Execute(choiceContext);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}
