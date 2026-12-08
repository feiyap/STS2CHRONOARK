using ChronoArk.Cards.Selena;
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
/// 太阳耀斑：2→1 费 能力 稀有。给予所有敌人 1 层「日炎」；本场战斗中「日炎」最大叠加上限提升至 3 层。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaSolarFlare()
    : HeliaCardBase(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<SolarFlamePower>(1)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<SolarFlamePower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await PowerCmd.Apply<SolarFlarePower>(choiceContext, caster, 1m, caster, this);

        var enemies = (CombatState?.HittableEnemies ?? []).Where(e => e.IsAlive).ToList();
        foreach (var enemy in enemies)
        {
            await PowerCmd.Apply<SolarFlamePower>(
                choiceContext,
                enemy,
                DynamicVars["SolarFlamePower"].BaseValue,
                caster,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>
/// 太阳暴雨：3 费 攻击 稀有。造成 9/12 点伤害；查看抽牌堆顶 3 张牌，按 3 张牌有效耗能之和重复释放（无连击上限），重复伤害减半。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaSolarStorm()
    : HeliaCardBase(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9, ValueProp.Move)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var topThree = TwinsDeckHelper.GetDrawPileTop(Owner, 3);
        var extraHits = topThree.Sum(TwinsDeckHelper.GetEffectiveDeckCost);
        if (topThree.Count > 0)
        {
            var detail = $"合计 {extraHits}（{string.Join(" + ", topThree.Select(TwinsDeckHelper.GetEffectiveDeckCost))}）";
            await TwinsDeckHelper.RevealCardsAndConfirmAsync(
                choiceContext,
                Owner,
                topThree,
                TwinsDeckHelper.MakeRevealDrawTopMultiPrompt(topThree.Count, detail));
        }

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
        DynamicVars.Damage.UpgradeValueBy(3);
    }
}

/// <summary>
/// 太阳之泪：1 费 攻击 稀有，保留。造成 12/16 点伤害并给予 1 层「日炎」。
/// 握在手牌中若与「月亮之泪」相邻，放逐二者并在抽牌堆顶为每名存活调查员各生成 1 张「带食月落」。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaTearsOfTheSun()
    : HeliaCardBase(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12, ValueProp.Move),
        new PowerVar<SolarFlamePower>(1)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, .. base.CanonicalKeywords];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<SolarFlamePower>(),
        HoverTipFactory.FromCard<SelenaTearsOfTheMoon>(),
        HoverTipFactory.FromCard<TwinsSelenerion>()
    ];

    protected override bool ShouldGlowGoldInternal
    {
        get
        {
            var hand = Owner?.PlayerCombatState?.Hand?.Cards;
            if (CombatState == null || hand == null)
                return false;

            for (var i = 0; i < hand.Count; i++)
            {
                if (hand[i] != this)
                    continue;

                return (i > 0 && hand[i - 1] is SelenaTearsOfTheMoon)
                    || (i + 1 < hand.Count && hand[i + 1] is SelenaTearsOfTheMoon);
            }

            return false;
        }
    }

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
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}

/// <summary>
/// 带食月落（双子终极合体衍生牌）：1 费 攻击 衍生，消耗。先天星辉 8；
/// 对所有敌人造成 16/22 点伤害，治疗所有存活调查员 6/8 点体力值，抽 1 张牌。
/// （生成时会动态绑定至对应存活调查员持有者。）
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class TwinsSelenerion()
    : ChronoArkCardBase(1, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    public override int InnateStarlightBonus => 8;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(16, ValueProp.Move),
        new HealVar(6),
        new CardsVar(1)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, .. base.CanonicalKeywords];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        HoverTipFactory.FromEnchantment<StarlightEnchantment>(8);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState != null)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState)
                .Execute(choiceContext);
        }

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

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars.Heal.UpgradeValueBy(2);
    }
}

/// <summary>「日光之环」二选一选项：火焰环（给命中敌人施加 1 层日炎）。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaSunRingFlameOption()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false);

/// <summary>「日光之环」二选一选项：神秘光环（查看抽牌堆底 2 张选 1 张置顶）。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeliaSunRingHaloOption()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false);
