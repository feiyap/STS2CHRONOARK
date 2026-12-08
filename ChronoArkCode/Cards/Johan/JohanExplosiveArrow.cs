using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 9 爆炸箭：1费 攻击 罕见，保留。造成 4 点伤害；上回合与本回合每打出过 1 次「近身射击」，伤害增加 4/6 点。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanExplosiveArrow()
    : JohanCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string PerShotKey = "PerShotDamage";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, ValueProp.Move),
        new DynamicVar(PerShotKey, 4m)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner != null && ChronoArkCombatTracker.For(Owner).CloseRangeShotsRecentTwoTurns > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var recentShots = ChronoArkCombatTracker.For(Owner).CloseRangeShotsRecentTwoTurns;
        var totalDamage = DynamicVars.Damage.BaseValue + recentShots * DynamicVars[PerShotKey].BaseValue;

        await DamageCmd.Attack(totalDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[PerShotKey].UpgradeValueBy(2);
    }
}
