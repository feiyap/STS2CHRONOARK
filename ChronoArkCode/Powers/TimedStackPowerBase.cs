using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Combat.Ui.ExtraCornerAmountLabels;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 《超时空方舟》限时能力公共基类（层数 + 持续回合双角标机制）：
/// - 右下角（原版计数器）：当前层数（无层数概念的能力通过 <see cref="GetMaxStacks" /> 返回 1，默认固定显示 1）；
/// - 右上角（RitsuLib 额外角标）：剩余持续回合数（淡金色数字，并同步至 <c>{Turns}</c> 动态变量）；
/// - 首次施加与再次叠加时均刷新持续时间为 <see cref="DefaultDurationTurns" />；
/// - 回合结束时持续时间减 1，归零后自动移除整个效果。
/// </summary>
public abstract class TimedStackPowerBase : ModPowerTemplate,
    IPowerExtraIconAmountLabelsProvider,
    IPowerExtraIconAmountLabelsChangeSource
{
    protected const string TurnsKey = "Turns";
    private static readonly Color DurationBadgeColor = new(1.0f, 0.88f, 0.45f);

    private int _remainingTurns;

    protected TimedStackPowerBase()
    {
        _remainingTurns = DefaultDurationTurns;
    }

    public event Action? PowerExtraIconAmountLabelsInvalidated;

    /// <summary>默认持续回合数（首次施加及再次叠加时刷新至此值）。</summary>
    protected abstract int DefaultDurationTurns { get; }

    /// <summary>最大叠加上限；返回 null 表示无上限，返回 1 表示无层数概念固定为 1 层。</summary>
    protected virtual int? GetMaxStacks() => null;

    /// <summary>是否在敌方回合结束时倒计时（true：敌方回合结束；false：持有者己方回合结束）。</summary>
    protected virtual bool TickAtEnemyTurnEnd => false;

    protected int RemainingTurns => _remainingTurns;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(TurnsKey, DefaultDurationTurns)
    ];

    public IReadOnlyList<ExtraIconAmountLabelSlot> GetPowerExtraIconAmountLabelSlots() =>
        _remainingTurns > 0
            ? [ExtraIconAmountLabelSlot.At(ExtraIconAmountLabelCorner.TopRight, _remainingTurns.ToString(), DurationBadgeColor)]
            : [];

    protected void SetRemainingTurns(int turns)
    {
        var clamped = Math.Max(0, turns);
        _remainingTurns = clamped;
        if (IsMutable && DynamicVars.ContainsKey(TurnsKey))
        {
            DynamicVars[TurnsKey].BaseValue = clamped;
        }

        PowerExtraIconAmountLabelsInvalidated?.Invoke();
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        SetRemainingTurns(DefaultDurationTurns);
        return Task.CompletedTask;
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (power != this)
            return;

        if (amount > 0m)
        {
            SetRemainingTurns(DefaultDurationTurns);
        }

        var cap = GetMaxStacks();
        if (cap.HasValue && Amount > cap.Value)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, cap.Value - Amount, Owner, null, silent: true);
        }
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        var shouldTick = TickAtEnemyTurnEnd
            ? side == CombatSide.Enemy
            : side == Owner.Side;

        if (!shouldTick || Amount <= 0 || Owner.IsDead)
            return;

        var nextTurns = _remainingTurns - 1;
        if (nextTurns <= 0)
        {
            SetRemainingTurns(0);
            await PowerCmd.Remove(this);
        }
        else
        {
            SetRemainingTurns(nextTurns);
        }
    }
}
