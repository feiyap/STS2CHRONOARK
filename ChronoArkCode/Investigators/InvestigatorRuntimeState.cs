using System.Text.Json;

namespace ChronoArk.Investigators;

/// <summary>
/// 单名调查员在当前对局中的持久化状态（血量、体力极限、濒死、阵亡、嘲讽值）。
/// </summary>
public sealed class InvestigatorRuntimeState
{
    public string Id { get; set; } = string.Empty;
    public int CurrentHp { get; set; }
    public int MaxHp { get; set; }
    public int PainGaugeHp { get; set; }
    public bool IsDeathsDoor { get; set; }
    public bool IsDead { get; set; }
    public int TauntWeight { get; set; } = 100;

    public static InvestigatorRuntimeState CreateFrom(InvestigatorDefinition def) => new()
    {
        Id = def.Id,
        CurrentHp = def.BaseMaxHp,
        MaxHp = def.BaseMaxHp,
        PainGaugeHp = def.BaseMaxHp,
        IsDeathsDoor = false,
        IsDead = false,
        TauntWeight = def.DefaultTauntWeight
    };

    /// <summary>
    /// 调查员受到伤害：
    /// 1. 濒死状态下再次受伤 -> 直接阵亡；
    /// 2. 非濒死状态：仅在受到攻击伤害（<paramref name="reducesPainGauge" /> == true）时才会更新/降低体力极限，
    ///    中毒、出血、灼烧、荆棘反伤等非攻击效果伤害仅扣减当前体力、不会降低体力极限；
    /// 3. 生命值低于 1 时锁 0 血并进入濒死状态。
    /// </summary>
    public int ApplyDamage(int amount, bool reducesPainGauge = true)
    {
        if (IsDead || amount <= 0)
            return 0;

        if (IsDeathsDoor)
        {
            IsDead = true;
            IsDeathsDoor = false;
            CurrentHp = 0;
            PainGaugeHp = 0;
            return amount;
        }

        // 仅受到攻击伤害时才更新体力极限（将受击前血量记为新的体力极限）；非攻击效果伤害保留原有体力极限。
        if (reducesPainGauge)
        {
            PainGaugeHp = Math.Clamp(CurrentHp, 0, MaxHp);
        }

        var actualLoss = Math.Min(CurrentHp, amount);
        CurrentHp = Math.Max(0, CurrentHp - amount);

        if (CurrentHp < 1)
        {
            CurrentHp = 0;
            IsDeathsDoor = true;
        }

        return Math.Max(actualLoss, amount > 0 ? 1 : 0);
    }

    /// <summary>
    /// 战斗结束后：存活调查员将剩余体力极限恢复为当前血量，返回实际回复的生命值。
    /// </summary>
    public int RestoreToPainGauge()
    {
        if (IsDead)
            return 0;

        var prevHp = IsDeathsDoor ? 0 : Math.Clamp(CurrentHp, 0, MaxHp);
        var targetHp = Math.Clamp(Math.Max(prevHp, PainGaugeHp), 0, MaxHp);
        var healed = Math.Max(0, targetHp - prevHp);

        if (targetHp > CurrentHp || (IsDeathsDoor && targetHp >= 1))
        {
            CurrentHp = targetHp;
        }

        if (CurrentHp >= 1)
        {
            IsDeathsDoor = false;
        }

        return healed;
    }

    /// <summary>
    /// 预览调查员受到治疗后的结算数值（只读，不修改状态）：
    /// 体力极限内的缺失部分按 100% 恢复，超出体力极限的部分按 33%（四舍五入）恢复。
    /// 不按 MaxHp - CurrentHp 截断，以便满血或无体力极限时仍能直观显示理论结算治疗量（如 5 → 2）。
    /// </summary>
    public int PreviewHeal(int amount)
    {
        if (IsDead || amount <= 0)
            return 0;

        var missingToPain = Math.Max(0, PainGaugeHp - CurrentHp);
        var fullHealPart = Math.Min(amount, missingToPain);
        var overflow = amount - fullHealPart;
        var reducedOverflow = overflow > 0
            ? (int)Math.Round(overflow * 0.33m, MidpointRounding.AwayFromZero)
            : 0;

        return Math.Max(0, fullHealPart + reducedOverflow);
    }

    /// <summary>
    /// 调查员受到治疗：体力极限内的部分全额恢复，超出体力极限的部分仅恢复 33%。
    /// </summary>
    public int ApplyHeal(int amount)
    {
        if (IsDead || amount <= 0)
            return 0;

        var totalHeal = PreviewHeal(amount);
        var clampedHeal = Math.Min(MaxHp - CurrentHp, Math.Max(0, totalHeal));
        CurrentHp += clampedHeal;

        if (CurrentHp > PainGaugeHp)
            PainGaugeHp = CurrentHp;

        if (CurrentHp >= 1)
            IsDeathsDoor = false;

        return clampedHeal;
    }

    /// <summary>
    /// 直接恢复指定数值生命（不受战斗内体力极限 33% 衰减限制，供篝火休息等战外营地恢复使用）。
    /// </summary>
    public int ApplyDirectHeal(int amount)
    {
        if (IsDead || amount <= 0)
            return 0;

        var clampedHeal = Math.Min(MaxHp - CurrentHp, amount);
        if (clampedHeal > 0)
        {
            CurrentHp += clampedHeal;
        }

        if (CurrentHp > PainGaugeHp)
            PainGaugeHp = CurrentHp;

        if (CurrentHp >= 1)
            IsDeathsDoor = false;

        return clampedHeal;
    }

    /// <summary>
    /// 复活阵亡调查员并按最大生命值比例恢复生命。
    /// </summary>
    public void ReviveWithPercent(decimal hpPercent)
    {
        IsDead = false;
        IsDeathsDoor = false;
        CurrentHp = Math.Clamp((int)Math.Ceiling(MaxHp * hpPercent), 1, MaxHp);
        PainGaugeHp = CurrentHp;
    }

    /// <summary>
    /// 先古之民场景：存活队员也同步按比例补齐缺失生命（与原版 100%/80% 规则一致）。
    /// </summary>
    public void HealMissingPercent(decimal missingPercent)
    {
        if (IsDead)
            return;

        var missing = Math.Max(0, MaxHp - CurrentHp);
        var heal = (int)Math.Ceiling(missing * missingPercent);
        CurrentHp = Math.Clamp(CurrentHp + heal, 1, MaxHp);
        PainGaugeHp = Math.Max(PainGaugeHp, CurrentHp);
        if (CurrentHp >= 1)
            IsDeathsDoor = false;
    }
}

/// <summary>
/// 整支调查团的可序列化数据容器，存储在「露西的项链」的 [SavedProperty] 字段中。
/// </summary>
public sealed class ChronoArkPartySaveData
{
    public List<InvestigatorRuntimeState> Members { get; set; } = [];
    public List<string> RecruitedAtFloors { get; set; } = [];

    public string Serialize() => JsonSerializer.Serialize(this);

    public static ChronoArkPartySaveData Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new ChronoArkPartySaveData();

        try
        {
            return JsonSerializer.Deserialize<ChronoArkPartySaveData>(json) ?? new ChronoArkPartySaveData();
        }
        catch
        {
            return new ChronoArkPartySaveData();
        }
    }
}
