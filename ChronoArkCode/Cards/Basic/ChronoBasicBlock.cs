using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Basic;

/// <summary>基础格挡：0 费 技能，使目标调查员获得 5 / 8 点格挡。</summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class ChronoBasicBlock()
    : ChronoArkCardBase(0, CardType.Skill, CardRarity.Basic, TargetType.AnyAlly), IInvestigatorTargetCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5, ValueProp.Move)
    ];

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];

    public override bool GainsBlock => true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? Owner.Creature;
        await CreatureCmd.GainBlock(target, DynamicVars.Block, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
    }
}
