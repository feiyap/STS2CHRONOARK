using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.UI;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Debug;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.PauseMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib;
using STS2RitsuLib.RuntimeInput;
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
    public string PartyStatusHotkey { get; set; } = "Tab";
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
                    ModSettingsText.Literal("关闭时，仅在使用「露西」或启用方舟楼层时于本局挂载第 4 层。")))
            .AddSection("ui", section => section
                .WithTitle(ModSettingsText.Literal("界面与快捷键"))
                .AddKeyBinding(
                    "party_status_hotkey",
                    ModSettingsText.Literal("调查员状态界面快捷键"),
                    new ModSettingsValueBinding<ChronoArkModSettings, string>(
                        Entry.ModId,
                        Key,
                        SaveScope.Global,
                        s => s.PartyStatusHotkey,
                        (s, value) =>
                        {
                            s.PartyStatusHotkey = value?.Trim() ?? string.Empty;
                            ChronoArkPartyHotkeyController.ApplyConfiguredBinding(s.PartyStatusHotkey);
                        }),
                    allowModifierCombos: true,
                    allowModifierOnly: false,
                    distinguishModifierSides: false,
                    description: ModSettingsText.Literal("在非战斗中按下此键唤出或关闭调查员状态界面（默认 Tab；留空则仅点击左上角露西头像打开）。"))));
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

/// <summary>
/// 调查员状态界面运行时快捷键控制器：
/// - 在游戏就绪后注册至 RitsuLib <see cref="RuntimeHotkeyService" /> 并在设置修改时实时重绑定；
/// - 同时向 <see cref="NTopBar" /> 提供按键匹配与去重入口，避免默认 Tab 键被 Godot 焦点导航（ui_focus_next）吞掉。
/// </summary>
public static class ChronoArkPartyHotkeyController
{
    private const string HotkeyId = "chrono_ark.party_status_overlay";
    private const string DefaultBinding = "Tab";

    private static readonly Lock SyncRoot = new();
    private static IDisposable? _gameReadySub;
    private static IRuntimeHotkeyHandle? _hotkeyHandle;
    private static bool _isGameReady;
    private static ulong _lastHandledFrame = ulong.MaxValue;

    private static string _activeBindingText = DefaultBinding;
    private static ParsedBinding? _parsedBinding = ParseBinding(DefaultBinding);

    private readonly record struct ParsedBinding(Key Key, bool Ctrl, bool Alt, bool Shift, bool Meta);

    public static void Initialize()
    {
        lock (SyncRoot)
        {
            ApplyConfiguredBinding(ChronoArkSettingsStore.Get().PartyStatusHotkey);

            _gameReadySub ??= RitsuLibFramework.SubscribeLifecycle<GameReadyEvent>(_ =>
            {
                lock (SyncRoot)
                {
                    _isGameReady = true;
                    SyncRuntimeRegistrationLocked();
                }
            });
        }
    }

    public static string GetDisplayBinding()
    {
        var current = _activeBindingText;
        return string.IsNullOrWhiteSpace(current) ? "未绑定" : current;
    }

