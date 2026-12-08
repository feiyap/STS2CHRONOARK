using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 9 爆裂之刃：2费 攻击 罕见。造成 15/20 点伤害；海因每失去 33% 生命值耗能减少 1 点；给予 1 层脆弱。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinAssaultSlash()
    : HeinCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(15, ValueProp.Move),
        new PowerVar<FrailPower>(1)
    ];

    protected override bool ShouldGlowGoldInternal
    {
        get
        {
            if (CombatState == null || Owner == null)
                return false;

            var (cur, max) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
            return max > 0 && (decimal)(max - cur) / max >= 0.33m;
        }
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        if (card == this)
        {
            var (cur, max) = ChronoArkPartyService.GetHeinHpSnapshot(Owner);
            if (max > 0)
            {
                var missingPercent = (decimal)(max - cur) / max;
                var discount = (int)Math.Floor(missingPercent / 0.33m);
                if (discount > 0)
                {
                    modifiedCost = Math.Max(0m, originalCost - discount);
                    return true;
                }
            }
        }

        modifiedCost = originalCost;
        return false;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
        await PowerCmd.Apply<FrailPower>(choiceContext, cardPlay.Target, DynamicVars["FrailPower"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
    }
}
