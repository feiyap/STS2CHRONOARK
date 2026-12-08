using ChronoArk.Characters;
using ChronoArk.Enchantments;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Helia;

/// <summary>
/// 燃烧：1 费 攻击 普通。造成 7/10 点伤害，给予 1/2 层「日炎」。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaBurn()
    : HeliaCardBase(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, ValueProp.Move),
        new PowerVar<SolarFlamePower>(1)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<SolarFlamePower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (cardPlay.Target.IsAlive)
        {
            await PowerCmd.Apply<SolarFlamePower>(
                choiceContext,
                cardPlay.Target,
                DynamicVars["SolarFlamePower"].BaseValue,
                caster,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["SolarFlamePower"].UpgradeValueBy(1);
    }
}

/// <summary>
/// 火焰喷发：1 费 攻击 普通。造成 7/10 点伤害。查看抽牌堆底 3 张牌，选 1 张置于抽牌堆顶并赋予本场战斗「星辉 2/3」。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaFlameEruption()
    : HeliaCardBase(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const string StarlightKey = "StarlightAmount";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, ValueProp.Move),
        new DynamicVar(StarlightKey, 2m)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        HoverTipFactory.FromEnchantment<StarlightEnchantment>(2);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        var bottomCards = TwinsDeckHelper.GetDrawPileBottom(Owner, 3);
        var chosen = await TwinsDeckHelper.ChooseOneFromListAsync(choiceContext, Owner, bottomCards, SelectionScreenPrompt);
        if (chosen != null)
        {
            TwinsDeckHelper.GrantStarlight(chosen, DynamicVars[StarlightKey].IntValue, untilDrawn: false);
            await TwinsDeckHelper.MoveToTopOfDrawPileAsync(chosen);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars[StarlightKey].UpgradeValueBy(1);
    }
}

/// <summary>
/// 黑色太阳：2 费 攻击 普通。造成 10/13 点伤害；查看抽牌堆顶的牌，该牌每有 1 点有效耗能额外造成 4/6 点伤害。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaBlackSun()
    : HeliaCardBase(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    private const string PerCostKey = "PerCostDamage";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10, ValueProp.Move),
        new DynamicVar(PerCostKey, 4m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var topCards = TwinsDeckHelper.GetDrawPileTop(Owner, 1);
        var topCard = topCards.FirstOrDefault();
        var topCost = TwinsDeckHelper.GetEffectiveDeckCost(topCard);
        if (topCards.Count > 0)
        {
            await TwinsDeckHelper.RevealCardsAndConfirmAsync(
                choiceContext,
                Owner,
                topCards,
                TwinsDeckHelper.MakeRevealDrawTopPrompt(topCost));
        }

        var totalDamage = DynamicVars.Damage.BaseValue + topCost * DynamicVars[PerCostKey].BaseValue;

        await DamageCmd.Attack(totalDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars[PerCostKey].UpgradeValueBy(2);
    }
}
