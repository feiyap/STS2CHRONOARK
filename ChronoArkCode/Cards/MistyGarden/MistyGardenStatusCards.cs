using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.MistyGarden;

/// <summary>抖落灰尘（见习女仆塞入抽牌堆的污染牌）：1 费，消耗，无正面效果。</summary>
[RegisterCard(typeof(StatusCardPool))]
public sealed class ShakeOffDustCard()
    : ChronoArkCardBase(1, CardType.Status, CardRarity.Status, TargetType.None, showInCardLibrary: true)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;
}

/// <summary>痛苦诅咒（魔女诅咒衍生牌）：0 费，消耗。打出施加 1 层残暴的痛苦；回合结束仍留手牌则施加 3 层残暴的痛苦并消耗。</summary>
[RegisterCard(typeof(CurseCardPool))]
public sealed class WitchPainCurseCard()
    : ChronoArkCardBase(0, CardType.Curse, CardRarity.Curse, TargetType.Self, showInCardLibrary: true)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<CruelPainPower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<CruelPainPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override async Task OnTurnEndInHand(PlayerChoiceContext choiceContext)
    {
        await PowerCmd.Apply<CruelPainPower>(choiceContext, Owner.Creature, 3m, Owner.Creature, this);
        await CardCmd.Exhaust(choiceContext, this);
    }
}

/// <summary>弱化诅咒（魔女诅咒衍生牌）：0 费，消耗。打出获得 1 层虚弱；回合结束仍留手牌则获得 2 层虚弱与 2 层脆弱并消耗。</summary>
[RegisterCard(typeof(CurseCardPool))]
public sealed class WitchWeakenCurseCard()
    : ChronoArkCardBase(0, CardType.Curse, CardRarity.Curse, TargetType.Self, showInCardLibrary: true)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromPower<FrailPower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<WeakPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override async Task OnTurnEndInHand(PlayerChoiceContext choiceContext)
    {
        await PowerCmd.Apply<WeakPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, this);
        await PowerCmd.Apply<FrailPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, this);
        await CardCmd.Exhaust(choiceContext, this);
    }
}

/// <summary>保护舞动的草叶（多尔希爵士战斗第 2 回合起发给玩家的露西技能）：0 费，消耗，本回合免疫草叶反伤并触发抽牌回能。</summary>
[RegisterCard(typeof(TokenCardPool))]
public sealed class ProtectDancingGrassCard()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Token, TargetType.Self, showInCardLibrary: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<ProtectDancingGrassPower>(2)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<ProtectDancingGrassPower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ProtectDancingGrassPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars["ProtectDancingGrassPower"].BaseValue,
            Owner.Creature,
            this);
    }
}
