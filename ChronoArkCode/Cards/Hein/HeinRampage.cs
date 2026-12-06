using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 12 暴走：0费 技能 稀有，消耗。
/// 使所有存活调查员获得 1 层「暴走」重放能力（升级：2 层）。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinRampage()
    : HeinCardBase(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string BaseRepeatsKey = "BaseRepeats";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(BaseRepeatsKey, 1m)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var stacks = DynamicVars[BaseRepeatsKey].IntValue;
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        var investigators = ChronoArkPartyService.GetAlivePetCreatures(Owner);

        if (investigators.Count > 0)
        {
            foreach (var pet in investigators)
            {
                await PowerCmd.Apply<RampagePower>(choiceContext, pet, stacks, caster, this);
            }
        }
        else
        {
            await PowerCmd.Apply<RampagePower>(choiceContext, Owner.Creature, stacks, caster, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars[BaseRepeatsKey].UpgradeValueBy(1);
    }
}
