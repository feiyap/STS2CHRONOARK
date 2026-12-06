using ChronoArk.Encounters;
using ChronoArk.Events;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Acts;

/// <summary>
/// 三层：白色墓地（White Grave，槽位 2）。
/// </summary>
[RegisterAct]
public sealed class WhiteGraveAct : ChronoArkActBase
{
    protected override ActModel FallbackVanillaAct => ModelDb.Act<Glory>();
    protected override string FallbackVanillaActFolderName => "glory";

    protected override int NumberOfWeakEncounters => 2;
    protected override int BaseNumberOfRooms => 13;

    public override Color MapTraveledColor => new("2A2E38");
    public override Color MapUntraveledColor => new("8E99A8");
    public override Color MapBgColor => new("BAC4CF");

    public override IEnumerable<EncounterModel> BossDiscoveryOrder =>
    [
        ModelDb.Encounter<WhiteGraveBossEncounter>()
    ];

    public override IEnumerable<EventModel> AllEvents =>
    [
        ModelDb.Event<WhiteGraveClockTowerEchoEvent>()
    ];

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
    [
        ModelDb.Encounter<WhiteGraveWeakEncounter>(),
        ModelDb.Encounter<WhiteGraveRegularEncounter>(),
        ModelDb.Encounter<WhiteGraveEliteEncounter>(),
        ModelDb.Encounter<WhiteGraveBossEncounter>()
    ];
}
