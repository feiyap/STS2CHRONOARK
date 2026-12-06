using ChronoArk.Characters;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Basic;

/// <summary>
/// 加速：0 费技能，消耗。选择 1 张手牌使其在本场战斗内耗能 -1。（升级：抽 2 张牌。）
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class LucyAccelerate()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 1);
        var selected = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            prefs,
            c => c != this,
            this)).FirstOrDefault();

        selected?.EnergyCost.AddThisCombat(-1);

        if (IsUpgraded)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
    }
}