    public static void ApplyConfiguredBinding(string? rawBinding)
    {
        lock (SyncRoot)
        {
            var trimmed = rawBinding?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                _activeBindingText = string.Empty;
                _parsedBinding = null;
            }
            else if (RuntimeHotkeyService.TryNormalizeBinding(trimmed, out var normalized))
            {
                _activeBindingText = normalized;
                _parsedBinding = ParseBinding(normalized);
            }
            else
            {
                _activeBindingText = trimmed;
                _parsedBinding = ParseBinding(trimmed);
            }

            if (_isGameReady)
            {
                SyncRuntimeRegistrationLocked();
            }
        }
    }

    public static void MarkHandledThisFrame()
    {
        _lastHandledFrame = Engine.GetProcessFrames();
    }

    public static bool MatchesKeyEvent(InputEventKey keyEvent)
    {
        var parsed = _parsedBinding;
        if (parsed == null)
            return false;

        var b = parsed.Value;
        if (keyEvent.CtrlPressed != b.Ctrl
            || keyEvent.AltPressed != b.Alt
            || keyEvent.ShiftPressed != b.Shift
            || keyEvent.MetaPressed != b.Meta)
        {
            return false;
        }

        return keyEvent.Keycode == b.Key || keyEvent.PhysicalKeycode == b.Key;
    }

    public static bool TryTriggerToggle()
    {
        var frame = Engine.GetProcessFrames();
        if (_lastHandledFrame == frame)
            return false;

        // 已打开状态下按快捷键直接关闭。
        if (InvestigatorStatusOverlay.IsOpen)
        {
            _lastHandledFrame = frame;
            InvestigatorStatusOverlay.Close();
            return true;
        }

        if (!CanOpenByHotkey(out var player) || player == null)
            return false;

        _lastHandledFrame = frame;
        InvestigatorStatusOverlay.ShowFor(player);
        return true;
    }

    private static bool CanOpenByHotkey(out MegaCrit.Sts2.Core.Entities.Players.Player? player)
    {
        player = null;

        if (!RunManager.Instance.IsInProgress || RunManager.Instance.State == null)
            return false;

        // 仅允许在非战斗状态（或战斗已结束时）通过快捷键唤出。
        if (CombatManager.Instance.IsInProgress && !CombatManager.Instance.IsOverOrEnding)
            return false;

        // 开发者控制台打开或正在编辑文本时屏蔽。
        if (NDevConsole.Instance != null && GodotObject.IsInstanceValid(NDevConsole.Instance) && NDevConsole.Instance.Visible)
            return false;

        if (Engine.GetMainLoop() is SceneTree { Root: { } root })
        {
            var focus = root.GetViewport()?.GuiGetFocusOwner();
            if ((focus is LineEdit le && le.IsEditing())
                || (focus is NMegaTextEdit mte && mte.IsEditing())
                || focus is TextEdit)
            {
                return false;
            }
        }

        // 暂停菜单、设置/模组设置页、模态弹窗或选人/复活界面打开时不抢占输入。
        var capstone = NCapstoneContainer.Instance?.CurrentCapstoneScreen;
        if (capstone is NPauseMenu or NSettingsScreen)
            return false;

        if (capstone != null && capstone.GetType().Name.Contains("Settings", StringComparison.OrdinalIgnoreCase))
            return false;

        if (NModalContainer.Instance?.OpenModal != null)
            return false;

        if (InvestigatorStatusOverlay.IsSelectionOverlayOpen())
            return false;

        var localPlayer = LocalContext.GetMe(RunManager.Instance.State);
        if (localPlayer == null)
            return false;

        if (localPlayer.Character is not LucyCharacter && ChronoArkPartyService.GetNecklace(localPlayer) == null)
            return false;

        player = localPlayer;
        return true;
    }

    private static void SyncRuntimeRegistrationLocked()
    {
        if (string.IsNullOrWhiteSpace(_activeBindingText))
        {
            _hotkeyHandle?.Dispose();
            _hotkeyHandle = null;
            return;
        }

        if (_hotkeyHandle != null && _hotkeyHandle.IsRegistered)
        {
            if (_hotkeyHandle.TryRebind(_activeBindingText, out _))
                return;

            _hotkeyHandle.Dispose();
            _hotkeyHandle = null;
        }

        try
        {
            _hotkeyHandle = RuntimeHotkeyService.Register(
                _activeBindingText,
                () => TryTriggerToggle(),
                new RuntimeHotkeyOptions
                {
                    Id = HotkeyId,
                    DisplayName = RuntimeHotkeyText.Literal("调查员状态界面"),
                    Description = RuntimeHotkeyText.Literal("非战斗中开关超时空方舟调查团状态界面"),
                    Category = RuntimeHotkeyText.Literal("超时空方舟"),
                    MarkInputHandled = true,
                    SuppressWhenTextInputFocused = true,
                    SuppressWhenDevConsoleVisible = true,
                    DebugName = "ChronoArk.PartyStatusOverlay"
                });
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"注册调查员状态界面快捷键 '{_activeBindingText}' 失败: {ex.Message}");
        }
    }

    private static ParsedBinding? ParseBinding(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        bool ctrl = false, alt = false, shift = false, meta = false;
        Key? primary = null;

        foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var token = raw.Trim();
            var lower = token.ToLowerInvariant();
            if (lower is "ctrl" or "control" or "lctrl" or "rctrl" or "leftctrl" or "rightctrl")
            {
                ctrl = true;
                continue;
            }

            if (lower is "alt" or "lalt" or "ralt" or "leftalt" or "rightalt")
            {
                alt = true;
                continue;
            }

            if (lower is "shift" or "lshift" or "rshift" or "leftshift" or "rightshift")
            {
                shift = true;
                continue;
            }

            if (lower is "meta" or "cmd" or "command" or "win" or "super" or "lmeta" or "rmeta")
            {
                meta = true;
                continue;
            }

            if (TryParseKeyToken(token, out var key))
            {
                primary = key;
            }
            else
            {
                return null;
            }
        }

        return primary.HasValue ? new ParsedBinding(primary.Value, ctrl, alt, shift, meta) : null;
    }

    private static bool TryParseKeyToken(string token, out Key key)
    {
        if (Enum.TryParse(token, ignoreCase: true, out key) && key != Key.None)
            return true;

        var normalized = token.Trim().ToLowerInvariant();
        key = normalized switch
        {
            "esc" => Key.Escape,
            "return" => Key.Enter,
            "spacebar" => Key.Space,
            "pgup" => Key.Pageup,
            "pgdn" => Key.Pagedown,
            "del" => Key.Delete,
            "ins" => Key.Insert,
            "backquote" or "`" => Key.Quoteleft,
            "-" => Key.Minus,
            "=" => Key.Equal,
            "[" => Key.Bracketleft,
            "]" => Key.Bracketright,
            ";" => Key.Semicolon,
            "'" => Key.Apostrophe,
            "," => Key.Comma,
            "." => Key.Period,
            "/" => Key.Slash,
            "\\" => Key.Backslash,
            _ => Key.None
        };

        if (key != Key.None)
            return true;

        if (normalized.Length == 1 && normalized[0] is >= '0' and <= '9')
        {
            key = (Key)((int)Key.Key0 + (normalized[0] - '0'));
            return true;
        }

        return false;
    }
}
