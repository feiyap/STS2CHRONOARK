using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 7 血液爆炸：3费（升级 2 费）攻击 罕见。
/// 海因失去相当于当前生命值 50% 的生命，造成已损失生命值 2 倍的伤害；海因生命值 ≤ 50% 时耗能减少 1 点。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinBloodExplosion()
    : HeinCardBase(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override bool ShouldGlowGoldInternal
    {
        get
        {
            if (CombatState == null || Owner == null)
                return false;

            var (cur, max) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
            return max > 0 && cur * 2 <= max;
        }
    }
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        if (card == this)
        {
            var (cur, max) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
            if (max > 0 && cur * 2 <= max)
            {
                modifiedCost = Math.Max(0m, originalCost - 1m);
                return true;
            }
        }

        modifiedCost = originalCost;
        return false;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var (curBefore, _) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
        var hpToLose = (int)Math.Floor(curBefore * 0.5m);
        if (hpToLose > 0)
        {
            await ChronoArkPartyService.LoseHeinHpAsync(choiceContext, Owner, hpToLose);
        }

        if (Owner.Creature.IsDead)
            return;

        var (curAfter, maxAfter) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
        var missingHp = Math.Max(0, maxAfter - curAfter);
        var damage = missingHp * 2;

        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
