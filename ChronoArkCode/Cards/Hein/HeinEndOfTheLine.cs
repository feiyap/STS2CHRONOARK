using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 8 终结：2费 攻击 罕见。
/// 造成 14/18 点伤害；目标生命值低于 50% 或拥有负面状态时额外造成 7/9 点伤害；海因生命值 ≤ 50% 时额外造成 10/14 点伤害。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinEndOfTheLine()
    : HeinCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string TargetBonusKey = "TargetBonus";
    private const string SelfBonusKey = "SelfBonus";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(14, ValueProp.Move),
        new DynamicVar(TargetBonusKey, 7m),
        new DynamicVar(SelfBonusKey, 10m)
    ];

    protected override bool ShouldGlowGoldInternal
    {
        get
        {
            if (CombatState == null || Owner == null)
                return false;

            var (cur, max) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
            if (max > 0 && cur * 2 <= max)
                return true;

            return CombatState.HittableEnemies.Any(e =>
                e.IsAlive && ((e.MaxHp > 0 && e.CurrentHp * 2 < e.MaxHp) || e.Powers.Any(p => p.Type == PowerType.Debuff)));
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var totalDamage = DynamicVars.Damage.BaseValue;

        var target = cardPlay.Target;
        var targetLowHp = target.MaxHp > 0 && target.CurrentHp * 2 < target.MaxHp;
        var targetHasDebuff = target.Powers.Any(p => p.Type == PowerType.Debuff);
        if (targetLowHp || targetHasDebuff)
        {
            totalDamage += DynamicVars[TargetBonusKey].BaseValue;
        }

        var (cur, max) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
        if (max > 0 && cur * 2 <= max)
        {
            totalDamage += DynamicVars[SelfBonusKey].BaseValue;
        }

        await DamageCmd.Attack(totalDamage)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars[TargetBonusKey].UpgradeValueBy(2);
        DynamicVars[SelfBonusKey].UpgradeValueBy(4);
    }
}
