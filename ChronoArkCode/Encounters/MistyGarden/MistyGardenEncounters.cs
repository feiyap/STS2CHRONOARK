using ChronoArk.Acts;
using ChronoArk.Monsters.MistyGarden;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Encounters.MistyGarden;

// ============================================================
// 一层「迷雾庭院」弱小遭遇（固定 3 组）
// ============================================================

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyHedgehogMageWeakEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<GrassHedgehogMonster>(), ModelDb.Monster<MageStatueMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<GrassHedgehogMonster>().ToMutable(), null),
        (ModelDb.Monster<MageStatueMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyMaidDollWeakEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<MaidDollMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<MaidDollMonster>().ToMutable(), null)];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyDoubleTableWeakEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<PossessedTableMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        var table1 = (PossessedTableMonster)ModelDb.Monster<PossessedTableMonster>().ToMutable();
        var table2 = (PossessedTableMonster)ModelDb.Monster<PossessedTableMonster>().ToMutable();
        table1.StartWithTea = false;
        table2.StartWithTea = true;
        return [(table1, null), (table2, null)];
    }
}

// ============================================================
// 一层「迷雾庭院」普通遭遇（8 组）
// ============================================================

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyStatuesNormalEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<SoldierStatueMonster>(), ModelDb.Monster<MageStatueMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<SoldierStatueMonster>().ToMutable(), null),
        (ModelDb.Monster<MageStatueMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyButlerMaidNormalEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<ButlerDollMonster>(), ModelDb.Monster<MaidDollMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ButlerDollMonster>().ToMutable(), null),
        (ModelDb.Monster<MaidDollMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistySoldierApprenticeNormalEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<SoldierStatueMonster>(), ModelDb.Monster<ApprenticeMaidMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<SoldierStatueMonster>().ToMutable(), null),
        (ModelDb.Monster<ApprenticeMaidMonster>().ToMutable(), null),
        (ModelDb.Monster<ApprenticeMaidMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyTripleHedgehogMaidNormalEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<TripleHedgehogMonster>(), ModelDb.Monster<ApprenticeMaidMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<TripleHedgehogMonster>().ToMutable(), null),
        (ModelDb.Monster<ApprenticeMaidMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyHedgehogPackNormalEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<TripleHedgehogMonster>(), ModelDb.Monster<MageStatueMonster>(), ModelDb.Monster<GrassHedgehogMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<TripleHedgehogMonster>().ToMutable(), null),
        (ModelDb.Monster<MageStatueMonster>().ToMutable(), null),
        (ModelDb.Monster<GrassHedgehogMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyMansionServantsNormalEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<ButlerDollMonster>(), ModelDb.Monster<MaidDollMonster>(), ModelDb.Monster<ApprenticeMaidMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<ButlerDollMonster>().ToMutable(), null),
        (ModelDb.Monster<MaidDollMonster>().ToMutable(), null),
        (ModelDb.Monster<ApprenticeMaidMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyCarpenterDollNormalEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<CarpenterDollMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<CarpenterDollMonster>().ToMutable(), null)];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyPharosVanguardNormalEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<PharosWarriorMonster>(), ModelDb.Monster<PharosMageMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<PharosWarriorMonster>().ToMutable(), null),
        (ModelDb.Monster<PharosMageMonster>().ToMutable(), null)
    ];
}

// ============================================================
// 一层「迷雾庭院」精英遭遇（3 组）
// ============================================================

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyPharosSquadEliteEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
    [
        ModelDb.Monster<PharosTankMonster>(),
        ModelDb.Monster<PharosWarriorMonster>(),
        ModelDb.Monster<PharosMageMonster>(),
        ModelDb.Monster<PharosHealerMonster>()
    ];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<PharosTankMonster>().ToMutable(), null),
        (ModelDb.Monster<PharosWarriorMonster>().ToMutable(), null),
        (ModelDb.Monster<PharosMageMonster>().ToMutable(), null),
        (ModelDb.Monster<PharosHealerMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class MistyCarpenterEliteEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<CarpenterDollMonster>(), ModelDb.Monster<MageStatueMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<CarpenterDollMonster>().ToMutable(), null),
        (ModelDb.Monster<MageStatueMonster>().ToMutable(), null)
    ];
}

[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class CerberusEliteEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<CerberusMonster>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<CerberusMonster>().ToMutable(), null)];
}
