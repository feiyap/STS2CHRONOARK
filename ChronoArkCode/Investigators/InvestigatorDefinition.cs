using ChronoArk.Cards.Basic;
using ChronoArk.Monsters.Investigators;
using ChronoArk.Relics.Hein;
using ChronoArk.Relics.Johan;
using ChronoArk.Relics.Twins;

namespace ChronoArk.Investigators;

/// <summary>调查员职业（决定入队时自动带入牌组的 4 张基础牌与选人界面职业分类）。</summary>
public enum InvestigatorRole
{
    /// <summary>输出：基础打击 ×3 + 基础治疗 ×1。</summary>
    Attacker,
    /// <summary>治疗：基础打击 ×2 + 基础治疗 ×2。</summary>
    Support,
    /// <summary>防御：基础打击 ×2 + 基础治疗 ×1 + 基础格挡 ×1。</summary>
    Defender
}

/// <summary>
/// 调查员静态定义：后续新增调查员时，仅需在此注册表追加一条定义并配好对应遗物、Pet 与卡牌即可自动纳入招募池。
/// </summary>
public sealed record InvestigatorDefinition(
    string Id,
    string DisplayName,
    InvestigatorRole Role,
    int BaseMaxHp,
    int DefaultTauntWeight,
    Type? PassiveRelicType,
    Type? ExclusiveLucyDrawCardType,
    Type? PetMonsterType,
    string PassiveTitle,
    string PassiveSummary,
    string Bio,
    string CampQuote,
    bool RequiresNecklacePlus = false,
    string? SpineScenePath = null,
    string? PortraitPath = null,
    string? StandingPortraitPath = null,
    string? AttackArtPath = null,
    string? CellPortraitPath = null,
    string? FacePortraitPath = null,
    string? CardOwnerBadgePath = null,
    string? PassiveIconPath = null,
    string? PartnerInvestigatorId = null,
    bool NeowOnlyRecruit = false);

/// <summary>
/// 全部调查员注册表（当前内置：海因、约翰、海拉、赛琳娜，以及露西的项链+专属可招募成员「露西」）。
/// </summary>
public static class InvestigatorRegistry
{
    public const string HeinId = "hein";
    public const string JohanId = "johan";
    public const string HeliaId = "helia";
    public const string SelenaId = "selena";
    public const string LucySelfId = "lucy_self";
    public const string LucyDefaultOwnerId = "lucy";

    private const string UiRoot = $"{Entry.ResPath}/images/ui/char_select";
    private const string OwnerRoot = $"{Entry.ResPath}/images/ui/card_owner";

    public const string LucyCardOwnerBadgePath = $"{OwnerRoot}/lucy.png";

