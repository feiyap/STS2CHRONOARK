using ChronoArk.Acts;
using ChronoArk.Monsters;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Encounters;

/// <summary>
/// 正式 Boss 遭遇基类：接入自定义地图大头像（<c>*_map.png</c> + <c>*_map_outline.png</c>）
/// 与顶栏/跑局历史小头像（<c>*_small.png</c> + <c>*_small_outline.png</c>）。
/// </summary>
public abstract class ChronoArkCustomBossEncounterBase : ModEncounterTemplate
{
    private const string BossIconRoot = $"{Entry.ResPath}/images/map/bosses";

    protected abstract string BossIconSlug { get; }

    public override RoomType RoomType => RoomType.Boss;

    // 直接覆写 EncounterModel.BossNodePath（不走 CustomBossNodePath），
    // 避免 RitsuLib 对无后缀前缀做 ResourceExists 校验而回退至原版占位路径。
    public override string BossNodePath => $"{BossIconRoot}/{BossIconSlug}_map";

    public override IEnumerable<string>? CustomMapNodeAssetPaths =>
    [
        $"{BossIconRoot}/{BossIconSlug}_map.png",
        $"{BossIconRoot}/{BossIconSlug}_map_outline.png",
        $"{BossIconRoot}/{BossIconSlug}_small.png",
        $"{BossIconRoot}/{BossIconSlug}_small_outline.png"
    ];

    public override string? CustomRunHistoryIconPath => $"{BossIconRoot}/{BossIconSlug}_small.png";

    public override string? CustomRunHistoryIconOutlinePath => $"{BossIconRoot}/{BossIconSlug}_small_outline.png";

    public override IEnumerable<string>? CustomExtraAssetPaths =>
    [
        $"{BossIconRoot}/{BossIconSlug}_small.png",
        $"{BossIconRoot}/{BossIconSlug}_small_outline.png"
    ];
}

/// <summary>
/// Boss 遭遇占位基类：复用指定原版 Boss 的地图节点图标与历史/顶栏图标资源，防止预加载缺失。
/// </summary>
public abstract class ChronoArkBossEncounterPlaceholderBase : ModEncounterTemplate
{
    protected virtual EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<QueenBoss>();

    public override RoomType RoomType => RoomType.Boss;
    public override string? CustomBossNodePath => FallbackVanillaBossEncounter.BossNodePath;
    public override IEnumerable<string>? CustomMapNodeAssetPaths => FallbackVanillaBossEncounter.MapNodeAssetPaths;

    public override string? CustomRunHistoryIconPath =>
        ImageHelper.GetRoomIconPath(MapPointType.Boss, RoomType.Boss, FallbackVanillaBossEncounter.Id);

    public override string? CustomRunHistoryIconOutlinePath =>
        ImageHelper.GetRoomIconOutlinePath(MapPointType.Boss, RoomType.Boss, FallbackVanillaBossEncounter.Id);
}

// 一层「迷雾庭院」已切换至正式遭遇（Encounters/MistyGarden/）。

// ============================================================
// 二层：血色公园（Bloody Park）占位遭遇
// ============================================================

[RegisterActEncounter(typeof(BloodyParkAct))]
public sealed class BloodyParkWeakEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)];
}

[RegisterActEncounter(typeof(BloodyParkAct))]
public sealed class BloodyParkRegularEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null),
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(BloodyParkAct))]
public sealed class BloodyParkEliteEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null),
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(BloodyParkAct))]
public sealed class BloodyParkBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<TheInsatiableBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<BloodyParkBossPlaceholder>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<BloodyParkBossPlaceholder>().ToMutable(), null)];
}

// ============================================================
// 三层：白色墓地（White Grave）占位遭遇
// ============================================================

[RegisterActEncounter(typeof(WhiteGraveAct))]
public sealed class WhiteGraveWeakEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)];
}

[RegisterActEncounter(typeof(WhiteGraveAct))]
public sealed class WhiteGraveRegularEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null),
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(WhiteGraveAct))]
public sealed class WhiteGraveEliteEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null),
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(WhiteGraveAct))]
public sealed class WhiteGraveBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<QueenBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<WhiteGraveBossPlaceholder>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<WhiteGraveBossPlaceholder>().ToMutable(), null)];
}

// ============================================================
// 四层 A：圣域（Sanctuary）占位遭遇
// ============================================================

[RegisterActEncounter(typeof(SanctuaryAct))]
public sealed class SanctuaryWeakEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)];
}

[RegisterActEncounter(typeof(SanctuaryAct))]
public sealed class SanctuaryRegularEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null),
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(SanctuaryAct))]
public sealed class SanctuaryEliteEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null),
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(SanctuaryAct))]
public sealed class SanctuaryForgottenKingBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<AeonglassBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ForgottenKingBossPlaceholder>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<ForgottenKingBossPlaceholder>().ToMutable(), null)];
}

[RegisterActEncounter(typeof(SanctuaryAct))]
public sealed class SanctuaryGuardianBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<TestSubjectBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<SanctuaryGuardianBossPlaceholder>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<SanctuaryGuardianBossPlaceholder>().ToMutable(), null)];
}

// ============================================================
// 四层 B：数据空间（Data Space）占位遭遇（固定双 Boss 连战：阿扎尔 → 程序大师）
// ============================================================

[RegisterActEncounter(typeof(DataSpaceAct))]
public sealed class DataSpaceWeakEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)];
}

[RegisterActEncounter(typeof(DataSpaceAct))]
public sealed class DataSpaceRegularEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null),
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(DataSpaceAct))]
public sealed class DataSpaceEliteEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ChronoArkPlaceholderMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null),
        (ModelDb.Monster<ChronoArkPlaceholderMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(DataSpaceAct))]
public sealed class DataSpaceAzarBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<TestSubjectBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<AzarBossPlaceholder>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<AzarBossPlaceholder>().ToMutable(), null)];
}

[RegisterActEncounter(typeof(DataSpaceAct))]
public sealed class DataSpaceProgramMasterBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<AeonglassBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ProgramMasterBossPlaceholder>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<ProgramMasterBossPlaceholder>().ToMutable(), null)];
}
