using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Relics.Hein;

/// <summary>
/// 海因被动遗物「狂气」：释放技能（牌）击杀敌人时，将释放技能的一半伤害追加释放给随机敌人。
/// </summary>
[RegisterRelic(typeof(ChronoArkRelicPool))]
public sealed class HeinFrenzyRelic : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override RelicAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Relic(nameof(HeinFrenzyRelic), "burning_blood");

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (Owner == null || cardSource == null || target.Side == Owner.Creature.Side)
            return;

        // 仅当由海因持有的卡牌击杀敌人时触发「狂气」追伤。
        var isHeinCard = string.Equals(
            CardOwnerService.GetOwnerInvestigatorId(cardSource),
            InvestigatorRegistry.HeinId,
            StringComparison.OrdinalIgnoreCase);
        if (!isHeinCard)
            return;

        if (!result.WasTargetKilled || result.TotalDamage <= 0)
            return;

        var bonusDamage = (int)Math.Floor(result.TotalDamage / 2m);
        if (bonusDamage <= 0)
            return;

        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        var candidates = combatState.HittableEnemies.Where(e => e != target && e.IsAlive).ToList();
        var nextTarget = Owner.RunState.Rng.CombatTargets.NextItem(candidates);
        if (nextTarget == null)
            return;

        var heinCaster = ChronoArkPartyService.GetPetCreature(Owner, InvestigatorRegistry.HeinId) ?? Owner.Creature;
        Flash();
        await CreatureCmd.Damage(
            choiceContext,
            nextTarget,
            bonusDamage,
            ValueProp.Unpowered,
            heinCaster);
    }
}
