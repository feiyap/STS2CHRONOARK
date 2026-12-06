using ChronoArk.Assets;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 日炎（海拉核心敌方减益，默认上限 2 层，「太阳耀斑」在场时上限 3 层，每回合结束衰减 1 层）：
/// - 每当任意友方单位获得增益时，受到 4 × 层数 点无视格挡伤害（每回合每名敌人至多触发 2 次）。
/// - 若获得的增益为「月光帷幕」，则造成双倍（8 × 层数 点）伤害且不受普通触发上限限制。
/// </summary>
[RegisterPower]
public sealed class SolarFlamePower : ModPowerTemplate
{
    private static bool _isTriggering;
    private int _normalTriggersThisTurn;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArkAssetHelper.Power(nameof(SolarFlamePower), "poison");

    public static int GetMaxStacks(ICombatState? combatState)
    {
        if (combatState == null)
            return 2;

        var hasSolarFlare = combatState.Creatures
            .Any(c => c.IsAlive && c.Side == CombatSide.Player && c.HasPower<SolarFlarePower>());
        return hasSolarFlare ? 3 : 2;
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        // 1. 维护日炎最大叠加上限（默认 2 层，太阳耀斑升至 3 层）。
        if (power == this)
        {
            var cap = GetMaxStacks(Owner.CombatState);
            if (Amount > cap)
            {
                await PowerCmd.ModifyAmount(choiceContext, this, cap - Amount, Owner, null, silent: true);
            }
            return;
        }

        // 2. 监听友方获得增益 -> 触发日炎真伤。
        if (_isTriggering || amount <= 0m || Amount <= 0 || Owner.IsDead)
            return;

        if (power.Type != PowerType.Buff || power.Owner.Side != CombatSide.Player)
            return;

        var isLunarCurtain = power is LunarCurtainPower;
        if (!isLunarCurtain && _normalTriggersThisTurn >= 2)
            return;

        if (!isLunarCurtain)
        {
            _normalTriggersThisTurn++;
        }

        var dmg = isLunarCurtain ? Amount * 8 : Amount * 4;
        await TriggerDamageInternalAsync(choiceContext, dmg);
    }

    /// <summary>供「红焰」主动立即引爆 1 次日炎伤害。</summary>
    public async Task TriggerImmediateBurstAsync(PlayerChoiceContext choiceContext)
    {
        if (Amount <= 0 || Owner.IsDead)
            return;

        await TriggerDamageInternalAsync(choiceContext, Amount * 4);
    }

    private async Task TriggerDamageInternalAsync(PlayerChoiceContext choiceContext, int damage)
    {
        if (damage <= 0 || Owner.IsDead)
            return;

        _isTriggering = true;
        try
        {
            Flash();
            await CreatureCmd.Damage(
                choiceContext,
                Owner,
                damage,
                ValueProp.Unblockable | ValueProp.Unpowered,
                null,
                null);
        }
        finally
        {
            _isTriggering = false;
        }
    }

    public override Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            _normalTriggersThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy && Amount > 0 && !Owner.IsDead)
        {
            await PowerCmd.Decrement(this);
        }
    }
}

/// <summary>
/// 月光帷幕（赛琳娜核心友方增益，默认持续 2 回合，挂载时立即给予 4 点格挡）：
/// - 每当任意敌人获得减益时，持有者获得 4 点格挡（每回合至多触发 2 次）。
/// - 若敌人获得的减益为「日炎」，改为获得 6 点格挡，并获得下次受击攻击伤害 -35% 的「月幕庇护」。
/// - 解除或到期时，若友方持有「月海」，恢复持有者等量生命值。
/// </summary>
[RegisterPower]
public sealed class LunarCurtainPower : ModPowerTemplate
{
    private static bool _isTriggering;
    private int _normalTriggersThisTurn;
    private bool _hasSolarAttackReduction;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArkAssetHelper.Power(nameof(LunarCurtainPower), "blur");

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (!Owner.IsDead)
        {
            await CreatureCmd.GainBlock(Owner, 4m, ValueProp.Unpowered, null, fast: true);
        }
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (_isTriggering || amount <= 0m || Amount <= 0 || Owner.IsDead)
            return;

        if (power == this)
            return;

        if (power.Type != PowerType.Debuff || power.Owner.Side != CombatSide.Enemy)
            return;

        var isSolarFlame = power is SolarFlamePower;
        if (!isSolarFlame && _normalTriggersThisTurn >= 2)
            return;

        if (!isSolarFlame)
        {
            _normalTriggersThisTurn++;
        }

        _isTriggering = true;
        try
        {
            Flash();
            var block = isSolarFlame ? 6m : 4m;
            if (isSolarFlame)
            {
                _hasSolarAttackReduction = true;
            }

            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null, fast: true);
        }
        finally
        {
            _isTriggering = false;
        }
    }

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (target == Owner && _hasSolarAttackReduction && props.IsPoweredAttack())
            return 0.65m;

        return 1m;
    }

    public override Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target == Owner && _hasSolarAttackReduction && props.IsPoweredAttack())
        {
            _hasSolarAttackReduction = false;
        }

        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            _normalTriggersThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy && Amount > 0 && !Owner.IsDead)
        {
            await PowerCmd.Decrement(this);
        }
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        var combatState = oldOwner.CombatState;
        if (combatState == null || oldOwner.IsDead)
            return;

        var player = oldOwner.Player ?? oldOwner.PetOwner;
        if (player == null)
            return;

        var lunarSeaAmount = combatState.Creatures
            .Where(c => c.IsAlive && c.Side == CombatSide.Player)
            .Select(c => c.GetPowerAmount<LunarSeaPower>())
            .Sum();

        if (lunarSeaAmount <= 0)
            return;

        await ChronoArkPartyService.HealInvestigatorTargetAsync(
            new ThrowingPlayerChoiceContext(),
            player,
            oldOwner,
            lunarSeaAmount);
    }
}

/// <summary>
/// 太阳耀斑（海拉稀有能力）：本场战斗中，敌人「日炎」的最大叠加上限提升至 3 层。
/// </summary>
[RegisterPower]
public sealed class SolarFlarePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => ChronoArkAssetHelper.Power(nameof(SolarFlarePower), "strength");
}

/// <summary>
/// 月海（赛琳娜稀有能力）：每当任意友方的「月光帷幕」被解除或到期时，回复目标等量体力值。
/// </summary>
[RegisterPower]
public sealed class LunarSeaPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArkAssetHelper.Power(nameof(LunarSeaPower), "regeneration");
}
