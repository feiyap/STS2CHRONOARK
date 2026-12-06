using Steamworks;

namespace ChronoArk.Investigators;

/// <summary>
/// 露西可选初始牌类型（加速默认解锁，咔嚓！/摊牌需检测 Steam 超时空方舟 DLC）。
/// </summary>
public enum LucyStarterDrawKind
{
    Accelerate = 0,
    Snap = 1,
    Showdown = 2
}

/// <summary>
/// Steamworks《超时空方舟》DLC 检测工具。
/// - Chrono Ark 本体 AppId: 1188930
/// - Summer Twilight (沙滩 DLC) AppId: 2780000 -> 解锁「咔嚓！」
/// - High Roller (赌场 DLC) AppId: 3193720 -> 解锁「摊牌」
/// </summary>
public static class ChronoArkDlcHelper
{
    public const uint ChronoArkBaseAppId = 1188930;
    public const uint SummerTwilightDlcAppId = 2780000;
    public const uint HighRollerDlcAppId = 3193720;

    /// <summary>选人界面当前选中的露西初始牌。</summary>
    public static LucyStarterDrawKind SelectedStarterDraw { get; set; } = LucyStarterDrawKind.Accelerate;

    public static bool HasBeachDlc() => IsAppOwned(SummerTwilightDlcAppId);

    public static bool HasCasinoDlc() => IsAppOwned(HighRollerDlcAppId);

    public static bool IsStarterUnlocked(LucyStarterDrawKind kind) => kind switch
    {
        LucyStarterDrawKind.Accelerate => true,
        LucyStarterDrawKind.Snap => HasBeachDlc(),
        LucyStarterDrawKind.Showdown => HasCasinoDlc(),
        _ => false
    };

    public static LucyStarterDrawKind GetEffectiveStarterDraw()
    {
        return IsStarterUnlocked(SelectedStarterDraw)
            ? SelectedStarterDraw
            : LucyStarterDrawKind.Accelerate;
    }

    private static bool IsAppOwned(uint appId)
    {
        try
        {
            if (!SteamAPI.IsSteamRunning())
                return false;

            var id = new AppId_t(appId);
            return SteamApps.BIsSubscribedApp(id) || SteamApps.BIsDlcInstalled(id);
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"[DLC] 检测 Steam AppId {appId} 失败：{ex.Message}");
            return false;
        }
    }
}
