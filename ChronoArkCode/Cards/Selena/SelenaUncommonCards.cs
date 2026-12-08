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

namespace ChronoArk.Cards.Selena;

/// <summary>
/// 满月光晕：3 费 技能 罕见。治疗所有存活调查员 7/10 点体力值；
/// 查看弃牌堆顶的牌，获得等同于该牌有效耗能的能量（最多 3/4 点）。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaFullMoonHalo()
    : SelenaCardBase(3, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string MaxRefundKey = "MaxEnergyRefund";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(7),
        new DynamicVar(MaxRefundKey, 3m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var healAmount = GetEffectiveHealAmount(DynamicVars.Heal.BaseValue);
        var alivePets = ChronoArkPartyService.GetAlivePetCreatures(Owner);
        if (alivePets.Count > 0)
        {
            foreach (var pet in alivePets)
            {
                await ChronoArkPartyService.HealInvestigatorTargetAsync(choiceContext, Owner, pet, healAmount);
            }
        }
        else
        {
            await CreatureCmd.Heal(Owner.Creature, healAmount);
        }

        var topDiscard = TwinsDeckHelper.GetDiscardPileTop(Owner);
        var topCost = TwinsDeckHelper.GetEffectiveDeckCost(topDiscard);
        if (topDiscard != null)
        {
            await TwinsDeckHelper.RevealCardsAndConfirmAsync(
                choiceContext,
                Owner,
                [topDiscard],
                TwinsDeckHelper.MakeRevealDiscardTopPrompt(topCost));
        }

        var refund = Math.Min(DynamicVars[MaxRefundKey].IntValue, topCost);
        if (refund > 0)
        {
            await PlayerCmd.GainEnergy(refund, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(3);
        DynamicVars[MaxRefundKey].UpgradeValueBy(1);
    }
}

/// <summary>
/// 月之祝福：0 费 技能 罕见，消耗（升级移除消耗）。先天星辉 3；
/// 查看抽牌堆顶 3 张牌，选 1 张赋予本场战斗「月之祝福」（耗能 +2 并额外释放 1 次）。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaLunarBlessing()
    : SelenaCardBase(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override int InnateStarlightBonus => 3;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        .. HoverTipFactory.FromEnchantment<StarlightEnchantment>(3),
        .. HoverTipFactory.FromEnchantment<LunarBlessingEnchantment>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var topThree = TwinsDeckHelper.GetDrawPileTop(Owner, 3);
        var chosen = await TwinsDeckHelper.ChooseOneFromListAsync(choiceContext, Owner, topThree, SelectionScreenPrompt);
        if (chosen == null)
            return;

        var applied = CardCmd.Enchant<LunarBlessingEnchantment>(chosen, 1m);
        if (applied == null)
        {
            // 若该牌已有其他互斥附魔，至少保证费用 +2 生效避免空操作。
            chosen.EnergyCost.AddThisCombat(2);
        }
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}

/// <summary>
/// 血月：2 费 技能 罕见。对所有持有「日炎」的敌人造成 12/16 点伤害，同时治疗所有持有「月光帷幕」的存活调查员 8/11 点体力值。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaBloodMoon()
    : SelenaCardBase(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12, ValueProp.Unpowered),
        new HealVar(8)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<SolarFlamePower>(),
        HoverTipFactory.FromPower<LunarCurtainPower>()
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner != null
        && (CombatState.HittableEnemies.Any(e => e.IsAlive && e.HasPower<SolarFlamePower>())
            || ChronoArkPartyService.GetAlivePetCreatures(Owner).Any(p => p.HasPower<LunarCurtainPower>()));

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var burningEnemies = (CombatState?.HittableEnemies ?? [])
            .Where(e => e.IsAlive && e.HasPower<SolarFlamePower>())
            .ToList();

        foreach (var enemy in burningEnemies)
        {
            await CreatureCmd.Damage(
                choiceContext,
                enemy,
                DynamicVars.Damage.BaseValue,
                ValueProp.Unpowered,
                this,
                cardPlay);
        }

        var healAmount = GetEffectiveHealAmount(DynamicVars.Heal.BaseValue);
        var curtainAllies = ChronoArkPartyService.GetAlivePetCreatures(Owner)
            .Where(p => p.HasPower<LunarCurtainPower>())
            .ToList();

        foreach (var ally in curtainAllies)
        {
            await ChronoArkPartyService.HealInvestigatorTargetAsync(choiceContext, Owner, ally, healAmount);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars.Heal.UpgradeValueBy(3);
    }
}

/// <summary>
/// 月光之环：2 费 技能 罕见（仅指调查员）。治疗目标调查员两侧相邻的调查员各 8/11 点体力值；
/// 随后二选一：赋予目标「月光帷幕」；或查看抽牌堆底 2 张牌，选 1 张置于抽牌堆顶。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaMoonRing()
    : SelenaCardBase(2, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly), IInvestigatorTargetCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(8)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<LunarCurtainPower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        var healAmount = GetEffectiveHealAmount(DynamicVars.Heal.BaseValue);
        var neighbors = TwinsDeckHelper.GetAdjacentInvestigators(Owner, cardPlay.Target);
        foreach (var ally in neighbors)
        {
            await ChronoArkPartyService.HealInvestigatorTargetAsync(choiceContext, Owner, ally, healAmount);
        }

        if (CombatState == null)
            return;

        var optCurtain = CombatState.CreateCard<SelenaMoonRingCurtainOption>(Owner);
        var optHalo = CombatState.CreateCard<SelenaMoonRingHaloOption>(Owner);
        var chosen = await CardSelectCmd.FromChooseACardScreen(
            choiceContext,
            [optCurtain, optHalo],
            Owner,
            canSkip: false);

        if (chosen is SelenaMoonRingHaloOption)
        {
            var bottomCards = TwinsDeckHelper.GetDrawPileBottom(Owner, 2);
            var picked = await TwinsDeckHelper.ChooseOneFromListAsync(choiceContext, Owner, bottomCards, SelectionScreenPrompt);
            if (picked != null)
            {
                await TwinsDeckHelper.MoveToTopOfDrawPileAsync(picked);
            }
        }
        else if (cardPlay.Target != null && cardPlay.Target.IsAlive)
        {
            await PowerCmd.Apply<LunarCurtainPower>(choiceContext, cardPlay.Target, 1m, caster, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(3);
    }
}

/// <summary>
/// 黑色月亮：2 费 攻击 罕见。造成 10/14 点伤害；查看弃牌堆顶的牌，该牌每有 1 点有效耗能（最多 3/4 点）额外造成 5/7 点伤害。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaBlackMoon()
    : SelenaCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string PerCostKey = "PerCostDamage";
    private const string MaxCostKey = "MaxCountedCost";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10, ValueProp.Move),
        new DynamicVar(PerCostKey, 5m),
        new DynamicVar(MaxCostKey, 3m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var topDiscard = TwinsDeckHelper.GetDiscardPileTop(Owner);
        var topCost = TwinsDeckHelper.GetEffectiveDeckCost(topDiscard);
        if (topDiscard != null)
        {
            await TwinsDeckHelper.RevealCardsAndConfirmAsync(
                choiceContext,
                Owner,
                [topDiscard],
                TwinsDeckHelper.MakeRevealDiscardTopPrompt(topCost));
        }

        var countedCost = Math.Min(DynamicVars[MaxCostKey].IntValue, topCost);
        var totalDamage = DynamicVars.Damage.BaseValue + countedCost * DynamicVars[PerCostKey].BaseValue;

        await DamageCmd.Attack(totalDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars[PerCostKey].UpgradeValueBy(2);
        DynamicVars[MaxCostKey].UpgradeValueBy(1);
    }
}

