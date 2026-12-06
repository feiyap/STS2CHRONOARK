using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.Relics;
using ChronoArk.UI;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Models;
using STS2RitsuLib.Utils;

namespace ChronoArk.Patches;

/// <summary>
/// 在选人界面选中「露西」时展示初始露西抽选择栏：
/// - 加速（默认解锁）
/// - 咔嚓！（需拥有 Steam 超时空方舟沙滩 DLC: 2780000）
/// - 摊牌（需拥有 Steam 超时空方舟赌场 DLC: 3193720）
/// </summary>
public sealed class LucyStarterCardSelectPatch : IPatchMethod
{
    private const string PanelName = "ChronoArkLucyStarterSelector";

    public static string PatchId => "chrono_ark_lucy_starter_card_select";
    public static string Description => "Show Lucy DLC starter draw selector on character select screen";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))
    ];

    public static void Postfix(NCharacterSelectScreen __instance, CharacterModel characterModel)
    {
        var existing = __instance.GetNodeOrNull<Control>(PanelName);
        if (characterModel is not LucyCharacter)
        {
            if (existing != null && GodotObject.IsInstanceValid(existing))
                existing.Visible = false;
            return;
        }

        if (existing != null && GodotObject.IsInstanceValid(existing))
        {
            existing.QueueFree();
        }

        var panel = BuildSelectorPanel();
        __instance.AddChild(panel);
    }

    private static PanelContainer BuildSelectorPanel()
    {
        var panel = new PanelContainer
        {
            Name = PanelName,
            AnchorLeft = 0.03f,
            AnchorRight = 0.03f,
            AnchorTop = 0.56f,
            AnchorBottom = 0.56f,
            OffsetLeft = 0f,
            OffsetRight = 385f,
            OffsetTop = 0f,
            OffsetBottom = 215f,
            ZIndex = 20
        };

        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.07f, 0.13f, 0.94f),
            BorderColor = new Color(0.32f, 0.72f, 0.92f, 0.96f),
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 8,
            CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8,
            CornerRadiusBottomRight = 8,
            ContentMarginLeft = 14,
            ContentMarginRight = 14,
            ContentMarginTop = 12,
            ContentMarginBottom = 12
        };
        panel.AddThemeStyleboxOverride("panel", style);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 8);
        panel.AddChild(vbox);

        var title = new Label
        {
            Text = "露西初始抽牌与皮肤配置"
        };
        title.AddThemeFontSizeOverride("font_size", 16);
        title.AddThemeColorOverride("font_color", new Color(0.76f, 0.94f, 1f));
        vbox.AddChild(title);

        var buttons = new Dictionary<LucyStarterDrawKind, Button>();

        static Texture2D? LoadCardThumb(LucyStarterDrawKind kind)
        {
            var file = kind switch
            {
                LucyStarterDrawKind.Snap => "LucySnap.png",
                LucyStarterDrawKind.Showdown => "LucyShowdown.png",
                _ => "LucyAccelerate.png"
            };
            var path = $"{Entry.ResPath}/images/cards/{file}";
            return GodotResourcePath.ResourceExists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
        }

        void RefreshSelectionText()
        {
            var effective = ChronoArkDlcHelper.GetEffectiveStarterDraw();
            foreach (var (kind, btn) in buttons)
            {
                var unlocked = ChronoArkDlcHelper.IsStarterUnlocked(kind);
                var marker = effective == kind ? "◆ " : "◇ ";
                btn.Text = kind switch
                {
                    LucyStarterDrawKind.Accelerate => $"{marker}加速（默认服装）",
                    LucyStarterDrawKind.Snap => unlocked ? $"{marker}咔嚓！（沙滩 DLC · 泳装皮肤）" : "🔒 咔嚓！（需超时空方舟沙滩 DLC）",
                    LucyStarterDrawKind.Showdown => unlocked ? $"{marker}摊牌（赌场 DLC · 赌场皮肤）" : "🔒 摊牌（需超时空方舟赌场 DLC）",
                    _ => kind.ToString()
                };
                btn.Disabled = !unlocked;
                btn.Modulate = effective == kind ? new Color(1f, 0.94f, 0.68f) : Colors.White;
            }
        }

        foreach (var kind in new[] { LucyStarterDrawKind.Accelerate, LucyStarterDrawKind.Snap, LucyStarterDrawKind.Showdown })
        {
            var btn = new Button
            {
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(350f, 44f),
                Icon = LoadCardThumb(kind),
                ExpandIcon = true
            };
            btn.AddThemeFontSizeOverride("font_size", 14);
            var captured = kind;
            btn.Pressed += () =>
            {
                if (!ChronoArkDlcHelper.IsStarterUnlocked(captured))
                    return;
                ChronoArkDlcHelper.SelectedStarterDraw = captured;
                RefreshSelectionText();
            };
            buttons[kind] = btn;
            vbox.AddChild(btn);
        }

        RefreshSelectionText();
        return panel;
    }
}

/// <summary>
/// 右键点击顶部遗物栏中的「露西的项链 / 露西的项链+」：
/// 在非战斗状态下或战斗结束后，打开选择调查员界面并复活一位已阵亡队员。
/// </summary>
public sealed class LucyNecklaceRightClickPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_lucy_necklace_right_click";
    public static string Description => "Allow right-clicking Lucy's Necklace outside active combat to revive a dead investigator";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NRelicInventoryHolder), nameof(NRelicInventoryHolder._Ready))
    ];

    public static void Postfix(NRelicInventoryHolder __instance)
    {
        __instance.GuiInput += @event =>
        {
            if (@event is not InputEventMouseButton mb || !mb.Pressed || mb.ButtonIndex != MouseButton.Right)
                return;

            var relic = __instance.Relic?.Model;
            if (relic is not LucyNecklaceRelicBase { Owner: { } owner })
                return;

            if (!RunManager.Instance.IsInProgress)
                return;

            // 仅在非战斗状态或战斗结束后可打开复活界面。
            if (CombatManager.Instance.IsInProgress && !CombatManager.Instance.IsOverOrEnding)
                return;

            InvestigatorSelectionOverlay.ShowRevive(owner);
        };
    }
}
