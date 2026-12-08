using ChronoArk.Investigators;
using ChronoArk.Monsters.Investigators;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 敌方攻击重定向至调查员补丁：
/// 取代原版 Wuppy 风格的 <c>ModifyPreBlockDamageTarget</c>（原版该钩子会在格挡计算前直接调用 <c>LoseHpInternal</c> 扣血，
/// 既跳过目标格挡，也跳过目标上的减伤能力与濒死拦截）。
/// 在 <see cref="CreatureCmd.Damage" /> 入口将敌方指向露西本体的攻击目标按嘲讽权重替换为存活调查员 Pet，
/// 使调查员自身的格挡、能力修正（如「月光帷幕」35% 减伤、易伤等）及濒死/共享生命机制完整生效。
/// </summary>
public sealed class InvestigatorDamageRedirectPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_investigator_damage_redirect";
    public static string Description => "Redirect enemy attacks targeting Lucy to an alive investigator Pet before block and damage calculation";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(
            typeof(CreatureCmd),
            nameof(CreatureCmd.Damage),
            [
                typeof(PlayerChoiceContext),
                typeof(IEnumerable<DamageTargetData>),
                typeof(decimal),
                typeof(ValueProp),
                typeof(Creature),
                typeof(CardModel),
                typeof(CardPlay),
                typeof(ModifyDamageHookType)
            ])
    ];

    public static void Prefix(
        ref IEnumerable<DamageTargetData>? targetData,
        decimal amount,
        Creature? dealer)
    {
        if (targetData == null || amount <= 0m || dealer == null)
            return;

        var list = targetData as IList<DamageTargetData> ?? targetData.ToList();
        List<DamageTargetData>? updated = null;

        for (var i = 0; i < list.Count; i++)
        {
            var item = list[i];
            var original = item.target;
            if (original == null || !original.IsPlayer || original.IsDead || original.Player is not { } player)
                continue;

            if (dealer.Side == original.Side)
                continue;

            var necklace = ChronoArkPartyService.GetNecklace(player);
            if (necklace == null)
                continue;

            var chosenPet = ChronoArkPartyService.PickAlivePetByTauntWeight(player, player.RunState.Rng.CombatTargets);
            if (chosenPet == null)
                continue;

            ChronoArkPartyService.RecordEnemyAttackTarget(dealer, chosenPet);
            necklace.Flash();

            updated ??= new List<DamageTargetData>(list);
            updated[i] = item with { target = chosenPet };
        }

        if (updated != null)
        {
            targetData = updated;
        }
        else if (targetData is not ICollection<DamageTargetData>)
        {
            // 避免方法体再次枚举延迟迭代器。
            targetData = list;
        }
    }
}

