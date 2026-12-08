using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 8 闪电射击：1费 攻击 罕见。造成 5 点伤害；每有 1 张手牌，伤害增加 3/4 点。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanLightningShot()
    : JohanCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    private const string PerHandKey = "PerHandDamage";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, ValueProp.Move),
        new DynamicVar(PerHandKey, 3m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var handCount = Owner.PlayerCombatState?.Hand?.Cards.Count(c => c != this) ?? 0;
        var totalDamage = DynamicVars.Damage.BaseValue + handCount * DynamicVars[PerHandKey].BaseValue;

        await DamageCmd.Attack(totalDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[PerHandKey].UpgradeValueBy(1);
    }
}
