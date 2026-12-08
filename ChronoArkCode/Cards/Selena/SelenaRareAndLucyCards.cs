using ChronoArk.Cards.Helia;
using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Selena;

/// <summary>
/// 日食：1→0 费 技能 稀有，消耗。
/// 免费自动打出手中当前耗能最高的 1 张其他牌；若该牌未被消耗，则将其置于抽牌堆最上方。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaEclipse()
    : SelenaCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = Owner.PlayerCombatState?.Hand?.Cards.Where(c => c != this).ToList() ?? [];
        if (hand.Count == 0)
            return;

        var highest = hand
            .OrderByDescending(c => c.EnergyCost.CostsX ? 0 : Math.Max(0, c.EnergyCost.GetResolved()))
            .First();

        Creature? autoTarget = null;
        if (highest is IInvestigatorTargetCard)
        {
            var lowestMember = ChronoArkPartyService.GetAliveMembers(Owner)
                .OrderBy(m => (decimal)m.CurrentHp / Math.Max(1, m.MaxHp))
                .FirstOrDefault();
            autoTarget = lowestMember != null
                ? ChronoArkPartyService.GetPetCreature(Owner, lowestMember.Id)
                : ChronoArkPartyService.GetAlivePetCreatures(Owner).FirstOrDefault();
        }
        else if (highest.TargetType == TargetType.AnyEnemy)
        {
            var enemies = (CombatState?.HittableEnemies ?? []).Where(e => e.IsAlive).ToList();
            // 若该牌不无视嘲讽且存在嘲讽敌人，自动瞄准嘲讽敌人。
            if (highest is not IIgnoreTauntCard { IgnoresTaunt: true })
            {
                var taunters = enemies.Where(e => e.HasPower<TauntPower>()).ToList();
                if (taunters.Count > 0)
                    enemies = taunters;
            }

            autoTarget = Owner.RunState.Rng.CombatTargets.NextItem(enemies);
        }

        await CardCmd.AutoPlay(choiceContext, highest, autoTarget, AutoPlayType.Default);

        if (highest.Pile != null
            && highest.Pile.Type != PileType.Exhaust
            && highest.Pile.Type != PileType.None)
        {
            await TwinsDeckHelper.MoveToTopOfDrawPileAsync(highest);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>
/// 月海：1 费 技能 稀有（仅指调查员）。
/// 赋予目标调查员「月光帷幕」，赛琳娜获得 5/8 层「月海」能力，并治疗目标以外的所有存活调查员 7/10 点体力值。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaLunarSea()
    : SelenaCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.AnyAlly), IInvestigatorTargetCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<LunarSeaPower>(5),
        new HealVar(7)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<LunarCurtainPower>(),
        HoverTipFactory.FromPower<LunarSeaPower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;

        if (cardPlay.Target != null && cardPlay.Target.IsAlive)
        {
            await PowerCmd.Apply<LunarCurtainPower>(choiceContext, cardPlay.Target, 1m, caster, this);
        }

        await PowerCmd.Apply<LunarSeaPower>(
            choiceContext,
            caster,
            DynamicVars["LunarSeaPower"].BaseValue,
            caster,
            this);

        var healAmount = GetEffectiveHealAmount(DynamicVars.Heal.BaseValue);
        var others = ChronoArkPartyService.GetAlivePetCreatures(Owner)
            .Where(p => p != cardPlay.Target)
            .ToList();

        foreach (var ally in others)
        {
            await ChronoArkPartyService.HealInvestigatorTargetAsync(choiceContext, Owner, ally, healAmount);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["LunarSeaPower"].UpgradeValueBy(3);
        DynamicVars.Heal.UpgradeValueBy(3);
    }
}

/// <summary>
/// 月亮之泪：1 费 技能 稀有，保留。治疗所有存活调查员 6/9 点体力值；
/// 握在手牌中若与「太阳之泪」相邻，放逐二者并在抽牌堆顶为每名存活调查员各生成 1 张「带食月落」。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaTearsOfTheMoon()
    : SelenaCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(6)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, .. base.CanonicalKeywords];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<HeliaTearsOfTheSun>(),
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

                return (i > 0 && hand[i - 1] is HeliaTearsOfTheSun)
                    || (i + 1 < hand.Count && hand[i + 1] is HeliaTearsOfTheSun);
            }

            return false;
        }
    }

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
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(3);
    }
}

/// <summary>
/// 观测（双子解锁露西罕见牌）：0 费 技能 罕见（持有者：露西）。
/// 抽 2/3 张牌。握在手牌中时，卡面实时显示当前抽牌堆顶第 1~3 张牌的名称与有效耗能。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class LucyObservation()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private static readonly string[] TwinIds = [InvestigatorRegistry.HeliaId, InvestigatorRegistry.SelenaId];

    public override string[]? RequiredAnyInvestigatorIds => TwinIds;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2),
        new StringVar("TopPreview", "—")
    ];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);

        if (Pile?.Type == PileType.Hand && Owner != null)
        {
            var topCards = TwinsDeckHelper.GetDrawPileTop(Owner, 3);
            var preview = topCards.Count == 0
                ? "无"
                : string.Join(" / ", topCards.Select((c, i) => $"{i + 1}.{c.Title}({TwinsDeckHelper.GetEffectiveDeckCost(c)})"));
            description.Add("TopPreview", preview);
        }
        else
        {
            description.Add("TopPreview", "—");
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}

/// <summary>
/// 天体队列（双子解锁露西罕见牌）：0 费 技能 罕见，消耗（持有者：露西）。
/// 浏览抽牌堆，按当前存活调查员人数依次选择等量卡牌置于抽牌堆顶（升级：额外抽 1 张牌）。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class LucyCelestialAlignment()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private static readonly string[] TwinIds = [InvestigatorRegistry.HeliaId, InvestigatorRegistry.SelenaId];

    public override string[]? RequiredAnyInvestigatorIds => TwinIds;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var picks = Math.Max(1, ChronoArkPartyService.GetAliveCount(Owner));
        var remaining = (Owner.PlayerCombatState?.DrawPile?.Cards ?? []).ToList();
        var chosenSequence = new List<CardModel>();

        for (var i = 0; i < picks && remaining.Count > 0; i++)
        {
            var picked = await TwinsDeckHelper.ChooseOneFromListAsync(choiceContext, Owner, remaining, SelectionScreenPrompt);
            if (picked == null)
                break;

            chosenSequence.Add(picked);
            remaining.Remove(picked);
        }

        // 倒序置顶，保证玩家第 1 张选的牌位于抽牌堆最顶端、第 2 张位于第 2 位，依此类推。
        for (var i = chosenSequence.Count - 1; i >= 0; i--)
        {
            await TwinsDeckHelper.MoveToTopOfDrawPileAsync(chosenSequence[i]);
        }

        if (IsUpgraded)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>「璀璨月光」选项：迷离月光（生成 2 张月光治愈）。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaRadiantMoonlightTwoOption()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false);

/// <summary>「璀璨月光」选项：璀璨月光（手牌置顶并生成强化月光治愈）。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaRadiantMoonlightTopOption()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false);

/// <summary>「月光之环」选项：神圣之环（赋予目标月光帷幕）。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaMoonRingCurtainOption()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false);

/// <summary>「月光之环」选项：神秘光环（查看抽牌堆底 2 张选 1 张置顶）。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaMoonRingHaloOption()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false);
