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
/// 四层分支 A：圣域（Sanctuary，槽位 3 — 普通终局路线，Boss：被遗忘的王）。
/// </summary>
[RegisterAct]
public sealed class SanctuaryAct : ChronoArkActBase
{
    protected override ActModel FallbackVanillaAct => ModelDb.Act<Glory>();
    protected override string FallbackVanillaActFolderName => "glory";

    protected override int NumberOfWeakEncounters => 1;

    // StandardActMap 会在 GetRowCount() - 7 处放置宝箱行，保持 >= 11 可保证单人与多人地图安全生成。
    protected override int BaseNumberOfRooms => 11;

    public override Color MapTraveledColor => new("3A2F1C");
    public override Color MapUntraveledColor => new("B89D68");
    public override Color MapBgColor => new("D9C79E");

    public override IEnumerable<EncounterModel> BossDiscoveryOrder =>
    [
        ModelDb.Encounter<SanctuaryForgottenKingBossEncounter>()
    ];

    public override IEnumerable<EventModel> AllEvents =>
    [
        ModelDb.Event<SanctuaryPlaceholderEvent>()
    ];

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
    [
        ModelDb.Encounter<SanctuaryWeakEncounter>(),
        ModelDb.Encounter<SanctuaryRegularEncounter>(),
        ModelDb.Encounter<SanctuaryEliteEncounter>(),
        ModelDb.Encounter<SanctuaryForgottenKingBossEncounter>(),
        ModelDb.Encounter<SanctuaryGuardianBossEncounter>()
    ];

    public override MapPointTypeCounts GetMapPointTypes(Rng mapRng)
    {
        return new MapPointTypeCounts(3, 4);
    }
}
