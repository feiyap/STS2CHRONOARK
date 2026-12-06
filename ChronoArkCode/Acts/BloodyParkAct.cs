using ChronoArk.Encounters;
using ChronoArk.Events;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Acts;

/// <summary>
/// 二层：血色公园（Bloody Park，槽位 1）。
/// </summary>
[RegisterAct]
public sealed class BloodyParkAct : ChronoArkActBase
{
    protected override ActModel FallbackVanillaAct => ModelDb.Act<Hive>();
    protected override string FallbackVanillaActFolderName => "hive";

    protected override int NumberOfWeakEncounters => 2;
    protected override int BaseNumberOfRooms => 14;

    public override Color MapTraveledColor => new("381D24");
    public override Color MapUntraveledColor => new("9E5A67");
    public override Color MapBgColor => new("B3767E");

    public override IEnumerable<EncounterModel> BossDiscoveryOrder =>
    [
        ModelDb.Encounter<BloodyParkBossEncounter>()
    ];

    public override IEnumerable<EventModel> AllEvents =>
    [
        ModelDb.Event<BloodyParkPlaceholderEvent>()
    ];

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
    [
        ModelDb.Encounter<BloodyParkWeakEncounter>(),
        ModelDb.Encounter<BloodyParkRegularEncounter>(),
        ModelDb.Encounter<BloodyParkEliteEncounter>(),
        ModelDb.Encounter<BloodyParkBossEncounter>()
    ];
}
