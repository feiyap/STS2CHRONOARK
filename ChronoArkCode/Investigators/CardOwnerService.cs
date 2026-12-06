using ChronoArk.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace ChronoArk.Investigators;

/// <summary>
/// 卡牌持有者（Card Owner）核心解析服务：
/// - 每张牌归属于某名调查员或露西本人（优先级：显式绑定 <c>BoundInvestigatorId</c> > 卡牌静态 <c>OwnerInvestigatorId</c> > 默认露西）。
/// - 战斗中打出及数值预览时，攻击/格挡等属性仅计算该持有者对应的活跃实体（调查员 Pet 或露西本体）。
/// - 调查员彻底阵亡期间，其持有的卡牌不可打出。
/// </summary>
public static class CardOwnerService
{
    /// <summary>
    /// 获取卡牌所属调查员 ID；返回 null 表示该牌归属于露西本人。
    /// </summary>
    public static string? GetOwnerInvestigatorId(CardModel? card)
    {
        if (card is ChronoArkCardBase chronoCard)
        {
            if (!string.IsNullOrWhiteSpace(chronoCard.BoundInvestigatorId))
                return chronoCard.BoundInvestigatorId;

            if (!string.IsNullOrWhiteSpace(chronoCard.OwnerInvestigatorId))
                return chronoCard.OwnerInvestigatorId;
        }

        return null;
    }

    /// <summary>
    /// 为基础牌等无固定归属的卡牌显式绑定持有调查员 ID（写入 [SavedProperty]，读档与克隆自动保留）。
    /// </summary>
    public static void BindOwner(CardModel? card, string? investigatorId)
    {
        if (card is ChronoArkCardBase chronoCard)
        {
            chronoCard.BoundInvestigatorId = investigatorId ?? string.Empty;
        }
    }

    /// <summary>
    /// 获取该卡牌在战斗中的实际施放者实体：
    /// - 归属露西：返回露西本体 <see cref="Creature" />。
    /// - 归属调查员：返回该调查员在战场上的原生 Pet <see cref="Creature" />（若玩家未携带露西项链则回退玩家本体）。
    /// </summary>
    public static Creature? GetEffectiveCasterCreature(CardModel? card)
    {
        if (card == null || card.IsCanonical)
            return null;

        var owner = card.Owner;
        if (owner == null)
            return null;

        var invId = GetOwnerInvestigatorId(card);
        if (string.IsNullOrWhiteSpace(invId))
            return owner.Creature;

        // 兼容非露西角色通过跨职业机制拿到方舟牌的场景：无露西项链时直接回退玩家本体。
        if (ChronoArkPartyService.GetNecklace(owner) == null)
            return owner.Creature;

        var pet = ChronoArkPartyService.GetPetCreature(owner, invId);
        if (pet != null)
            return pet;

        // 若该调查员已在队伍中且已阵亡，返回 null（绝不误用露西属性）。
        var state = ChronoArkPartyService.GetMember(owner, invId);
        if (state != null && state.IsDead)
            return null;

        // 战斗尚未完成 Pet 召唤或特殊场景下的安全兜底。
        return owner.Creature;
    }

    /// <summary>
    /// 判断卡牌所属的调查员是否已在局内/战场上彻底阵亡（濒死态仍视为存活、可正常打出）。
    /// </summary>
    public static bool IsOwnerDeadInCombat(CardModel? card)
    {
        // 图鉴 / 百科全书等场景中展示的是 Canonical 规范单例，绝不可访问 card.Owner（会抛 CanonicalModelException）。
        if (card == null || card.IsCanonical)
            return false;

        var owner = card.Owner;
        if (owner == null)
            return false;

        var invId = GetOwnerInvestigatorId(card);
        if (string.IsNullOrWhiteSpace(invId))
            return false;

        if (ChronoArkPartyService.GetNecklace(owner) == null)
            return false;

        var member = ChronoArkPartyService.GetMember(owner, invId);
        if (member != null && member.IsDead)
            return true;

        var pet = ChronoArkPartyService.GetPetCreature(owner, invId);
        return pet != null && !pet.IsAlive;
    }

    /// <summary>
    /// 判断该卡牌在卡面 UI 上是否应当显示「持有者头像徽章」。
    /// 露西局内所有牌（含通用牌/状态牌）以及图鉴中的方舟模组牌均显示对应持有者头像。
    /// </summary>
    public static bool ShouldShowOwnerBadge(CardModel? card)
    {
        if (card == null)
            return false;

        if (card is ChronoArkCardBase)
        {
            // 百科全书中的怪物衍生状态/诅咒/无色 Token 不显示露西头像，局内牌仍正常显示。
            if (card.IsCanonical && card.Type is MegaCrit.Sts2.Core.Entities.Cards.CardType.Status or MegaCrit.Sts2.Core.Entities.Cards.CardType.Curse)
                return false;

            return true;
        }

        if (card.IsCanonical)
            return false;

        return card.Owner != null && ChronoArkPartyService.GetNecklace(card.Owner) != null;
    }

    /// <summary>
    /// 获取卡牌持有者的小头像资源路径（海因 / 约翰 / 露西）。
    /// </summary>
    public static string GetOwnerBadgePath(CardModel? card)
    {
        var invId = GetOwnerInvestigatorId(card);
        if (!string.IsNullOrWhiteSpace(invId))
        {
            var def = InvestigatorRegistry.GetById(invId);
            if (!string.IsNullOrWhiteSpace(def?.CardOwnerBadgePath))
                return def.CardOwnerBadgePath;
        }

        return InvestigatorRegistry.LucyCardOwnerBadgePath;
    }

    /// <summary>
    /// 获取卡牌持有者中文名（用于提示或调试）。
    /// </summary>
    public static string GetOwnerDisplayName(CardModel? card)
    {
        var invId = GetOwnerInvestigatorId(card);
        if (!string.IsNullOrWhiteSpace(invId))
        {
            var def = InvestigatorRegistry.GetById(invId);
            if (def != null)
                return def.DisplayName;
        }

        return "露西";
    }
}
