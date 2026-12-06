using ChronoArk.Characters;
using ChronoArk.Enchantments;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 5 模拟：1费（升级 0 费）技能 普通。
/// 将 1 张随机攻击牌加入手牌，使其耗能变为 1 点并获得附魔「补充箭矢」；自身获得 1 层「补充箭矢」。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanSimulate()
    : JohanCardBase(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<ReplenishArrowsPower>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState != null)
        {
            var attacks = Owner.Character.CardPool
                .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
                .Where(c => c.Type == CardType.Attack && c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
                .ToList();

            var picked = Owner.RunState.Rng.CombatCardGeneration.NextItem(attacks);
            if (picked != null)
            {
                var generated = CombatState.CreateCard(picked, Owner);
                generated.EnergyCost.SetThisCombat(1);
                CardCmd.Enchant<ReplenishArrowsEnchantment>(generated, 1m);
                await CardPileCmd.AddGeneratedCardToCombat(generated, PileType.Hand, Owner);
            }
        }

        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await PowerCmd.Apply<ReplenishArrowsPower>(choiceContext, caster, DynamicVars["ReplenishArrowsPower"].BaseValue, caster, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
