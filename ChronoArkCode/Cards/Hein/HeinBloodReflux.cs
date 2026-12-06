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
/// 6 血液逆流：1费 能力 罕见。每当你（海因）失去生命时，回复 1/2 点生命。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinBloodReflux()
    : HeinCardBase(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<BloodRefluxPower>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await PowerCmd.Apply<BloodRefluxPower>(choiceContext, caster, DynamicVars["BloodRefluxPower"].BaseValue, caster, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["BloodRefluxPower"].UpgradeValueBy(1);
    }
}
