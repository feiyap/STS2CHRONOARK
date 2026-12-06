using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 5 威胁：1费 技能 普通。给予所有敌人 1 层虚弱、1 层易伤、1 层脆弱。（升级：重复 1 次。）
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinIntimidate()
    : HeinCardBase(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<WeakPower>(1),
        new PowerVar<VulnerablePower>(1),
        new PowerVar<FrailPower>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var repeats = IsUpgraded ? 2 : 1;
        for (var i = 0; i < repeats; i++)
        {
            var enemies = (CombatState?.HittableEnemies ?? []).Where(e => e.IsAlive).ToList();
            foreach (var enemy in enemies)
            {
                await PowerCmd.Apply<WeakPower>(choiceContext, enemy, DynamicVars["WeakPower"].BaseValue, Owner.Creature, this);
                await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, DynamicVars["VulnerablePower"].BaseValue, Owner.Creature, this);
                await PowerCmd.Apply<FrailPower>(choiceContext, enemy, DynamicVars["FrailPower"].BaseValue, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
    }
}
