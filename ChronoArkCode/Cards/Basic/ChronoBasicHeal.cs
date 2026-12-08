using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Basic;

/// <summary>基础治疗：1 费 技能，治疗目标调查员 5 / 8 点体力值（遵循体力极限恢复规则）。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class ChronoBasicHeal()
    : ChronoArkCardBase(1, CardType.Skill, CardRarity.Basic, TargetType.AnyAlly), IInvestigatorTargetCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(5)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = GetEffectiveHealAmount(DynamicVars.Heal.BaseValue);
        await ChronoArkPartyService.HealInvestigatorTargetAsync(choiceContext, Owner, cardPlay.Target, amount);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(3);
    }
}
