using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 敌方减益效果转移至调查员补丁：
/// 当敌人（如女仆人偶附加「出血」）或状态/诅咒牌向露西本体施加减益（<see cref="PowerType.Debuff" />）时，
/// 优先转移至本次刚刚承受该敌人攻击的调查员 Pet；若无近期受击记录则按嘲讽权重随机分摊至一名存活调查员。
/// 露西本体在战斗中不承担敌方攻击伤害与附带减益（主血条仅服务于尖塔原版扣血事件等局外交互）。
/// </summary>
public sealed class EnemyDebuffRedirectPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_enemy_debuff_redirect";
    public static string Description => "Redirect enemy-applied debuffs from Lucy to the targeted/taunting investigator Pet";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(
            typeof(PowerCmd),
            nameof(PowerCmd.Apply),
            [
                typeof(PlayerChoiceContext),
                typeof(PowerModel),
                typeof(Creature),
                typeof(decimal),
                typeof(Creature),
                typeof(CardModel),
                typeof(bool)
            ])
    ];

    public static void Prefix(
        PowerModel power,
        ref Creature target,
        Creature? applier,
        CardModel? cardSource)
    {
        if (target == null || !target.IsPlayer || target.Player is not { } player)
            return;

        if (ChronoArkPartyService.GetNecklace(player) == null)
            return;

        // 仅转移减益效果（敌方施加，或状态/诅咒牌触发的减益）。
        if (power.Type != PowerType.Debuff)
            return;

        var isFromEnemy = applier != null && applier.Side == CombatSide.Enemy;
        var isFromHostileCard = cardSource?.Type is CardType.Status or CardType.Curse;
        if (!isFromEnemy && !isFromHostileCard)
            return;

        var redirected = ChronoArkPartyService.ResolveEnemyDebuffTarget(player, applier);
        if (redirected != null && redirected.IsAlive)
        {
            target = redirected;
        }
    }
}