/// <summary>
/// 流星雨：2 费 攻击 罕见。造成 6/8 点伤害；查看弃牌堆顶的牌，按其有效耗能（最多 3 次）重复释放；
/// 每次额外攻击时，治疗当前体力最低的调查员 3/4 点体力值。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaMeteorShower()
    : SelenaCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6, ValueProp.Move),
        new HealVar(3)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var topDiscard = TwinsDeckHelper.GetDiscardPileTop(Owner);
        var topCost = TwinsDeckHelper.GetEffectiveDeckCost(topDiscard);
        if (topDiscard != null)
        {
            await TwinsDeckHelper.RevealCardsAndConfirmAsync(
                choiceContext,
                Owner,
                [topDiscard],
                TwinsDeckHelper.MakeRevealDiscardTopPrompt(topCost));
        }

        var extraHits = Math.Clamp(topCost, 0, 3);
        var baseDmg = DynamicVars.Damage.BaseValue;
        var healPerHit = GetEffectiveHealAmount(DynamicVars.Heal.BaseValue);

        await DamageCmd.Attack(baseDmg)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        for (var i = 0; i < extraHits; i++)
        {
            if (cardPlay.Target.IsAlive)
            {
                await DamageCmd.Attack(baseDmg)
                    .FromCard(this, cardPlay)
                    .Targeting(cardPlay.Target)
                    .Execute(choiceContext);
            }

            await ChronoArkPartyService.HealLowestInvestigatorAsync(choiceContext, Owner, healPerHit);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Heal.UpgradeValueBy(1);
    }
}
