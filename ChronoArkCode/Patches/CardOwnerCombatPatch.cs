using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 卡牌持有者攻击发起者补丁：
/// 当调查员持有的攻击牌创建 <see cref="AttackCommand" /> 时，将攻击发起者（<c>Attacker</c>）重定向至对应调查员 Pet，
/// 使攻击动画、力量/活力/虚弱、反伤、击杀回调等均由该持有者独立结算。
/// </summary>
public sealed class CardOwnerAttackCommandPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_card_owner_attack_command";
    public static string Description => "Redirect AttackCommand.Attacker to the card owner's active investigator creature";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(AttackCommand), nameof(AttackCommand.FromCard), [typeof(CardModel), typeof(CardPlay)])
    ];

    public static void Postfix(AttackCommand __instance, CardModel card)
    {
        var caster = CardOwnerService.GetEffectiveCasterCreature(card);
        if (caster == null || caster == __instance.Attacker)
            return;

        __instance.Attacker = caster;
        __instance._attackerAnimDelay = 0.25f;
    }
}

/// <summary>
/// 卡牌持有者伤害计算补丁：
/// 在 <see cref="Hook.ModifyDamage" /> 中，若来源为持有者归属调查员的卡牌且传入的 <c>dealer</c> 仍为露西本体，
/// 将 <c>dealer</c> 重定向至该调查员 Pet（阵亡时置 null），使手牌预览与实际伤害均只计算持有者自身属性。
/// </summary>
public sealed class CardOwnerModifyDamagePatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_card_owner_modify_damage";
    public static string Description => "Ensure damage calculation and preview use only the card owner's stats";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(Hook), nameof(Hook.ModifyDamage))
    ];

    public static void Prefix(ref Creature? dealer, CardModel? cardSource)
    {
        if (cardSource == null || dealer == null || cardSource.Owner == null)
            return;

        if (dealer != cardSource.Owner.Creature)
            return;

        if (string.IsNullOrWhiteSpace(CardOwnerService.GetOwnerInvestigatorId(cardSource)))
            return;

        dealer = CardOwnerService.GetEffectiveCasterCreature(cardSource);
    }
}

/// <summary>
/// 卡牌持有者伤害预览结果补丁：
/// 同步重定向 <see cref="CreatureCmd.GetDamageResultsPreview" /> 中的 <c>dealer</c>，确保悬停预览精确一致。
/// </summary>
public sealed class CardOwnerDamagePreviewPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_card_owner_damage_preview";
    public static string Description => "Redirect CreatureCmd.GetDamageResultsPreview dealer to the card owner creature";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(CreatureCmd), nameof(CreatureCmd.GetDamageResultsPreview))
    ];

    public static void Prefix(ref Creature? dealer, CardModel? cardSource)
    {
        if (cardSource == null || dealer == null || cardSource.Owner == null)
            return;

        if (dealer != cardSource.Owner.Creature)
            return;

        if (string.IsNullOrWhiteSpace(CardOwnerService.GetOwnerInvestigatorId(cardSource)))
            return;

        dealer = CardOwnerService.GetEffectiveCasterCreature(cardSource);
    }
}

/// <summary>
/// 卡牌持有者敏捷格挡计算补丁：
/// 原版 <see cref="DexterityPower" /> 直接按 <c>cardSource.Owner.Creature</c> 判定，
/// 此处拦截调查员持有的卡牌，使其仅计算卡牌持有者自身的敏捷层数。
/// </summary>
public sealed class CardOwnerDexterityPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_card_owner_dexterity";
    public static string Description => "Apply DexterityPower to cards based on their effective investigator owner";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(DexterityPower), nameof(DexterityPower.ModifyBlockAdditive))
    ];

    public static bool Prefix(
        DexterityPower __instance,
        ValueProp props,
        CardModel? cardSource,
        ref decimal __result)
    {
        if (cardSource == null || string.IsNullOrWhiteSpace(CardOwnerService.GetOwnerInvestigatorId(cardSource)))
            return true;

        var caster = CardOwnerService.GetEffectiveCasterCreature(cardSource);
        if (caster == null || __instance.Owner != caster || !props.IsPoweredCardOrMonsterMoveBlock())
        {
            __result = 0m;
            return false;
        }

        __result = __instance.Amount;
        return false;
    }
}

/// <summary>
/// 卡牌持有者脆弱格挡计算补丁：
/// 对于调查员持有的卡牌，脆弱减益仅按该卡牌持有者自身是否带有脆弱来计算（不混用露西或其他调查员状态）。
/// </summary>
public sealed class CardOwnerFrailPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_card_owner_frail";
    public static string Description => "Apply FrailPower to cards based on their effective investigator owner";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(FrailPower), nameof(FrailPower.ModifyBlockMultiplicative))
    ];

    public static bool Prefix(
        FrailPower __instance,
        ValueProp props,
        CardModel? cardSource,
        ref decimal __result)
    {
        if (cardSource == null || string.IsNullOrWhiteSpace(CardOwnerService.GetOwnerInvestigatorId(cardSource)))
            return true;

        var caster = CardOwnerService.GetEffectiveCasterCreature(cardSource);
        if (caster == null || __instance.Owner != caster || !props.IsPoweredCardOrMonsterMoveBlock())
        {
            __result = 1m;
            return false;
        }

        __result = 0.75m;
        return false;
    }
}

/// <summary>
/// 调查员阵亡禁打补丁：
/// 当调查员彻底阵亡（非濒死）期间，其持有的专属牌与绑定的基础牌在手牌中无法打出。
/// </summary>
public sealed class CardOwnerDeadUnplayablePatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_card_owner_dead_unplayable";
    public static string Description => "Prevent playing cards owned by a dead investigator";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(
            typeof(CardModel),
            nameof(CardModel.CanPlay),
            [typeof(UnplayableReason).MakeByRefType(), typeof(AbstractModel).MakeByRefType()])
    ];

    public static void Postfix(CardModel __instance, ref UnplayableReason reason, ref bool __result)
    {
        if (!CardOwnerService.IsOwnerDeadInCombat(__instance))
            return;

        reason |= UnplayableReason.BlockedByCardLogic;
        __result = false;
    }
}
