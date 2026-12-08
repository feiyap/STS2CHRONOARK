using ChronoArk.Cards;
using ChronoArk.Monsters.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 「嘲讽」目标限制补丁：当场上有存活的「嘲讽」敌人时，普通单体攻击牌无法指定其他非嘲讽敌人。
/// 实现 <see cref="IIgnoreTauntCard" /> 且 <c>IgnoresTaunt == true</c> 的卡牌可无视此限制。
/// </summary>
public sealed class TauntTargetingPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_taunt_targeting";
    public static string Description => "Prevent single-target attack cards from targeting non-Taunt enemies while a Taunt enemy is alive";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(CardModel), nameof(CardModel.IsValidTarget))
    ];

    internal static bool IsBlockedByTaunt(CardModel card, Creature? target)
    {
        if (target == null)
            return false;

        if (card.Type != CardType.Attack || card.TargetType != TargetType.AnyEnemy)
            return false;

        if (target.Side != CombatSide.Enemy || target.CombatState == null)
            return false;

        if (card is IIgnoreTauntCard { IgnoresTaunt: true })
            return false;

        if (target.HasPower<TauntPower>())
            return false;

        return target.CombatState.HittableEnemies
            .Any(e => e.IsAlive && e.HasPower<TauntPower>());
    }

    public static void Postfix(CardModel __instance, Creature? target, ref bool __result)
    {
        if (!__result || target == null)
            return;

        // 调查员指向性技能（基础治疗、基础格挡）仅能以存活友方调查员 Pet 为目标。
        if (__instance is IInvestigatorTargetCard)
        {
            if (target.PetOwner != __instance.Owner || target.Monster is not InvestigatorPetMonsterBase)
            {
                __result = false;
            }
            return;
        }

        if (IsBlockedByTaunt(__instance, target))
        {
            __result = false;
        }
    }
}

/// <summary>
/// 「腐烂的食物」治疗减半与受疗解除补丁：拦截 <see cref="CreatureCmd.Heal" />，在目标带有「腐烂的食物」时将治疗量减半并在本次治疗后解除该减益。
/// </summary>
public sealed class RottenFoodHealPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_rotten_food_heal";
    public static string Description => "Halve healing received while affected by RottenFoodPower and cleanse it afterward";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(CreatureCmd), nameof(CreatureCmd.Heal), [typeof(Creature), typeof(decimal), typeof(bool)])
    ];

    public static void Prefix(Creature? creature, ref decimal amount, out bool __state)
    {
        __state = false;
        if (creature == null || amount <= 0m || !creature.HasPower<RottenFoodPower>())
            return;

        amount = Math.Floor(amount * 0.5m);
        __state = true;
    }

    public static void Postfix(Creature? creature, bool __state, ref Task __result)
    {
        if (!__state || creature == null)
            return;

        __result = RemoveRottenFoodAfterHealAsync(__result, creature);
    }

    private static async Task RemoveRottenFoodAfterHealAsync(Task healTask, Creature creature)
    {
        await healTask;
        var power = creature.GetPower<RottenFoodPower>();
        if (power != null)
        {
            await PowerCmd.Remove(power);
        }
    }
}