    private static readonly List<InvestigatorDefinition> Definitions =
    [
        new(
            Id: HeinId,
            DisplayName: "海因",
            Role: InvestigatorRole.Attacker,
            BaseMaxHp: 37,
            DefaultTauntWeight: 100,
            PassiveRelicType: typeof(HeinFrenzyRelic),
            ExclusiveLucyDrawCardType: null,
            PetMonsterType: typeof(HeinPetMonster),
            PassiveTitle: "狂气",
            PassiveSummary: "释放技能击杀敌人时，将一半伤害追加释放给随机敌人。",
            Bio: "战士海因对法洛斯教团心怀强烈的恨意，能够在战斗中爆发出强大的潜能，但因浸染了狂气而不太容易受控制。\n\n拥有较高的体力值，适合应对成群的敌人。",
            CampQuote: "血之祭典的时间到了吗？呵呵……",
            SpineScenePath: $"{Entry.ResPath}/scenes/spine/hein_actor.tscn",
            PortraitPath: $"{Entry.ResPath}/images/characters/hein_icon.png",
            StandingPortraitPath: $"{UiRoot}/hein_standing.png",
            AttackArtPath: $"{UiRoot}/hein_select_full.png",
            CellPortraitPath: $"{UiRoot}/hein_cell.png",
            FacePortraitPath: $"{UiRoot}/hein_passive_banner.png",
            CardOwnerBadgePath: $"{OwnerRoot}/hein.png",
            PassiveIconPath: $"{UiRoot}/hein_passive.png"),
        new(
            Id: JohanId,
            DisplayName: "约翰",
            Role: InvestigatorRole.Attacker,
            BaseMaxHp: 29,
            DefaultTauntWeight: 100,
            PassiveRelicType: typeof(JohanMarksmanshipRelic),
            ExclusiveLucyDrawCardType: null,
            PetMonsterType: typeof(JohanPetMonster),
            PassiveTitle: "射击术",
            PassiveSummary: "从手中打出 1 费及以上技能时，若手牌没有「近身射击」，生成 1 张「近身射击」。",
            Bio: "约翰曾是一个平凡的年轻人，直到某一天在扭曲之地丢失了自己的恋人。经过多年的卧薪尝胆和苦心修行，他终于成为了专业的弓箭大师。为了寻找失踪的恋人，他自愿加入调查团。\n约翰能够灵活使用固定能力，手中的技能越多就越强大，是团队中的进攻型角色。",
            CampQuote: "为了爱丽丝，无论什么我都可以做到。",
            SpineScenePath: $"{Entry.ResPath}/scenes/spine/johan_actor.tscn",
            PortraitPath: $"{Entry.ResPath}/images/characters/johan_icon.png",
            StandingPortraitPath: $"{UiRoot}/johan_standing.png",
            AttackArtPath: $"{UiRoot}/johan_select_full.png",
            CellPortraitPath: $"{UiRoot}/johan_cell.png",
            FacePortraitPath: $"{UiRoot}/johan_face.png",
            CardOwnerBadgePath: $"{OwnerRoot}/johan.png",
            PassiveIconPath: $"{UiRoot}/johan_passive.png"),
        new(
            Id: HeliaId,
            DisplayName: "海拉",
            Role: InvestigatorRole.Attacker,
            BaseMaxHp: 32,
            DefaultTauntWeight: 100,
            PassiveRelicType: typeof(TwinsSharedLifeRelic),
            ExclusiveLucyDrawCardType: null,
            PetMonsterType: typeof(HeliaPetMonster),
            PassiveTitle: "共享生命",
            PassiveSummary: "濒死态受致命伤害时，若赛琳娜未濒死，由赛琳娜减半并转为非攻击伤害代承；双子同步复活。",
            Bio: "海拉和赛琳娜是一对双胞胎姐妹，小时候背着大人偷偷跑下来，在扭曲之地捡到了神秘魔石，并因此而获得了太阳和月亮之力。为了查明这难以承受的魔力来自何处，她们自愿加入了调查团。\n\n海拉使用极具破坏性的太阳之力焚烧敌军，是团队中的进攻型角色。\n\n海拉和赛琳娜只能在选择最初的2位调查队员时招募，不会在营地中出现。",
            CampQuote: "太阳的烈焰会烧尽一切障碍。",
            SpineScenePath: $"{Entry.ResPath}/scenes/spine/helia_actor.tscn",
            PortraitPath: $"{Entry.ResPath}/images/characters/helia_icon.png",
            StandingPortraitPath: $"{UiRoot}/helia_standing.png",
            AttackArtPath: $"{UiRoot}/helia_select_full.png",
            CellPortraitPath: $"{UiRoot}/helia_cell.png",
            FacePortraitPath: $"{UiRoot}/helia_face.png",
            CardOwnerBadgePath: $"{OwnerRoot}/helia.png",
            PassiveIconPath: $"{UiRoot}/helia_passive.png",
            PartnerInvestigatorId: SelenaId,
            NeowOnlyRecruit: true),
        new(
            Id: SelenaId,
            DisplayName: "赛琳娜",
            Role: InvestigatorRole.Support,
            BaseMaxHp: 32,
            DefaultTauntWeight: 100,
            PassiveRelicType: typeof(TwinsSharedLifeRelic),
            ExclusiveLucyDrawCardType: null,
            PetMonsterType: typeof(SelenaPetMonster),
            PassiveTitle: "共享生命",
            PassiveSummary: "濒死态受致命伤害时，若海拉未濒死，由海拉减半并转为非攻击伤害代承；双子同步复活。",
            Bio: "海拉和赛琳娜是一对双胞胎姐妹，小时候背着大人偷偷跑下来，在扭曲之地捡到了神秘魔石，并因此而获得了太阳和月亮之力。为了查明这难以承受的魔力来自何处，她们自愿加入了调查团。\n\n赛琳娜利用慈悲的月亮之力治愈友军，是团队中的辅助型角色。\n\n海拉和赛琳娜只能在选择最初的2位调查队员时招募，不会在营地中出现。",
            CampQuote: "月光会温柔地守护大家，姐姐也会一起的。",
            SpineScenePath: $"{Entry.ResPath}/scenes/spine/selena_actor.tscn",
            PortraitPath: $"{Entry.ResPath}/images/characters/selena_icon.png",
            StandingPortraitPath: $"{UiRoot}/selena_standing.png",
            AttackArtPath: $"{UiRoot}/selena_select_full.png",
            CellPortraitPath: $"{UiRoot}/selena_cell.png",
            FacePortraitPath: $"{UiRoot}/selena_face.png",
            CardOwnerBadgePath: $"{OwnerRoot}/selena.png",
            PassiveIconPath: $"{UiRoot}/selena_passive.png",
            PartnerInvestigatorId: HeliaId,
            NeowOnlyRecruit: true),
        new(
            Id: LucySelfId,
            DisplayName: "露西",
            Role: InvestigatorRole.Support,
            BaseMaxHp: 40,
            DefaultTauntWeight: 80,
            PassiveRelicType: null,
            ExclusiveLucyDrawCardType: null,
            PetMonsterType: typeof(LucySelfPetMonster),
            PassiveTitle: "时间领航员",
            PassiveSummary: "领航员亲自入阵分担伤害（露西的项链+ 专属）。",
            Bio: "拥有操控方舟时间之力的少女领航员，在获得强化项链后亦可亲自踏入前线支援队员。",
            CampQuote: "这一次，我也和大家一起战斗！",
            RequiresNecklacePlus: true,
            SpineScenePath: $"{Entry.ResPath}/scenes/spine/lucy_self_actor.tscn",
            PortraitPath: $"{Entry.ResPath}/images/characters/lucy_icon.png",
            StandingPortraitPath: $"{UiRoot}/lucy_standing.png",
            AttackArtPath: $"{UiRoot}/lucy_select_full.png",
            CellPortraitPath: $"{UiRoot}/lucy_cell.png",
            FacePortraitPath: $"{UiRoot}/lucy_passive_banner.png",
            CardOwnerBadgePath: $"{OwnerRoot}/lucy.png",
            PassiveIconPath: $"{Entry.ResPath}/images/relics/LucyNecklacePlusRelic.png")
    ];

