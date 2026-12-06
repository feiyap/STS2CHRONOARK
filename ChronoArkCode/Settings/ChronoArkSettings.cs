using STS2RitsuLib;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;

namespace ChronoArk.Settings;

/// <summary>
/// 1~3 层（迷雾庭院 / 血色公园 / 白色墓地）接入模式。
/// </summary>
public enum ChronoArkActs1To3Mode
{
    Random = 0,
    Always = 1,
    VanillaOnly = 2
}

/// <summary>
/// 第 4 层（圣域 / 数据空间）触发与分流模式。
/// </summary>
public enum ChronoArkAct4Mode
{
    Auto = 0,
    ForceSanctuary = 1,
    ForceDataSpace = 2,
    Disabled = 3
}

/// <summary>
/// 超时空方舟模组全局设置。
/// </summary>
public sealed class ChronoArkModSettings
{
    public ChronoArkActs1To3Mode Acts1To3Mode { get; set; } = ChronoArkActs1To3Mode.Random;
    public ChronoArkAct4Mode Act4Mode { get; set; } = ChronoArkAct4Mode.Auto;
    public bool ForceAct4ForVanillaRuns { get; set; } = false;
}

/// <summary>
/// 调查员通关进阶持久化记录（用于选人界面区分无框 / 橙框进阶 0~9 / 蓝框进阶 10 通关）。
/// </summary>
public sealed class ChronoArkClearProgress
{
    public Dictionary<string, int> HighestAscensionCleared { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// 模组设置存档与 RitsuLib 设置页面注册。
/// </summary>
public static class ChronoArkSettingsStore
{
    public const string Key = "settings";
    public const string FileName = "settings.json";
    public const string ClearsKey = "investigator_clears";
    public const string ClearsFileName = "investigator_clears.json";

    public static void Register()
    {
        using (RitsuLibFramework.BeginModDataRegistration(Entry.ModId))
        {
            var store = RitsuLibFramework.GetDataStore(Entry.ModId);
            store.Register<ChronoArkModSettings>(
                Key,
                FileName,
                SaveScope.Global,
                () => new(),
                autoCreateIfMissing: true);
            store.Register<ChronoArkClearProgress>(
                ClearsKey,
                ClearsFileName,
                SaveScope.Global,
                () => new(),
                autoCreateIfMissing: true);
        }

        RitsuLibFramework.RegisterModSettings(Entry.ModId, page => page
            .WithTitle(ModSettingsText.Literal("超时空方舟"))
            .WithModDisplayName(ModSettingsText.Literal("超时空方舟"))
            .AddSection("acts", section => section
                .WithTitle(ModSettingsText.Literal("楼层设置"))
                .AddEnumChoice(
                    "acts_1_to_3_mode",
                    ModSettingsText.Literal("1~3 层出现模式"),
                    new ModSettingsValueBinding<ChronoArkModSettings, ChronoArkActs1To3Mode>(
                        Entry.ModId,
                        Key,
                        SaveScope.Global,
                        s => s.Acts1To3Mode,
                        (s, value) => s.Acts1To3Mode = value),
                    value => value switch
                    {
                        ChronoArkActs1To3Mode.Always => ModSettingsText.Literal("总是进入方舟楼层"),
                        ChronoArkActs1To3Mode.VanillaOnly => ModSettingsText.Literal("仅原版楼层"),
                        _ => ModSettingsText.Literal("与原版随机出现")
                    },
                    ModSettingsText.Literal("控制一层「迷雾庭院」、二层「血色公园」、三层「白色墓地」的进入方式。"),
                    ModSettingsChoicePresentation.Dropdown)
                .AddEnumChoice(
                    "act_4_mode",
                    ModSettingsText.Literal("第 4 层（圣域 / 数据空间）模式"),
                    new ModSettingsValueBinding<ChronoArkModSettings, ChronoArkAct4Mode>(
                        Entry.ModId,
                        Key,
                        SaveScope.Global,
                        s => s.Act4Mode,
                        (s, value) => s.Act4Mode = value),
                    value => value switch
                    {
                        ChronoArkAct4Mode.ForceSanctuary => ModSettingsText.Literal("强制进入「圣域」"),
                        ChronoArkAct4Mode.ForceDataSpace => ModSettingsText.Literal("强制进入「数据空间」"),
                        ChronoArkAct4Mode.Disabled => ModSettingsText.Literal("关闭第 4 层"),
                        _ => ModSettingsText.Literal("按条件分流（默认圣域，持密钥进数据空间）")
                    },
                    ModSettingsText.Literal("通关第 3 层后是否进入第 4 层，以及圣域/数据空间的分流方式。"),
                    ModSettingsChoicePresentation.Dropdown)
                .AddToggle(
                    "force_act4_vanilla_runs",
                    ModSettingsText.Literal("纯原版对局也开启第 4 层"),
                    new ModSettingsValueBinding<ChronoArkModSettings, bool>(
                        Entry.ModId,
                        Key,
                        SaveScope.Global,
                        s => s.ForceAct4ForVanillaRuns,
                        (s, value) => s.ForceAct4ForVanillaRuns = value),
                    ModSettingsText.Literal("关闭时，仅在使用「露西」或启用方舟楼层时于本局挂载第 4 层。"))));
    }

    public static ChronoArkModSettings Get()
    {
        try
        {
            return RitsuLibFramework.GetDataStore(Entry.ModId)
                .Get<ChronoArkModSettings>(Key);
        }
        catch (Exception)
        {
            return new ChronoArkModSettings();
        }
    }

    /// <summary>
    /// 获取指定调查员的历史最高通关进阶等级；未通关过返回 -1。
    /// </summary>
    public static int GetHighestClearedAscension(string investigatorId)
    {
        if (string.IsNullOrWhiteSpace(investigatorId))
            return -1;

        try
        {
            var progress = RitsuLibFramework.GetDataStore(Entry.ModId)
                .Get<ChronoArkClearProgress>(ClearsKey);
            if (progress.HighestAscensionCleared != null
                && progress.HighestAscensionCleared.TryGetValue(investigatorId, out var level))
            {
                return level;
            }
        }
        catch (Exception)
        {
            // 数据尚未初始化时视为未通关。
        }

        return -1;
    }

    /// <summary>
    /// 胜利结算时记录本局参战调查员通关的最高进阶等级并持久化落盘。
    /// </summary>
    public static void RecordInvestigatorClears(IEnumerable<string> investigatorIds, int ascensionLevel)
    {
        var ids = investigatorIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (ids.Count == 0)
            return;

        try
        {
            var store = RitsuLibFramework.GetDataStore(Entry.ModId);
            var changed = false;
            store.Modify<ChronoArkClearProgress>(ClearsKey, data =>
            {
                data.HighestAscensionCleared ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var id in ids)
                {
                    if (!data.HighestAscensionCleared.TryGetValue(id, out var existing) || ascensionLevel > existing)
                    {
                        data.HighestAscensionCleared[id] = ascensionLevel;
                        changed = true;
                    }
                }
            });

            if (changed)
            {
                store.Save(ClearsKey);
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"保存调查员通关记录失败: {ex.Message}");
        }
    }
}
