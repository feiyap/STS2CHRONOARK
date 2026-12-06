using ChronoArk.Acts;
using ChronoArk.Encounters;
using ChronoArk.Settings;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 在 <see cref="ActModel.GetRandomList" /> 结果末尾按设置挂载第 4 层（默认占位为圣域，进入槽位 3 时由 RitsuLib
/// <c>ActEnterResolution</c> 按条件自动分流至圣域或数据空间）。
/// </summary>
public sealed class ActRandomListFourthActPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_fourth_act_random_list";
    public static string Description => "Append ChronoArk Act 4 (Sanctuary/DataSpace slot) to the run act list";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(ActModel), nameof(ActModel.GetRandomList))
    ];

    public static void Postfix(ref IEnumerable<ActModel> __result)
    {
        var settings = ChronoArkSettingsStore.Get();
        if (settings.Act4Mode == ChronoArkAct4Mode.Disabled)
            return;

        var shouldAppend = settings.Act4Mode is ChronoArkAct4Mode.ForceSanctuary or ChronoArkAct4Mode.ForceDataSpace
            || settings.ForceAct4ForVanillaRuns
            || settings.Acts1To3Mode != ChronoArkActs1To3Mode.VanillaOnly;

        if (!shouldAppend)
            return;

        var list = __result.ToList();
        if (list.Count >= 4)
            return;

        list.Add(ModelDb.Act<SanctuaryAct>());
        __result = list;
    }
}

/// <summary>
/// 原版 <see cref="TreasureRoom" /> 构造函数硬编码校验 <c>actIndex &lt;= 2</c>。
/// 第 4 层（索引 3）进入宝箱房时将其钳制到 2，防止抛 <see cref="ArgumentOutOfRangeException" />。
/// </summary>
public sealed class TreasureRoomActIndexClampPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_treasure_room_act_index_clamp";
    public static string Description => "Clamp TreasureRoom actIndex to [0, 2] for Act 4 compatibility";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(TreasureRoom), ".ctor", [typeof(int)], false, MethodType.Constructor)
    ];

    public static void Prefix(ref int actIndex)
    {
        if (actIndex > 2)
            actIndex = 2;
        else if (actIndex < 0)
            actIndex = 0;
    }
}

/// <summary>
/// 固定第 4 层 Boss 配置：
/// - 数据空间（<see cref="DataSpaceAct" />）：无论进阶等级，固定为双连战「阿扎尔 → 程序大师」。
/// - 圣域（<see cref="SanctuaryAct" />）：主 Boss 固定为「被遗忘的王」。
/// </summary>
public sealed class FourthActBossSetupPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_fourth_act_boss_setup";
    public static string Description => "Enforce fixed double boss for DataSpaceAct and primary boss for SanctuaryAct";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(ActModel), nameof(ActModel.GenerateRooms), [typeof(RunState)])
    ];

    public static void Postfix(ActModel __instance)
    {
        switch (__instance)
        {
            case DataSpaceAct dataSpace:
                dataSpace.SetBossEncounter(ModelDb.Encounter<DataSpaceAzarBossEncounter>());
                dataSpace.SetSecondBossEncounter(ModelDb.Encounter<DataSpaceProgramMasterBossEncounter>());
                break;

            case SanctuaryAct sanctuary:
                sanctuary.SetBossEncounter(ModelDb.Encounter<SanctuaryForgottenKingBossEncounter>());
                break;
        }
    }
}