    public static IReadOnlyList<InvestigatorDefinition> All => Definitions;

    public static InvestigatorDefinition? GetById(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        return Definitions.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<InvestigatorDefinition> GetRecruitableCandidates(
        bool hasNecklacePlus,
        IReadOnlySet<string> alreadyRecruitedIds,
        bool isNeow = false)
    {
        return Definitions
            .Where(d => (!d.RequiresNecklacePlus || hasNecklacePlus)
                && (!d.NeowOnlyRecruit || isNeow)
                && !alreadyRecruitedIds.Contains(d.Id))
            .ToList();
    }

    public static IReadOnlyList<Type> GetRoleStarterCards(InvestigatorRole role) => role switch
    {
        InvestigatorRole.Attacker => [typeof(ChronoBasicStrike), typeof(ChronoBasicStrike), typeof(ChronoBasicStrike), typeof(ChronoBasicHeal)],
        InvestigatorRole.Support => [typeof(ChronoBasicStrike), typeof(ChronoBasicStrike), typeof(ChronoBasicHeal), typeof(ChronoBasicHeal)],
        InvestigatorRole.Defender => [typeof(ChronoBasicStrike), typeof(ChronoBasicStrike), typeof(ChronoBasicHeal), typeof(ChronoBasicBlock)],
        _ => [typeof(ChronoBasicStrike), typeof(ChronoBasicStrike), typeof(ChronoBasicStrike), typeof(ChronoBasicHeal)]
    };

    public static string GetRoleDisplayName(InvestigatorRole role) => role switch
    {
        InvestigatorRole.Attacker => "输出",
        InvestigatorRole.Support => "治疗",
        InvestigatorRole.Defender => "防御",
        _ => "输出"
    };

    public static string GetRoleStarterCardsSummary(InvestigatorRole role) => role switch
    {
        InvestigatorRole.Attacker => "基础打击 ×3、基础治疗 ×1",
        InvestigatorRole.Support => "基础打击 ×2、基础治疗 ×2",
        InvestigatorRole.Defender => "基础打击 ×2、基础治疗 ×1、基础格挡 ×1",
        _ => "基础打击 ×3、基础治疗 ×1"
    };

    public static string GetRoleIconPath(InvestigatorRole role) => role switch
    {
        InvestigatorRole.Attacker => $"{UiRoot}/role_deal.png",
        InvestigatorRole.Support => $"{UiRoot}/role_heal.png",
        InvestigatorRole.Defender => $"{UiRoot}/role_tank.png",
        _ => $"{UiRoot}/role_deal.png"
    };
}
