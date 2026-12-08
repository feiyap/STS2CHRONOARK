using ChronoArk.Characters;
using ChronoArk.Enchantments;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Selena;

/// <summary>
/// 星之治愈：1 费 技能 普通（仅指调查员）。治疗目标调查员 7/10 点体力值；
/// 若本回合已打出过至少 2 张牌，额外赋予目标「月光帷幕」（2 回合）。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaStarHeal()
    : SelenaCardBase(1, CardType.Skill, CardRarity.Common, TargetType.AnyAlly), IInvestigatorTargetCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(7)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<LunarCurtainPower>()
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner != null && ChronoArkCombatTracker.For(Owner).CardsPlayedThisTurn >= 2;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await ChronoArkPartyService.HealInvestigatorTargetAsync(
            choiceContext,
            Owner,
            cardPlay.Target,
            GetEffectiveHealAmount(DynamicVars.Heal.BaseValue));

        // 本回合在此牌之前已打出 >= 2 张牌时（兼容含本牌判断前已计入的情况），赋予目标「月光帷幕」。
        var playedBefore = ChronoArkCombatTracker.For(Owner).CardsPlayedThisTurn;
        if (playedBefore >= 2 && cardPlay.Target != null && cardPlay.Target.IsAlive)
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
/// 星风：1 费 技能 普通（仅指调查员）。治疗目标调查员 6/9 点体力值；
/// 查看抽牌堆顶的牌，为该牌的持有者调查员赋予「月光帷幕」；若该牌持有者为露西，返还本次支付的能量。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaStarWind()
    : SelenaCardBase(1, CardType.Skill, CardRarity.Common, TargetType.AnyAlly), IInvestigatorTargetCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(6)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<LunarCurtainPower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await ChronoArkPartyService.HealInvestigatorTargetAsync(
            choiceContext,
            Owner,
            cardPlay.Target,
            GetEffectiveHealAmount(DynamicVars.Heal.BaseValue));

        var topCards = TwinsDeckHelper.GetDrawPileTop(Owner, 1);
        var topCard = topCards.FirstOrDefault();
        if (topCard == null)
            return;

        var topOwnerName = CardOwnerService.GetOwnerDisplayName(topCard);
        await TwinsDeckHelper.RevealCardsAndConfirmAsync(
            choiceContext,
            Owner,
            topCards,
            TwinsDeckHelper.MakeRevealDrawTopOwnerPrompt(topOwnerName));

        var topOwnerId = CardOwnerService.GetOwnerInvestigatorId(topCard);
        if (string.IsNullOrWhiteSpace(topOwnerId))
        {
            var spent = Math.Max(0, cardPlay.Resources.EnergySpent);
            if (spent > 0)
            {
                await PlayerCmd.GainEnergy(spent, Owner);
            }
            return;
        }

        var ownerPet = ChronoArkPartyService.GetPetCreature(Owner, topOwnerId);
        if (ownerPet != null && ownerPet.IsAlive)
        {
            await PowerCmd.Apply<LunarCurtainPower>(choiceContext, ownerPet, 1m, caster, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(3);
    }
}

