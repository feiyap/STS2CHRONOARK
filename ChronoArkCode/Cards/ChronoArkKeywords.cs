using STS2RitsuLib.Content;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Keywords;

namespace ChronoArk.Cards;

/// <summary>
/// 注册本 Mod 自定义卡牌关键词：
/// - <c>ignore_taunt</c>（无视嘲讽）：像「保留。」一样注入卡面描述顶部，并附带悬停说明；
/// - <c>heal</c>（治疗）：如同原版「格挡」，不额外插入顶部词条行，悬停卡牌时展示说明。
/// </summary>
[RegisterOwnedCardKeyword(
    "ignore_taunt",
    CardDescriptionPlacement = ModKeywordCardDescriptionPlacement.BeforeCardDescription,
    IncludeInCardHoverTip = true)]
[RegisterOwnedCardKeyword(
    "heal",
    CardDescriptionPlacement = ModKeywordCardDescriptionPlacement.None,
    IncludeInCardHoverTip = true)]
public sealed class ChronoArkKeywordRegistrations
{
    public static readonly string IgnoreTauntId =
        ModContentRegistry.GetQualifiedKeywordId(Entry.ModId, "ignore_taunt");

    public static readonly string HealId =
        ModContentRegistry.GetQualifiedKeywordId(Entry.ModId, "heal");
}