/// <summary>
/// 调查员独立格挡结算补丁：
/// 原版 <see cref="CreatureCmd" /> 的 <c>GetDamageResults</c> 会将所有 Pet 的格挡归属强制映射为 <c>target.PetOwner.Creature</c>（奥斯提共用主人格挡），
/// 导致调查员 Pet 自身叠加的格挡在受击时被完全忽略。
/// 本补丁仅在受击目标为 <see cref="InvestigatorPetMonsterBase" /> 时接管 <c>GetDamageResults</c>，
/// 使用调查员 Pet 自身的 <see cref="Creature.Block" /> 结算格挡吸收、破盾与完全格挡判定。
/// </summary>
public sealed class InvestigatorPetOwnBlockPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_investigator_pet_own_block";
    public static string Description => "Resolve Block against the investigator Pet itself instead of PetOwner.Creature";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(
            typeof(CreatureCmd),
            "GetDamageResults",
            [
                typeof(IRunState),
                typeof(ICombatState),
                typeof(Creature),
                typeof(decimal),
                typeof(ValueProp),
                typeof(Creature),
                typeof(CardModel),
                typeof(CardPlay)
            ])
    ];

    public static bool Prefix(
        IRunState runState,
        ICombatState? combatState,
        Creature target,
        decimal damage,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay,
        ref DamageResults __result)
    {
        if (target?.Monster is not InvestigatorPetMonsterBase)
            return true;

        var beforeOstyModifiers = new List<AbstractModel>();
        var beforeWuppyModifiers = new List<AbstractModel>();
        var afterOstyModifiers = new List<AbstractModel>();
        var afterOstyModifiers2 = new List<AbstractModel>();
        DamageResult? preBlockRedirect = null;
        DamageResult? unblockedRedirect = null;

        var preBlockTarget = Hook.ModifyPreBlockDamageTarget(combatState, target, damage, props, dealer);
        var remaining = damage;
        IEnumerable<AbstractModel> modifiers;
        if (preBlockTarget != null)
        {
            var preBlockAmount = Hook.ModifyHpLost(
                runState,
                combatState,
                target,
                remaining,
                props,
                dealer,
                cardSource,
                HpLossHookPhase.BeforeWuppy,
                out modifiers);
            beforeWuppyModifiers.AddRange(modifiers);
            var preLoss = preBlockTarget.LoseHpInternal(preBlockAmount, dryRun: true);
            preBlockRedirect = new DamageResult(preBlockTarget, props)
            {
                UnblockedDamage = preLoss.hpLost,
                WasTargetKilled = preLoss.killed,
                OverkillDamage = preLoss.overkillAmount,
                IntendedHpLoss = (int)remaining,
                OriginalTarget = target
            };
            remaining = preLoss.overkillAmount;
        }

        // 优先消耗调查员 Pet 自身格挡，而非 PetOwner.Creature（露西本体）的格挡。
        var blockedDamage = target.DamageBlockInternal(remaining, props, dryRun: true);
        remaining = Math.Max(remaining - blockedDamage, 0m);

        var hpLossAmount = Hook.ModifyHpLost(
            runState,
            combatState,
            target,
            remaining,
            props,
            dealer,
            cardSource,
            HpLossHookPhase.BeforeOsty,
            out modifiers);
        beforeOstyModifiers.AddRange(modifiers);

        var unblockedTarget = Hook.ModifyUnblockedDamageTarget(combatState, target, hpLossAmount, props, dealer);
        hpLossAmount = Hook.ModifyHpLost(
            runState,
            combatState,
            unblockedTarget,
            hpLossAmount,
            props,
            dealer,
            cardSource,
            HpLossHookPhase.AfterOsty,
            out modifiers);
        afterOstyModifiers.AddRange(modifiers);

        var primaryLoss = unblockedTarget.LoseHpInternal(hpLossAmount, dryRun: true);
        var primaryResult = new DamageResult(unblockedTarget, props)
        {
            UnblockedDamage = primaryLoss.hpLost,
            WasTargetKilled = primaryLoss.killed,
            OverkillDamage = primaryLoss.overkillAmount,
            IntendedHpLoss = (int)remaining,
            OriginalTarget = target
        };
        remaining = primaryLoss.overkillAmount;

        var wasBlockBroken = target.Block <= blockedDamage && blockedDamage > 0m;
        // 仅当伤害未穿透格挡（primaryResult.IntendedHpLoss <= 0）且最终未掉血时才视为完全格挡，
        // 避免 1 HP 触发濒死保底将 hpLossAmount 截断为 0 时被误判为完全格挡。
        var wasFullyBlocked = !props.HasFlag(ValueProp.Unblockable)
                              && (blockedDamage > 0m || target.Block > 0)
                              && primaryResult.IntendedHpLoss <= 0
                              && (int)hpLossAmount == 0;

        DamageResult originalResult;
        if (target == unblockedTarget)
        {
            primaryResult.BlockedDamage = (int)blockedDamage;
            primaryResult.WasBlockBroken = wasBlockBroken;
            primaryResult.WasFullyBlocked = wasFullyBlocked;
            originalResult = primaryResult;
        }
        else
        {
            unblockedRedirect = primaryResult;
            var spilloverAmount = Hook.ModifyHpLost(
                runState,
                combatState,
                target,
                remaining,
                props,
                dealer,
                cardSource,
                HpLossHookPhase.AfterOsty,
                out modifiers);
            afterOstyModifiers2.AddRange(modifiers);
            if (spilloverAmount > 0m)
            {
                var spilloverLoss = target.LoseHpInternal(spilloverAmount, dryRun: true);
                originalResult = new DamageResult(target, props)
                {
                    UnblockedDamage = spilloverLoss.hpLost,
                    WasTargetKilled = spilloverLoss.killed,
                    OverkillDamage = spilloverLoss.overkillAmount
                };
            }
            else
            {
                originalResult = new DamageResult(target, props);
            }

            originalResult.IntendedHpLoss = (int)remaining;
            originalResult.BlockedDamage = (int)blockedDamage;
            originalResult.WasBlockBroken = wasBlockBroken;
            originalResult.WasFullyBlocked = wasFullyBlocked;
        }

        __result = new DamageResults
        {
            original = originalResult,
            preBlockRedirect = preBlockRedirect,
            unblockedRedirect = unblockedRedirect,
            blockRedirect = null,
            beforeWuppyHpLossModifiers = beforeWuppyModifiers,
            beforeOstyHpLossModifiers = beforeOstyModifiers,
            afterOstyHpLossModifiers = afterOstyModifiers,
            afterOstyHpLossModifiers2 = afterOstyModifiers2
        };

        return false;
    }
}
