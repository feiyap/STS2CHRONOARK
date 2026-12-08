using ChronoArk.Assets;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Keywords;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Cards;

/// <summary>
/// 预留「无视嘲讽」接口：实现该接口（或覆写 <see cref="ChronoArkCardBase.IgnoresTaunt" />）的攻击牌可绕过敌方「嘲讽」限制。
/// </summary>
public interface IIgnoreTauntCard
{
    bool IgnoresTaunt { get; }
}

/// <summary>
/// 标记仅能以存活友方调查员 Pet 为目标的指向性技能牌（如基础治疗、基础格挡）。
/// </summary>
public interface IInvestigatorTargetCard;

/// <summary>
/// 超时空方舟卡牌公共基类：支持静态/动态卡牌持有者归属、存档持久化与无视嘲讽预留。
/// </summary>
public abstract class ChronoArkCardBase(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true)
    : ModCardTemplate(baseCost, type, rarity, target, showInCardLibrary), IIgnoreTauntCard
{
    /// <summary>
    /// 所属调查员 ID（为 null 表示露西通用牌；非 null 时仅当该调查员已入队才进入局内奖励/商店池）。
    /// </summary>
    public virtual string? OwnerInvestigatorId => null;

    /// <summary>
    /// 解锁卡池所需满足的调查员 ID（任一入队即解锁，主要用于「观测」「天体队列」等持有者为露西但绑定特定调查员解锁的牌）。
    /// </summary>
    public virtual string[]? RequiredAnyInvestigatorIds => null;

    /// <summary>
    /// 该牌自带的先天「星辉」层数（位于抽牌堆/弃牌堆时额外计入的有效耗能，抽入手牌后不影响实际打出费用）。
    /// </summary>
    public virtual int InnateStarlightBonus => 0;

    /// <summary>
    /// 动态绑定的卡牌持有者 ID（供「基础打击 / 基础治疗 / 基础格挡」等按调查员入队发放的卡牌持久化归属）。
    /// 空字符串表示沿用 <see cref="OwnerInvestigatorId" />（若仍为空则归属露西）。
    /// </summary>
    [SavedProperty]
    public string BoundInvestigatorId { get; set; } = string.Empty;

    /// <summary>
    /// 解析后的最终持有调查员 ID；返回 null 表示持有者为露西。
    /// </summary>
    public string? EffectiveOwnerInvestigatorId => CardOwnerService.GetOwnerInvestigatorId(this);

    /// <summary>
    /// 是否无视敌方「嘲讽」被动的目标限制。
    /// </summary>
    public virtual bool IgnoresTaunt => false;

    /// <summary>
    /// 是否带有「治疗」关键词（默认对所有声明了 <see cref="HealVar" /> 的卡牌自动附加）。
    /// </summary>
    protected virtual bool HasHealKeyword => CanonicalVars.OfType<HealVar>().Any();

    public override IEnumerable<CardKeyword> CanonicalKeywords
    {
        get
        {
            if (IgnoresTaunt && ModKeywordRegistry.TryGetCardKeyword(ChronoArkKeywordRegistrations.IgnoreTauntId, out var ignoreTauntKw))
                yield return ignoreTauntKw;

            if (HasHealKeyword && ModKeywordRegistry.TryGetCardKeyword(ChronoArkKeywordRegistrations.HealId, out var healKw))
                yield return healKw;
        }
    }

    /// <summary>
    /// 获取本卡牌有效持有者（对应调查员 Pet，露西牌则为露西本体）当前的「敏捷」层数，用于治疗量加成。
    /// </summary>
    public int GetCardDexterityBonus()
    {
        if (IsCanonical || Owner == null)
            return 0;

        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        return caster?.GetPowerAmount<DexterityPower>() ?? 0;
    }

    /// <summary>
    /// 计算叠加卡牌持有者「敏捷」加成后的实际治疗量（下限为 0）。
    /// </summary>
    public int GetEffectiveHealAmount(decimal baseAmount) =>
        Math.Max(0, (int)baseAmount + GetCardDexterityBonus());

    public override CardAssetProfile AssetProfile => ChronoArkAssetHelper.Card(GetType().Name, Type);
}
