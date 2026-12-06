using ChronoArk.Investigators;
using ChronoArk.Settings;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 调查员通关记录补丁：
/// 当对局胜利结束时，记录当前露西队伍中所有参战调查员通关的最高进阶等级（0~9 为橙框，10 及以上为蓝框）。
/// </summary>
public sealed class InvestigatorClearRecordPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_investigator_clear_record";
    public static string Description => "Record highest cleared Ascension level for recruited Chrono Ark investigators on run victory";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(RunManager), nameof(RunManager.OnEnded), [typeof(bool)])
    ];

    public static void Postfix(RunManager __instance, bool isVictory)
    {
        if (!isVictory)
            return;

        try
        {
            var state = __instance.DebugOnlyGetState();
            if (state == null)
                return;

            var ascension = Math.Max(0, state.AscensionLevel);
            var clearedIds = new List<string>();
            foreach (var player in state.Players)
            {
                var party = ChronoArkPartyService.GetPartyData(player);
                if (party == null || party.Members.Count == 0)
                    continue;

                clearedIds.AddRange(party.Members.Select(m => m.Id));
            }

            if (clearedIds.Count > 0)
            {
                ChronoArkSettingsStore.RecordInvestigatorClears(clearedIds, ascension);
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"InvestigatorClearRecordPatch 记录通关进阶失败: {ex.Message}");
        }
    }
}