/// <summary>
/// 明日之星：1 费 技能 普通（仅指调查员）。治疗目标调查员 6/9 点体力值；
/// 查看抽牌堆底 3 张牌，选 1 张置于抽牌堆顶，并使其在抽取前获得「星辉 1/2」。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaRisingStar()
    : SelenaCardBase(1, CardType.Skill, CardRarity.Common, TargetType.AnyAlly), IInvestigatorTargetCard
{
    private const string StarlightKey = "StarlightAmount";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(6),
        new DynamicVar(StarlightKey, 1m)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        HoverTipFactory.FromEnchantment<StarlightEnchantment>(1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await ChronoArkPartyService.HealInvestigatorTargetAsync(
            choiceContext,
            Owner,
            cardPlay.Target,
            GetEffectiveHealAmount(DynamicVars.Heal.BaseValue));

        var bottomCards = TwinsDeckHelper.GetDrawPileBottom(Owner, 3);
        var chosen = await TwinsDeckHelper.ChooseOneFromListAsync(choiceContext, Owner, bottomCards, SelectionScreenPrompt);
        if (chosen != null)
        {
            TwinsDeckHelper.GrantStarlight(chosen, DynamicVars[StarlightKey].IntValue, untilDrawn: true);
            await TwinsDeckHelper.MoveToTopOfDrawPileAsync(chosen);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(3);
        DynamicVars[StarlightKey].UpgradeValueBy(1);
    }
}

/// <summary>
/// 璀璨月光：0 费 技能 普通，消耗。二选一：
/// ① 迷离月光：生成 2 张「月光治愈」加入手牌；
/// ② 璀璨月光：选择 1 张手牌置于抽牌堆顶，生成 1 张携带该牌持有者信息的「月光治愈」加入手牌（若所选牌有效耗能 >= 2，额外附加「月光帷幕」）。
/// 升级：生成的「月光治愈」均为升级版。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaRadiantMoonlight()
    : SelenaCardBase(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<SelenaMoonlightHeal>(),
        HoverTipFactory.FromPower<LunarCurtainPower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState == null)
            return;

        var optTwo = CombatState.CreateCard<SelenaRadiantMoonlightTwoOption>(Owner);
        var optTop = CombatState.CreateCard<SelenaRadiantMoonlightTopOption>(Owner);
        var chosen = await CardSelectCmd.FromChooseACardScreen(
            choiceContext,
            [optTwo, optTop],
            Owner,
            canSkip: false);

        if (chosen is SelenaRadiantMoonlightTopOption)
        {
            var handEligible = Owner.PlayerCombatState?.Hand?.Cards.Where(c => c != this).ToList() ?? [];
            if (handEligible.Count > 0)
            {
                var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 1);
                var picked = (await CardSelectCmd.FromHand(choiceContext, Owner, prefs, c => c != this, this)).FirstOrDefault();
                if (picked != null)
                {
                    var pickedCost = TwinsDeckHelper.GetEffectiveDeckCost(picked);
                    var pickedOwnerId = CardOwnerService.GetOwnerInvestigatorId(picked);
                    await TwinsDeckHelper.MoveToTopOfDrawPileAsync(picked);

                    var healCard = CombatState.CreateCard<SelenaMoonlightHeal>(Owner);
                    if (IsUpgraded)
                        healCard.UpgradeInternal();
                    healCard.ConfigureFromToppedCard(pickedOwnerId, grantLunarCurtain: pickedCost >= 2);
                    await CardPileCmd.AddGeneratedCardToCombat(healCard, PileType.Hand, Owner);
                    return;
                }
            }
        }

        // 迷离月光（或无手牌可放回时的兜底）：生成 2 张月光治愈加入手牌。
        for (var i = 0; i < 2; i++)
        {
            var healCard = CombatState.CreateCard<SelenaMoonlightHeal>(Owner);
            if (IsUpgraded)
                healCard.UpgradeInternal();
            await CardPileCmd.AddGeneratedCardToCombat(healCard, PileType.Hand, Owner);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// 月光治愈（衍生牌）：1 费 技能 衍生，消耗（仅指调查员）。
/// 治疗目标调查员 5/7 点体力值；若由「璀璨月光」放回手牌生成，额外治疗放回牌的持有者 4/6 点体力值（露西牌则治疗全体调查员 3/5 点），
/// 若放回牌有效耗能 >= 2 则同时赋予目标「月光帷幕」。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class SelenaMoonlightHeal()
    : SelenaCardBase(1, CardType.Skill, CardRarity.Token, TargetType.AnyAlly), IInvestigatorTargetCard
{
    private const string BonusOwnerHealKey = "OwnerHeal";
    private const string AllHealKey = "AllHeal";

    private bool _hasToppedCardBonus;
    private string? _toppedOwnerId;
    private bool _grantsLunarCurtain;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(5),
        new DynamicVar(BonusOwnerHealKey, 4m),
        new DynamicVar(AllHealKey, 3m)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, .. base.CanonicalKeywords];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<LunarCurtainPower>()
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && (_hasToppedCardBonus || _grantsLunarCurtain);

    public void ConfigureFromToppedCard(string? ownerInvestigatorId, bool grantLunarCurtain)
    {
        _hasToppedCardBonus = true;
        _toppedOwnerId = ownerInvestigatorId;
        _grantsLunarCurtain = grantLunarCurtain;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await ChronoArkPartyService.HealInvestigatorTargetAsync(
            choiceContext,
            Owner,
            cardPlay.Target,
            GetEffectiveHealAmount(DynamicVars.Heal.BaseValue));

        if (_grantsLunarCurtain && cardPlay.Target != null && cardPlay.Target.IsAlive)
        {
            await PowerCmd.Apply<LunarCurtainPower>(choiceContext, cardPlay.Target, 1m, caster, this);
        }

        if (!_hasToppedCardBonus)
            return;

        if (string.IsNullOrWhiteSpace(_toppedOwnerId))
        {
            var allHeal = GetEffectiveHealAmount(DynamicVars[AllHealKey].BaseValue);
            foreach (var pet in ChronoArkPartyService.GetAlivePetCreatures(Owner))
            {
                await ChronoArkPartyService.HealInvestigatorTargetAsync(choiceContext, Owner, pet, allHeal);
            }
        }
        else
        {
            var ownerPet = ChronoArkPartyService.GetPetCreature(Owner, _toppedOwnerId);
            if (ownerPet != null && ownerPet.IsAlive)
            {
                await ChronoArkPartyService.HealInvestigatorTargetAsync(
                    choiceContext,
                    Owner,
                    ownerPet,
                    GetEffectiveHealAmount(DynamicVars[BonusOwnerHealKey].BaseValue));
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(2);
        DynamicVars[BonusOwnerHealKey].UpgradeValueBy(2);
        DynamicVars[AllHealKey].UpgradeValueBy(2);
    }
}
