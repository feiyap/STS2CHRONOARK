using ChronoArk.Encounters.MistyGarden;
using ChronoArk.Events.MistyGarden;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Acts;

/// <summary>
/// 一层：迷雾庭院（Misty Garden，槽位 0）。
/// 包含 3 场弱小遭遇、8 场普通遭遇、3 场精英遭遇、3 名主线 Boss（呼吸的铠甲 / 魔女 / 石魔）、
/// 1 名事件替换关底 Boss（多尔希爵士）、1 场事件战斗（厨房女仆）与 7 个专属事件。
/// </summary>
[RegisterAct]
public sealed class MistyGardenAct : ChronoArkActBase
{
    protected override ActModel FallbackVanillaAct => ModelDb.Act<Overgrowth>();
    protected override string FallbackVanillaActFolderName => "overgrowth";

    protected override int NumberOfWeakEncounters => 3;
    protected override int BaseNumberOfRooms => 15;

    public override Color MapTraveledColor => new("253038");
    public override Color MapUntraveledColor => new("6F8694");
    public override Color MapBgColor => new("8BA1AC");

    public override IEnumerable<EncounterModel> BossDiscoveryOrder =>
    [
        ModelDb.Encounter<LivingArmorBossEncounter>(),
        ModelDb.Encounter<WitchBossEncounter>(),
        ModelDb.Encounter<GolemBossEncounter>()
    ];

    public override IEnumerable<EventModel> AllEvents =>
    [
        ModelDb.Event<MistyBuriedSwordEvent>(),
        ModelDb.Event<MistyMaidDormitoryEvent>(),
        ModelDb.Event<MistyMysteryJarEvent>(),
        ModelDb.Event<MistyBloodBankEvent>(),
        ModelDb.Event<MistyWishingFountainEvent>(),
        ModelDb.Event<MistySimpleBlacksmithEvent>(),
        ModelDb.Event<MistyWitchSafeEvent>()
    ];

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
    [
        // 弱小遭遇（3 场）
        ModelDb.Encounter<MistyHedgehogMageWeakEncounter>(),
        ModelDb.Encounter<MistyMaidDollWeakEncounter>(),
        ModelDb.Encounter<MistyDoubleTableWeakEncounter>(),
        // 普通遭遇（8 场）
        ModelDb.Encounter<MistyStatuesNormalEncounter>(),
        ModelDb.Encounter<MistyButlerMaidNormalEncounter>(),
        ModelDb.Encounter<MistySoldierApprenticeNormalEncounter>(),
        ModelDb.Encounter<MistyTripleHedgehogMaidNormalEncounter>(),
        ModelDb.Encounter<MistyHedgehogPackNormalEncounter>(),
        ModelDb.Encounter<MistyMansionServantsNormalEncounter>(),
        ModelDb.Encounter<MistyCarpenterDollNormalEncounter>(),
        ModelDb.Encounter<MistyPharosVanguardNormalEncounter>(),
        // 精英遭遇（3 场）
        ModelDb.Encounter<MistyPharosSquadEliteEncounter>(),
        ModelDb.Encounter<MistyCarpenterEliteEncounter>(),
        ModelDb.Encounter<CerberusEliteEncounter>(),
        // 主线 Boss（3 选 1）
        ModelDb.Encounter<LivingArmorBossEncounter>(),
        ModelDb.Encounter<WitchBossEncounter>(),
        ModelDb.Encounter<GolemBossEncounter>()
    ];
}
