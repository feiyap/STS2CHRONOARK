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
