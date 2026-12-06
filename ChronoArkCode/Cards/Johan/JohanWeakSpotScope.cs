using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 6 弱点追踪镜：0费 技能 罕见，消耗、虚无。抽 1 张牌，获得 1 层补充箭矢，本回合内「保留」牌伤害增加 50%/75%。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanWeakSpotScope()
    : JohanCardBase(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1),
        new PowerVar<ReplenishArrowsPower>(1),
        new PowerVar<WeakSpotScopePower>(50)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Ethereal];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PowerCmd.Apply<ReplenishArrowsPower>(choiceContext, caster, DynamicVars["ReplenishArrowsPower"].BaseValue, caster, this);
        await PowerCmd.Apply<WeakSpotScopePower>(choiceContext, caster, DynamicVars["WeakSpotScopePower"].BaseValue, caster, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["WeakSpotScopePower"].UpgradeValueBy(25);
    }
}
