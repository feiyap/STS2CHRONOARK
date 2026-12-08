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
/// 日光之环：2 费 攻击 罕见。攻击与目标「嘲讽」状态相同的所有敌人，造成 11/15 点伤害；
/// 随后二选一：给命中的所有敌人施加 1 层「日炎」；或查看抽牌堆底 2 张牌，选 1 张置于抽牌堆顶。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaSunRing()
    : HeliaCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(11, ValueProp.Move),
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
        var targetHasTaunt = cardPlay.Target.HasPower<TauntPower>();

        var sameTauntEnemies = (CombatState?.HittableEnemies ?? [])
            .Where(e => e.IsAlive && e.HasPower<TauntPower>() == targetHasTaunt)
            .ToList();
        if (!sameTauntEnemies.Contains(cardPlay.Target) && cardPlay.Target.IsAlive)
        {
            sameTauntEnemies.Insert(0, cardPlay.Target);
        }

        foreach (var enemy in sameTauntEnemies)
        {
            if (!enemy.IsAlive)
                continue;

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(enemy)
                .Execute(choiceContext);
        }

        if (CombatState == null)
            return;

        var optFlame = CombatState.CreateCard<HeliaSunRingFlameOption>(Owner);
        var optHalo = CombatState.CreateCard<HeliaSunRingHaloOption>(Owner);
        var chosen = await CardSelectCmd.FromChooseACardScreen(
            choiceContext,
            [optFlame, optHalo],
            Owner,
            canSkip: false);

        if (chosen is HeliaSunRingHaloOption)
        {
            var bottomCards = TwinsDeckHelper.GetDrawPileBottom(Owner, 2);
            var picked = await TwinsDeckHelper.ChooseOneFromListAsync(choiceContext, Owner, bottomCards, SelectionScreenPrompt);
            if (picked != null)
            {
                await TwinsDeckHelper.MoveToTopOfDrawPileAsync(picked);
            }
        }
        else
        {
            foreach (var enemy in sameTauntEnemies.Where(e => e.IsAlive))
            {
                await PowerCmd.Apply<SolarFlamePower>(
                    choiceContext,
                    enemy,
                    DynamicVars["SolarFlamePower"].BaseValue,
                    caster,
                    this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}

/// <summary>
/// 火花箭：2 费 攻击 罕见。造成 8/10 点伤害；查看抽牌堆顶 3 张牌，按其中最高有效耗能（上限 4 次）重复释放，重复伤害减半。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaFlameArrow()
    : HeliaCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8, ValueProp.Move)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var topThree = TwinsDeckHelper.GetDrawPileTop(Owner, 3);
        var maxCost = topThree.Count > 0 ? topThree.Max(TwinsDeckHelper.GetEffectiveDeckCost) : 0;
        if (topThree.Count > 0)
        {
            var detail = $"最高 {maxCost}（{string.Join(" / ", topThree.Select(TwinsDeckHelper.GetEffectiveDeckCost))}）";
            await TwinsDeckHelper.RevealCardsAndConfirmAsync(
                choiceContext,
                Owner,
                topThree,
                TwinsDeckHelper.MakeRevealDrawTopMultiPrompt(topThree.Count, detail));
        }

        var extraHits = Math.Clamp(maxCost, 0, 4);

        var baseDmg = DynamicVars.Damage.BaseValue;
        await DamageCmd.Attack(baseDmg)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (extraHits > 0 && cardPlay.Target.IsAlive)
        {
            var halfDmg = Math.Max(1m, Math.Floor(baseDmg * 0.5m));
            await DamageCmd.Attack(halfDmg)
                .WithHitCount(extraHits)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
    }
}

/// <summary>
/// 太阳雷电：3 费 攻击 罕见。造成 18/24 点伤害；查看抽牌堆顶的牌，获得等同于该牌有效耗能的能量（最多 3/4 点）。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaSolarBolt()
    : HeliaCardBase(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    private const string MaxRefundKey = "MaxEnergyRefund";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(18, ValueProp.Move),
        new DynamicVar(MaxRefundKey, 3m)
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

        var refund = Math.Min(DynamicVars[MaxRefundKey].IntValue, topCost);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (refund > 0)
        {
            await PlayerCmd.GainEnergy(refund, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars[MaxRefundKey].UpgradeValueBy(1);
    }
}

/// <summary>
/// 星之祝福：0 费 技能 罕见，消耗（升级移除消耗）。先天星辉 4；
/// 查看抽牌堆顶 3 张牌，选 1 张赋予本场战斗「星辉 2/3」并抽 1 张牌。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaStarBlessing()
    : HeliaCardBase(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string StarlightKey = "StarlightAmount";

    public override int InnateStarlightBonus => 4;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StarlightKey, 2m),
        new CardsVar(1)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        HoverTipFactory.FromEnchantment<StarlightEnchantment>(4);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var topThree = TwinsDeckHelper.GetDrawPileTop(Owner, 3);
        var chosen = await TwinsDeckHelper.ChooseOneFromListAsync(choiceContext, Owner, topThree, SelectionScreenPrompt);
        if (chosen != null)
        {
            TwinsDeckHelper.GrantStarlight(chosen, DynamicVars[StarlightKey].IntValue, untilDrawn: false);
        }

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[StarlightKey].UpgradeValueBy(1);
        RemoveKeyword(CardKeyword.Exhaust);
    }
}

/// <summary>
/// 红焰：2 费 攻击 罕见。造成 14/18 点伤害，给予 1 层「日炎」；
/// 若任意存活调查员持有「月光帷幕」，额外给予 1 层「日炎」并立即触发 1 次目标的日炎伤害。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaSolarProminence()
    : HeliaCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(14, ValueProp.Move),
        new PowerVar<SolarFlamePower>(1)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<SolarFlamePower>(),
        HoverTipFactory.FromPower<LunarCurtainPower>()
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner != null
        && (ChronoArkPartyService.GetAlivePetCreatures(Owner).Any(p => p.HasPower<LunarCurtainPower>())
            || Owner.Creature.HasPower<LunarCurtainPower>());

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (!cardPlay.Target.IsAlive)
            return;

        var hasLunarCurtain = ChronoArkPartyService.GetAlivePetCreatures(Owner)
            .Any(p => p.HasPower<LunarCurtainPower>()) || Owner.Creature.HasPower<LunarCurtainPower>();

        var stacks = DynamicVars["SolarFlamePower"].IntValue + (hasLunarCurtain ? 1 : 0);
        await PowerCmd.Apply<SolarFlamePower>(choiceContext, cardPlay.Target, stacks, caster, this);

        if (hasLunarCurtain && cardPlay.Target.IsAlive)
        {
            var solar = cardPlay.Target.GetPower<SolarFlamePower>();
            if (solar != null)
            {
                await solar.TriggerImmediateBurstAsync(choiceContext);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}

/// <summary>
/// 太阳风：1→0 费 攻击 罕见，保留，无视嘲讽。造成 12/16 点伤害。
/// 平时不可打出；握在手牌期间，当本回合有任意角色获得痛苦减益（日炎/灼烧/出血/中毒等）后解锁可打出。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaSolarWind()
    : HeliaCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12, ValueProp.Move)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, .. base.CanonicalKeywords];

    protected override bool IsPlayable =>
        Owner != null && ChronoArkCombatTracker.For(Owner).SolarWindUnlockedThisTurn;

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && IsPlayable;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}
