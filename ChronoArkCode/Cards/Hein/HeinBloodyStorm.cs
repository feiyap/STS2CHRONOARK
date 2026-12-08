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
/// 10 腥风血雨：2费 攻击 罕见。
/// 造成 1 点伤害 + 相当于海因最大生命 25% + 已损失生命 25% 的额外伤害；斩杀时回复 5（升级 8）点生命。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinBloodyStorm()
    : HeinCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(1, ValueProp.Move),
        new HealVar(5m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var (cur, max) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
        var missing = Math.Max(0, max - cur);
        var bonus = (int)Math.Floor(max * 0.25m + missing * 0.25m);
        var totalDamage = DynamicVars.Damage.BaseValue + bonus;

        var wasAlive = cardPlay.Target.IsAlive;
        await DamageCmd.Attack(totalDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (wasAlive && cardPlay.Target.IsDead)
        {
            await ChronoArkPartyService.HealHeinAsync(Owner, GetEffectiveHealAmount(DynamicVars.Heal.BaseValue));
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(3);
    }
}
