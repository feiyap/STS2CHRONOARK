using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 3 弱点识破：0费 技能 罕见，消耗。给予 5 层弱点（升级：7 层）；自身每有 1 层力量，额外给予 1 层弱点。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinIdentifyWeakness()
    : HeinCardBase(0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<WeakPointPower>(5)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        var strength = Math.Max(0, caster.GetPowerAmount<StrengthPower>());
        var totalStacks = DynamicVars["WeakPointPower"].BaseValue + strength;

        await PowerCmd.Apply<WeakPointPower>(choiceContext, cardPlay.Target, totalStacks, caster, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["WeakPointPower"].UpgradeValueBy(2);
    }
}
