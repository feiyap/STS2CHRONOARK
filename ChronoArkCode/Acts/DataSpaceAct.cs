using ChronoArk.Encounters;
using ChronoArk.Events;
using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Random;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Acts;

/// <summary>
/// 四层分支 B：数据空间（Data Space，槽位 3 — 真结局路线，固定双 Boss 连战：阿扎尔 → 程序大师）。
/// </summary>
[RegisterAct]
public sealed class DataSpaceAct : ChronoArkActBase
{
    protected override ActModel FallbackVanillaAct => ModelDb.Act<Glory>();
    protected override string FallbackVanillaActFolderName => "glory";

    protected override int NumberOfWeakEncounters => 1;
    protected override int BaseNumberOfRooms => 11;

    public override Color MapTraveledColor => new("132238");
    public override Color MapUntraveledColor => new("4A8BB8");
    public override Color MapBgColor => new("6BA7CC");

    public override IEnumerable<EncounterModel> BossDiscoveryOrder =>
    [
        ModelDb.Encounter<DataSpaceAzarBossEncounter>(),
        ModelDb.Encounter<DataSpaceProgramMasterBossEncounter>()
    ];

    public override IEnumerable<EventModel> AllEvents =>
    [
        ModelDb.Event<DataSpacePlaceholderEvent>()
    ];

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
    [
        ModelDb.Encounter<DataSpaceWeakEncounter>(),
        ModelDb.Encounter<DataSpaceRegularEncounter>(),
        ModelDb.Encounter<DataSpaceEliteEncounter>(),
        ModelDb.Encounter<DataSpaceAzarBossEncounter>(),
        ModelDb.Encounter<DataSpaceProgramMasterBossEncounter>()
    ];

    public override MapPointTypeCounts GetMapPointTypes(Rng mapRng)
    {
        return new MapPointTypeCounts(3, 4);
    }
}
