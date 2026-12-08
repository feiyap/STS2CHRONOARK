using ChronoArk.Cards.Basic;
using ChronoArk.Investigators;
using ChronoArk.Settings;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using STS2RitsuLib.Utils;

namespace ChronoArk.UI;

/// <summary>
/// 复刻《超时空方舟》三大核心选人界面：
/// 1. 涅奥开局选人界面（图 2 全屏三栏：左侧 4 列头像网格 + 中间大幅战斗立绘 + 右侧深灰信息栏与组队完成）；
/// 2. 点击「组队完成」后无缝弹出的「选择露西技能」弹窗（图 3 横幅勾选列表：加速 / 咔嚓！ / 摊牌）；
/// 3. 第 2、3 幕先古之民「INVESTIGATOR」纸质档案卡片轮播招募界面（图 4，支持 A/D 切换与 E 招募）；
/// 4. 右键「露西的项链」复活阵亡队员弹窗。
/// </summary>
public sealed partial class InvestigatorSelectionOverlay : CanvasLayer
{
    private const string OverlayNodeName = "ChronoArkInvestigatorSelectionOverlay";
    private const string UiRoot = $"{Entry.ResPath}/images/ui/char_select";
    private const string CardsRoot = $"{Entry.ResPath}/images/cards";

    // 供图 4 纸质档案轮播界面处理键盘 A/D/E 快捷键。
    private Action? _onPrevKey;
    private Action? _onNextKey;
    private Action? _onConfirmKey;

    /// <summary>
    /// 涅奥开局：图 2 全屏选人 -> 图 3 选择露西初始技能 -> 自动入队发牌。
    /// </summary>
    public static void ShowNeowPartySelect(
        Player player,
        IReadOnlyList<InvestigatorDefinition> candidates,
        int picksRequired)
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        var root = tree?.Root;
        if (root == null || candidates.Count == 0 || picksRequired <= 0)
            return;

        CloseExisting(root);

        var targetCount = Math.Min(picksRequired, candidates.Count);
        var overlay = new InvestigatorSelectionOverlay
        {
            Name = OverlayNodeName,
            Layer = 120
        };
        overlay.BuildNeowScreen(player, candidates.ToList(), targetCount);
        root.AddChild(overlay);
    }

    /// <summary>
    /// 第 2、3 幕先古之民：图 4 纸质档案轮播招募界面（最多 4 选 1）。
    /// </summary>
    public static void ShowAncientDossierRecruit(
        Player player,
        IReadOnlyList<InvestigatorDefinition> candidates)
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        var root = tree?.Root;
        if (root == null || candidates.Count == 0)
            return;

        CloseExisting(root);

        var overlay = new InvestigatorSelectionOverlay
        {
            Name = OverlayNodeName,
            Layer = 120
        };
        overlay.BuildAncientDossierScreen(player, candidates.ToList());
        root.AddChild(overlay);
    }

    /// <summary>
    /// 右键「露西的项链」：复活一名已阵亡的调查员。
    /// </summary>
    public static void ShowRevive(Player player)
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        var root = tree?.Root;
        if (root == null)
            return;

        var deadMembers = ChronoArkPartyService.GetDeadMembers(player);
        CloseExisting(root);

        var overlay = new InvestigatorSelectionOverlay
        {
            Name = OverlayNodeName,
            Layer = 120
        };
        overlay.BuildReviveUi(player, deadMembers);
        root.AddChild(overlay);
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
            return;

        switch (key.Keycode)
        {
            case Key.A or Key.Left:
                if (_onPrevKey != null)
                {
                    _onPrevKey();
                    GetViewport().SetInputAsHandled();
                }
                break;
            case Key.D or Key.Right:
                if (_onNextKey != null)
                {
                    _onNextKey();
                    GetViewport().SetInputAsHandled();
                }
                break;
            case Key.E or Key.Enter or Key.KpEnter:
                if (_onConfirmKey != null)
                {
                    _onConfirmKey();
                    GetViewport().SetInputAsHandled();
                }
                break;
        }
    }

    private static void CloseExisting(Node root)
    {
        if (root.GetNodeOrNull<Node>(OverlayNodeName) is { } existing && GodotObject.IsInstanceValid(existing))
        {
            existing.QueueFree();
        }
    }

    private static Texture2D? LoadTex(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !GodotResourcePath.ResourceExists(path))
            return null;

        return ResourceLoader.Load<Texture2D>(path);
    }

    private static StyleBoxFlat MakeStyle(Color bg, Color border, int borderW = 1, int radius = 0, int padH = 10, int padV = 10) => new()
    {
        BgColor = bg,
        BorderColor = border,
        BorderWidthLeft = borderW,
        BorderWidthRight = borderW,
        BorderWidthTop = borderW,
        BorderWidthBottom = borderW,
        CornerRadiusTopLeft = radius,
        CornerRadiusTopRight = radius,
        CornerRadiusBottomLeft = radius,
        CornerRadiusBottomRight = radius,
        ContentMarginLeft = padH,
        ContentMarginRight = padH,
        ContentMarginTop = padV,
        ContentMarginBottom = padV
    };

    // =========================================================================
    // 1. 涅奥开局选人界面（复刻图 2）+ 露西初始技能选择弹窗（复刻图 3）
    // =========================================================================
    private void BuildNeowScreen(Player player, List<InvestigatorDefinition> candidates, int targetCount)
    {
        var selected = new List<InvestigatorDefinition>();
        InvestigatorDefinition? focused = candidates.FirstOrDefault();
        InvestigatorRole? roleFilter = null;

        // 全屏直接复用原作选人星轨背景图（background #132699.png，1920×1080）
        var bgTex = LoadTex($"{UiRoot}/select_bg.png");
        if (bgTex != null)
        {
            AddChild(new TextureRect
            {
                Texture = bgTex,
                AnchorLeft = 0f,
                AnchorTop = 0f,
                AnchorRight = 1f,
                AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = Control.MouseFilterEnum.Stop
            });
        }
        else
        {
            AddChild(new ColorRect
            {
                Color = new Color(0.055f, 0.070f, 0.125f, 1f),
                AnchorLeft = 0f,
                AnchorTop = 0f,
                AnchorRight = 1f,
                AnchorBottom = 1f,
                MouseFilter = Control.MouseFilterEnum.Stop
            });
        }

        // ------------------------------------------------------------
        // 中间大幅原版选人立绘展示区（对标原作图 2：大幅放大、上缘贴顶、下缘顺延出底边）
        // ------------------------------------------------------------
        var centerArt = new TextureRect
        {
            AnchorLeft = 0.21f,
            AnchorRight = 0.84f,
            AnchorTop = -0.02f,
            AnchorBottom = 1.24f,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(centerArt);

        // ------------------------------------------------------------
        // 左侧 4 列角色头像网格区（Anchor 0.04 ~ 0.34，严格贴合原作 120×164 格框）
        // ------------------------------------------------------------
        var leftCol = new VBoxContainer
        {
            AnchorLeft = 0.04f,
            AnchorRight = 0.35f,
            AnchorTop = 0.06f,
            AnchorBottom = 0.94f
        };
        leftCol.AddThemeConstantOverride("separation", 6);
        AddChild(leftCol);

        var countLabel = new Label();
        countLabel.AddThemeFontSizeOverride("font_size", 15);
        countLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.87f, 0.94f));
        leftCol.AddChild(countLabel);

        // 顶部紧凑职业图标筛选栏（复用原作 1 All / 2 Dealer / 3 Healer / 4 Tanker 图标 + Selection bar）
        var filterBar = new HBoxContainer();
        filterBar.AddThemeConstantOverride("separation", 8);
        leftCol.AddChild(filterBar);

        var filterButtons = new Dictionary<string, (Button Btn, TextureRect Underline)>();

        var gridScroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        leftCol.AddChild(gridScroll);

        var tileGrid = new GridContainer
        {
            Columns = 4,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        tileGrid.AddThemeConstantOverride("h_separation", 6);
        tileGrid.AddThemeConstantOverride("v_separation", 6);
        gridScroll.AddChild(tileGrid);

        // ------------------------------------------------------------
        // 右侧全高深炭灰详情边栏（Anchor 0.745 ~ 1.0，严格对标图 2 右侧留白与大字号排版）
        // ------------------------------------------------------------
        var rightPanel = new PanelContainer
        {
            AnchorLeft = 0.745f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            AnchorBottom = 1f
        };
        rightPanel.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.078f, 0.082f, 0.098f, 0.96f),
            new Color(0.20f, 0.22f, 0.28f, 0.75f),
            borderW: 1, radius: 0, padH: 30, padV: 24));
        AddChild(rightPanel);

        var rightVBox = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        rightVBox.AddThemeConstantOverride("separation", 14);
        rightPanel.AddChild(rightVBox);

        // 顶部留白，使右侧角色标题落在视觉黄金区（对标图 2）
        rightVBox.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 68f) });

        // 角色职业深灰横带
        var roleBand = new PanelContainer();
        roleBand.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.16f, 0.17f, 0.22f, 0.88f),
            new Color(0.28f, 0.30f, 0.38f, 0.45f),
            borderW: 0, radius: 2, padH: 10, padV: 6));
        rightVBox.AddChild(roleBand);

        var roleHeader = new HBoxContainer();
        roleHeader.AddThemeConstantOverride("separation", 10);
        roleBand.AddChild(roleHeader);

        var roleIconRect = new TextureRect
        {
            CustomMinimumSize = new Vector2(30f, 30f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
        };
        roleHeader.AddChild(roleIconRect);

        var roleTitleLabel = new Label
        {
            VerticalAlignment = VerticalAlignment.Center
        };
        roleTitleLabel.AddThemeFontSizeOverride("font_size", 18);
        roleHeader.AddChild(roleTitleLabel);

        // 超大号角色名（对标图 2 醒目白色主标题）
        var heroNameLabel = new Label();
        heroNameLabel.AddThemeFontSizeOverride("font_size", 50);
        heroNameLabel.AddThemeColorOverride("font_color", Colors.White);
        rightVBox.AddChild(heroNameLabel);

        // PASSIVE 横条区（悬停此处弹出复刻原作风格的二级被动信息面板）
        var passiveHoverBox = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseDefaultCursorShape = Control.CursorShape.Help
        };
        var passiveNormalStyle = MakeStyle(
            new Color(0.11f, 0.12f, 0.16f, 0.55f),
            new Color(0.32f, 0.35f, 0.44f, 0.60f),
            borderW: 1, radius: 2, padH: 6, padV: 6);
        var passiveHoverStyle = MakeStyle(
            new Color(0.16f, 0.19f, 0.27f, 0.90f),
            new Color(0.76f, 0.84f, 1f, 0.96f),
            borderW: 1, radius: 2, padH: 6, padV: 6);
        passiveHoverBox.AddThemeStyleboxOverride("panel", passiveNormalStyle);
        rightVBox.AddChild(passiveHoverBox);

        var passiveRow = new HBoxContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveRow.AddThemeConstantOverride("separation", 14);
        passiveHoverBox.AddChild(passiveRow);

        var faceFrame = new PanelContainer
        {
            // 原版被动图标统一为 2:1 横幅（352×176 / 138×69），保持标准 2:1 比例不裁切图标内容。
            CustomMinimumSize = new Vector2(152f, 76f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        faceFrame.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.05f, 0.05f, 0.07f, 1f),
            new Color(0.46f, 0.48f, 0.56f, 0.92f),
            borderW: 1, radius: 0, padH: 2, padV: 2));
        passiveRow.AddChild(faceFrame);

        var passiveFaceRect = new TextureRect
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        faceFrame.AddChild(passiveFaceRect);

        var passiveMetaVBox = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveMetaVBox.AddThemeConstantOverride("separation", 4);
        passiveRow.AddChild(passiveMetaVBox);

        var passiveTag = new Label
        {
            Text = "PASSIVE",
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTag.AddThemeFontSizeOverride("font_size", 14);
        passiveTag.AddThemeColorOverride("font_color", new Color(0.64f, 0.67f, 0.74f));
        passiveMetaVBox.AddChild(passiveTag);

        var passiveNameLbl = new Label
        {
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveNameLbl.AddThemeFontSizeOverride("font_size", 26);
        passiveNameLbl.AddThemeColorOverride("font_color", Colors.White);
        passiveMetaVBox.AddChild(passiveNameLbl);

        // 右侧仅保留角色简介、最大体力与入队基础牌（被动说明改由悬停 PASSIVE 图标弹出二级信息面板展示）
        var bioLbl = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        bioLbl.AddThemeFontSizeOverride("font_size", 16);
        bioLbl.AddThemeColorOverride("font_color", new Color(0.80f, 0.83f, 0.90f));
        rightVBox.AddChild(bioLbl);

        var statBasicLbl = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        statBasicLbl.AddThemeFontSizeOverride("font_size", 15);
        statBasicLbl.AddThemeColorOverride("font_color", new Color(0.56f, 0.80f, 0.98f));
        rightVBox.AddChild(statBasicLbl);

        var basicThumbsRow = new HBoxContainer();
        basicThumbsRow.AddThemeConstantOverride("separation", 8);
        rightVBox.AddChild(basicThumbsRow);

        // 弹性留白，将底部招募区压在右下角（完全对齐图 2）
        rightVBox.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });

        // 复用原作 Table of Contents_line.png 菱形分割线
        if (LoadTex($"{UiRoot}/toc_line.png") is { } tocLineTex)
        {
            rightVBox.AddChild(new TextureRect
            {
                Texture = tocLineTex,
                CustomMinimumSize = new Vector2(0f, 12f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                Modulate = new Color(0.85f, 0.88f, 0.96f, 0.72f)
            });
        }
        else
        {
            rightVBox.AddChild(new ColorRect
            {
                Color = new Color(0.26f, 0.28f, 0.34f, 0.85f),
                CustomMinimumSize = new Vector2(0f, 1f)
            });
        }

        var recruitedHeader = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Right
        };
        recruitedHeader.AddThemeFontSizeOverride("font_size", 17);
        recruitedHeader.AddThemeColorOverride("font_color", new Color(0.86f, 0.89f, 0.96f));
        rightVBox.AddChild(recruitedHeader);

        var recruitedSlotsRow = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.End
        };
        recruitedSlotsRow.AddThemeConstantOverride("separation", 10);
        rightVBox.AddChild(recruitedSlotsRow);

        var completeBtn = new Button
        {
            Text = "组队完成",
            CustomMinimumSize = new Vector2(0f, 52f)
        };
        completeBtn.AddThemeFontSizeOverride("font_size", 19);
        completeBtn.AddThemeColorOverride("font_color", Colors.White);
        completeBtn.AddThemeColorOverride("font_disabled_color", new Color(0.46f, 0.48f, 0.54f));
        // 对标图 2：常态深炭黑配亮灰细边，悬停才柔和提亮
        completeBtn.AddThemeStyleboxOverride("normal", MakeStyle(
            new Color(0.11f, 0.12f, 0.16f, 0.98f),
            new Color(0.68f, 0.72f, 0.82f, 0.95f),
            borderW: 1, radius: 0, padH: 14, padV: 10));
        completeBtn.AddThemeStyleboxOverride("hover", MakeStyle(
            new Color(0.20f, 0.23f, 0.34f, 0.98f),
            new Color(0.78f, 0.82f, 1f, 1f),
            borderW: 1, radius: 0, padH: 14, padV: 10));
        completeBtn.AddThemeStyleboxOverride("pressed", MakeStyle(
            new Color(0.28f, 0.32f, 0.46f, 1f),
            Colors.White,
            borderW: 1, radius: 0, padH: 14, padV: 10));
        completeBtn.AddThemeStyleboxOverride("disabled", MakeStyle(
            new Color(0.08f, 0.09f, 0.11f, 0.82f),
            new Color(0.28f, 0.30f, 0.36f, 0.72f),
            borderW: 1, radius: 0, padH: 14, padV: 10));
        rightVBox.AddChild(completeBtn);

        var hintLbl = new Label
        {
            Text = "点击头像选中/取消招募 · 点击右下角队员可移出",
            HorizontalAlignment = HorizontalAlignment.Right
        };
        hintLbl.AddThemeFontSizeOverride("font_size", 13);
        hintLbl.AddThemeColorOverride("font_color", new Color(0.60f, 0.63f, 0.70f));
        rightVBox.AddChild(hintLbl);

        // ------------------------------------------------------------
        // PASSIVE 悬停二级信息面板（紧邻右侧栏左缘，还原《超时空方舟》原版被动弹窗）
        // ------------------------------------------------------------
        var passiveTooltipPanel = new PanelContainer
        {
            Visible = false,
            AnchorLeft = 0.495f,
            AnchorRight = 0.735f,
            AnchorTop = 0.21f,
            AnchorBottom = 0.21f,
            GrowVertical = Control.GrowDirection.End,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTooltipPanel.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.055f, 0.062f, 0.088f, 0.97f),
            new Color(0.68f, 0.74f, 0.88f, 0.92f),
            borderW: 2, radius: 3, padH: 18, padV: 16));
        AddChild(passiveTooltipPanel);

        var passiveTipVBox = new VBoxContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTipVBox.AddThemeConstantOverride("separation", 10);
        passiveTooltipPanel.AddChild(passiveTipVBox);

        var passiveTipHeader = new HBoxContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTipHeader.AddThemeConstantOverride("separation", 12);
        passiveTipVBox.AddChild(passiveTipHeader);

        var passiveTipFace = new TextureRect
        {
            CustomMinimumSize = new Vector2(112f, 56f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTipHeader.AddChild(passiveTipFace);

        var passiveTipTitleCol = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTipTitleCol.AddThemeConstantOverride("separation", 2);
        passiveTipHeader.AddChild(passiveTipTitleCol);

        var passiveTipTag = new Label
        {
            Text = "PASSIVE",
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTipTag.AddThemeFontSizeOverride("font_size", 12);
        passiveTipTag.AddThemeColorOverride("font_color", new Color(0.62f, 0.68f, 0.80f));
        passiveTipTitleCol.AddChild(passiveTipTag);

        var passiveTipTitleLbl = new Label
        {
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTipTitleLbl.AddThemeFontSizeOverride("font_size", 22);
        passiveTipTitleLbl.AddThemeColorOverride("font_color", new Color(0.98f, 0.92f, 0.72f));
        passiveTipTitleCol.AddChild(passiveTipTitleLbl);

        passiveTipVBox.AddChild(new ColorRect
        {
            Color = new Color(0.42f, 0.46f, 0.58f, 0.65f),
            CustomMinimumSize = new Vector2(0f, 1f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        });

        var passiveTipDescLbl = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTipDescLbl.AddThemeFontSizeOverride("font_size", 16);
        passiveTipDescLbl.AddThemeColorOverride("font_color", new Color(0.93f, 0.95f, 0.99f));
        passiveTipVBox.AddChild(passiveTipDescLbl);

        passiveHoverBox.MouseEntered += () =>
        {
            passiveHoverBox.AddThemeStyleboxOverride("panel", passiveHoverStyle);
            if (focused != null)
            {
                passiveTipFace.Texture = LoadTex(focused.PassiveIconPath)
                    ?? LoadTex(focused.FacePortraitPath)
                    ?? LoadTex(focused.PortraitPath);
                passiveTipTitleLbl.Text = focused.PassiveTitle;
                passiveTipDescLbl.Text = focused.PassiveSummary;
                passiveTooltipPanel.Visible = true;
            }
        };
        passiveHoverBox.MouseExited += () =>
        {
            passiveHoverBox.AddThemeStyleboxOverride("panel", passiveNormalStyle);
            passiveTooltipPanel.Visible = false;
        };

        // ------------------------------------------------------------
        // 角色拒绝入队对话气泡（1:1 复用《超时空方舟》原版 Speech bubble_3.png，浮于立绘头顶右侧）
        // ------------------------------------------------------------
        var refusalBubble = new Control
        {
            Visible = false,
            AnchorLeft = 0.50f,
            AnchorRight = 0.50f,
            AnchorTop = 0.055f,
            AnchorBottom = 0.055f,
            OffsetLeft = 0f,
            OffsetRight = 380f,
            OffsetTop = 0f,
            OffsetBottom = 166f,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(refusalBubble);

        var speechBubbleTex = LoadTex($"{UiRoot}/speech_bubble.png");
        if (speechBubbleTex != null)
        {
            refusalBubble.AddChild(new TextureRect
            {
                Texture = speechBubbleTex,
                AnchorLeft = 0f,
                AnchorRight = 1f,
                AnchorTop = 0f,
                AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        var refusalLineLbl = new Label
        {
            AnchorLeft = 0f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            AnchorBottom = 1f,
            OffsetLeft = 46f,
            OffsetRight = -46f,
            OffsetTop = 14f,
            OffsetBottom = -42f,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        refusalLineLbl.AddThemeFontSizeOverride("font_size", 21);
        refusalLineLbl.AddThemeColorOverride("font_color", Colors.White);
        refusalBubble.AddChild(refusalLineLbl);

        Tween? refusalTween = null;

        void ShowTwinsRefusalDialogue(InvestigatorDefinition speaker)
        {
            refusalTween?.Kill();
            // 还原《超时空方舟》官方中文本地化台词（LangSystemDB: System/CharSelect/CantTWRed / CantTWBlue）。
            refusalLineLbl.Text = string.Equals(speaker.Id, InvestigatorRegistry.HeliaId, StringComparison.OrdinalIgnoreCase)
                ? "没有赛琳娜的位置了！"
                : "还缺一个海拉的位置\n……我一个人可不行……";
            refusalBubble.Modulate = new Color(1f, 1f, 1f, 1f);
            refusalBubble.Visible = true;

            refusalTween = CreateTween();
            refusalTween.TweenInterval(2.4);
            refusalTween.TweenProperty(refusalBubble, "modulate:a", 0f, 0.45);
            refusalTween.TweenCallback(Callable.From(() => refusalBubble.Visible = false));
        }

        // 弹窗容器（点击「组队完成」时叠加显示图 3 的「选择露西技能」弹窗）
        Control? lucySkillModal = null;

        void ToggleCandidate(InvestigatorDefinition def)
        {
            var partner = !string.IsNullOrWhiteSpace(def.PartnerInvestigatorId)
                ? candidates.FirstOrDefault(c => string.Equals(c.Id, def.PartnerInvestigatorId, StringComparison.OrdinalIgnoreCase))
                : null;

            if (partner != null)
            {
                // 双子（海拉 + 赛琳娜）同选同取消；当剩余空位不足 2 个时触发原作拒绝入队对话。
                if (selected.Contains(def) || selected.Contains(partner))
                {
                    selected.Remove(def);
                    selected.Remove(partner);
                }
                else if (targetCount - selected.Count >= 2)
                {
                    // 保持固定顺序：姐姐海拉在前，妹妹赛琳娜在后。
                    if (string.Equals(def.Id, InvestigatorRegistry.HeliaId, StringComparison.OrdinalIgnoreCase))
                    {
                        selected.Add(def);
                        selected.Add(partner);
                    }
                    else
                    {
                        selected.Add(partner);
                        selected.Add(def);
                    }
                }
                else
                {
                    ShowTwinsRefusalDialogue(def);
                }
            }
            else
            {
                if (selected.Contains(def))
                {
                    selected.Remove(def);
                }
                else
                {
                    if (selected.Count < targetCount)
                    {
                        selected.Add(def);
                    }
                    else if (targetCount == 1)
                    {
                        selected.Clear();
                        selected.Add(def);
                    }
                }
            }

            RefreshNeowUi();
        }

        void RefreshNeowUi()
        {
            var visibleList = roleFilter == null
                ? candidates
                : candidates.Where(c => c.Role == roleFilter.Value).ToList();

            countLabel.Text = $"所有 ({visibleList.Count}/{candidates.Count})";

            foreach (var (key, pair) in filterButtons)
            {
                var active = (key == "ALL" && roleFilter == null)
                    || (key == "ATK" && roleFilter == InvestigatorRole.Attacker)
                    || (key == "SUP" && roleFilter == InvestigatorRole.Support)
                    || (key == "DEF" && roleFilter == InvestigatorRole.Defender);
                pair.Btn.Modulate = active ? Colors.White : new Color(0.46f, 0.50f, 0.58f);
                pair.Underline.Visible = active;
            }

            // 左侧 4 列头像网格
            foreach (var child in tileGrid.GetChildren())
                child.QueueFree();

            foreach (var def in visibleList)
            {
                var isPicked = selected.Contains(def);
                var isFocused = focused == def;
                tileGrid.AddChild(BuildNeowGridTile(def, isFocused, isPicked, () =>
                {
                    if (focused != def)
                    {
                        focused = def;
                    }
                    ToggleCandidate(def);
                }, () =>
                {
                    if (focused != def)
                    {
                        focused = def;
                        RefreshNeowUi();
                    }
                }));
            }

            // 中间大幅立绘 + 右侧详情栏
            if (focused != null)
            {
                centerArt.Texture = LoadTex(focused.AttackArtPath)
                    ?? LoadTex(focused.StandingPortraitPath)
                    ?? LoadTex(focused.PortraitPath);

                roleIconRect.Texture = LoadTex(InvestigatorRegistry.GetRoleIconPath(focused.Role));
                var focusedClearAsc = ChronoArkSettingsStore.GetHighestClearedAscension(focused.Id);
                var clearBadgeText = focusedClearAsc >= 10
                    ? "进阶 10 通关"
                    : focusedClearAsc >= 0
                        ? $"进阶 {focusedClearAsc} 通关"
                        : "调查团成员";
                roleTitleLabel.Text = $"{InvestigatorRegistry.GetRoleDisplayName(focused.Role)} / {clearBadgeText}";
                roleTitleLabel.AddThemeColorOverride("font_color", focused.Role switch
                {
                    InvestigatorRole.Attacker => new Color(0.92f, 0.45f, 0.42f),
                    InvestigatorRole.Support => new Color(0.45f, 0.88f, 0.56f),
                    _ => new Color(0.48f, 0.72f, 0.98f)
                });

                heroNameLabel.Text = focused.DisplayName;
                passiveFaceRect.Texture = LoadTex(focused.PassiveIconPath)
                    ?? LoadTex(focused.FacePortraitPath)
                    ?? LoadTex(focused.PortraitPath);
                passiveNameLbl.Text = focused.PassiveTitle;
                if (passiveTooltipPanel.Visible)
                {
                    passiveTipFace.Texture = passiveFaceRect.Texture;
                    passiveTipTitleLbl.Text = focused.PassiveTitle;
                    passiveTipDescLbl.Text = focused.PassiveSummary;
                }
                bioLbl.Text = focused.Bio;
                statBasicLbl.Text = $"最大体力：{focused.BaseMaxHp}\n入队基础牌：{InvestigatorRegistry.GetRoleStarterCardsSummary(focused.Role)}";

                foreach (var child in basicThumbsRow.GetChildren())
                    child.QueueFree();
                foreach (var cardType in InvestigatorRegistry.GetRoleStarterCards(focused.Role))
                {
                    if (LoadTex($"{CardsRoot}/{cardType.Name}.png") is { } cardTex)
                    {
                        basicThumbsRow.AddChild(new TextureRect
                        {
                            Texture = cardTex,
                            CustomMinimumSize = new Vector2(62f, 40f),
                            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
                        });
                    }
                }
            }

            // 右下角「招募人员 (X/2)」缩略槽位
            recruitedHeader.Text = $"招募人员 ({selected.Count}/{targetCount})";
            foreach (var child in recruitedSlotsRow.GetChildren())
                child.QueueFree();

            for (var i = 0; i < targetCount; i++)
            {
                var member = i < selected.Count ? selected[i] : null;
                recruitedSlotsRow.AddChild(BuildNeowRecruitedMiniSlot(member, () =>
                {
                    if (member != null)
                    {
                        selected.Remove(member);
                        if (!string.IsNullOrWhiteSpace(member.PartnerInvestigatorId))
                        {
                            selected.RemoveAll(s => string.Equals(s.Id, member.PartnerInvestigatorId, StringComparison.OrdinalIgnoreCase));
                        }
                        RefreshNeowUi();
                    }
                }));
            }

            completeBtn.Disabled = selected.Count < targetCount;
        }

        void AddFilterBtn(string key, string label, string iconPath, InvestigatorRole? role)
        {
            var itemBox = new VBoxContainer { CustomMinimumSize = new Vector2(36f, 34f) };
            itemBox.AddThemeConstantOverride("separation", 2);

            var btn = new Button
            {
                Text = string.Empty,
                TooltipText = label,
                Icon = LoadTex(iconPath),
                ExpandIcon = true,
                CustomMinimumSize = new Vector2(32f, 28f),
                Flat = true
            };
            btn.Pressed += () =>
            {
                roleFilter = role;
                RefreshNeowUi();
            };
            itemBox.AddChild(btn);

            var underline = new TextureRect
            {
                Texture = LoadTex($"{UiRoot}/selection_bar.png"),
                CustomMinimumSize = new Vector2(32f, 3f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                Visible = false
            };
            itemBox.AddChild(underline);

            filterButtons[key] = (btn, underline);
            filterBar.AddChild(itemBox);
        }

        AddFilterBtn("ALL", "全部", $"{UiRoot}/filter_all.png", null);
        AddFilterBtn("ATK", "输出", $"{UiRoot}/filter_deal.png", InvestigatorRole.Attacker);
        AddFilterBtn("SUP", "治疗", $"{UiRoot}/filter_heal.png", InvestigatorRole.Support);
        AddFilterBtn("DEF", "防御", $"{UiRoot}/filter_tank.png", InvestigatorRole.Defender);

        completeBtn.Pressed += () =>
        {
            if (selected.Count < targetCount)
                return;

            if (lucySkillModal != null && GodotObject.IsInstanceValid(lucySkillModal))
                lucySkillModal.QueueFree();

            lucySkillModal = BuildLucySkillModal(
                onCancel: () =>
                {
                    if (lucySkillModal != null && GodotObject.IsInstanceValid(lucySkillModal))
                    {
                        lucySkillModal.QueueFree();
                        lucySkillModal = null;
                    }
                },
                onConfirm: chosenSkill =>
                {
                    var chosenTeam = selected.ToList();
                    QueueFree();
                    TaskHelper.RunSafely(FinalizeNeowSelectionAsync(player, chosenTeam, chosenSkill));
                });
            AddChild(lucySkillModal);
        };

        RefreshNeowUi();
    }

    private static Control BuildNeowGridTile(
        InvestigatorDefinition def,
        bool isFocused,
        bool isPicked,
        Action onClick,
        Action onHover)
    {
        // 严格对齐原作 120×164 格框（内嵌 112×156 原版选人头像 + 3_Box-Line-Normal / 3_Choice / 3_Mouseover / 3_Check_）
        var tile = new Control
        {
            CustomMinimumSize = new Vector2(114f, 156f)
        };

        var portraitTex = LoadTex(def.CellPortraitPath)
            ?? LoadTex(def.StandingPortraitPath)
            ?? LoadTex(def.FacePortraitPath)
            ?? LoadTex(def.PortraitPath);
        if (portraitTex != null)
        {
            tile.AddChild(new TextureRect
            {
                Texture = portraitTex,
                AnchorLeft = 0f,
                AnchorRight = 1f,
                AnchorTop = 0f,
                AnchorBottom = 1f,
                OffsetLeft = 4f,
                OffsetRight = -4f,
                OffsetTop = 4f,
                OffsetBottom = -4f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                Modulate = isPicked || isFocused ? Colors.White : new Color(0.46f, 0.48f, 0.56f, 1f),
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        // 已选中时压暗叠加居中蓝白大勾（直接复用原作 3_Check_.png）
        if (isPicked)
        {
            tile.AddChild(new ColorRect
            {
                Color = new Color(0.03f, 0.05f, 0.12f, 0.50f),
                AnchorRight = 1f,
                AnchorBottom = 1f,
                OffsetLeft = 4f,
                OffsetRight = -4f,
                OffsetTop = 4f,
                OffsetBottom = -4f,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });

            if ((LoadTex($"{UiRoot}/cell_check.png") ?? LoadTex($"{UiRoot}/check_big.png")) is { } checkTex)
            {
                tile.AddChild(new TextureRect
                {
                    Texture = checkTex,
                    AnchorLeft = 0.22f,
                    AnchorRight = 0.78f,
                    AnchorTop = 0.28f,
                    AnchorBottom = 0.72f,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
        }

        // 右下角原版极简职业符号
        var miniRolePath = def.Role switch
        {
            InvestigatorRole.Attacker => $"{UiRoot}/filter_deal.png",
            InvestigatorRole.Support => $"{UiRoot}/filter_heal.png",
            _ => $"{UiRoot}/filter_tank.png"
        };
        if (LoadTex(miniRolePath) is { } roleTex)
        {
            tile.AddChild(new TextureRect
            {
                Texture = roleTex,
                AnchorLeft = 0.74f,
                AnchorRight = 0.94f,
                AnchorTop = 0.81f,
                AnchorBottom = 0.95f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Modulate = new Color(0.88f, 0.92f, 1f, 0.85f),
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        // 通关分级外框（还原《超时空方舟》原版含义）：
        // - 未通关（< 0）：无外框（图 5 下方样式）
        // - 通关进阶 0~9：原版橙色顶标框 3_Box-Line-Normal（cell_frame_normal.png）
        // - 通关进阶 10+：原版蓝色顶标框 3_Box-Line-Proficiency（cell_frame_proficiency.png，图 5 上方样式）
        var highestClearedAsc = ChronoArkSettingsStore.GetHighestClearedAscension(def.Id);
        string? clearFramePath = highestClearedAsc >= 10
            ? $"{UiRoot}/cell_frame_proficiency.png"
            : highestClearedAsc >= 0
                ? $"{UiRoot}/cell_frame_normal.png"
                : null;

        if (clearFramePath != null && LoadTex(clearFramePath) is { } clearFrameTex)
        {
            tile.AddChild(new TextureRect
            {
                Texture = clearFrameTex,
                AnchorRight = 1f,
                AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        // 选中 / 悬停高亮框（仅在已选或当前聚焦时叠加 3_Choice / 3_Mouseover）
        var stateFramePath = isPicked
            ? $"{UiRoot}/cell_frame_choice.png"
            : isFocused
                ? $"{UiRoot}/cell_frame_hover.png"
                : null;
        if (stateFramePath != null && LoadTex(stateFramePath) is { } stateFrameTex)
        {
            tile.AddChild(new TextureRect
            {
                Texture = stateFrameTex,
                AnchorRight = 1f,
                AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        var btn = new Button
        {
            Flat = true,
            AnchorRight = 1f,
            AnchorBottom = 1f
        };
        btn.Pressed += onClick;
        btn.MouseEntered += onHover;
        tile.AddChild(btn);

        return tile;
    }

    private static Control BuildNeowRecruitedMiniSlot(InvestigatorDefinition? member, Action onRemove)
    {
        // 直接复用原作 3_recruiting.png（102×142）右下角招募槽框
        var slot = new Control
        {
            CustomMinimumSize = new Vector2(96f, 134f)
        };

        if (member != null)
        {
            var tex = LoadTex(member.CellPortraitPath)
                ?? LoadTex(member.StandingPortraitPath)
                ?? LoadTex(member.FacePortraitPath)
                ?? LoadTex(member.PortraitPath);
            if (tex != null)
            {
                slot.AddChild(new TextureRect
                {
                    Texture = tex,
                    AnchorRight = 1f,
                    AnchorBottom = 1f,
                    OffsetLeft = 4f,
                    OffsetRight = -4f,
                    OffsetTop = 4f,
                    OffsetBottom = -4f,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
        }

        if ((LoadTex($"{UiRoot}/slot_recruiting.png") ?? LoadTex($"{UiRoot}/recruiting_slot.png")) is { } slotFrameTex)
        {
            slot.AddChild(new TextureRect
            {
                Texture = slotFrameTex,
                AnchorRight = 1f,
                AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                Modulate = member != null ? Colors.White : new Color(0.85f, 0.88f, 0.96f, 0.55f),
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        if (member != null)
        {
            var btn = new Button
            {
                Flat = true,
                TooltipText = $"点击移出 {member.DisplayName}",
                AnchorRight = 1f,
                AnchorBottom = 1f
            };
            btn.Pressed += onRemove;
            slot.AddChild(btn);
        }

        return slot;
    }

    // =========================================================================
    // 2. 选择露西技能弹窗（1:1 复刻原作横幅勾选列表 + 平滑渐隐过渡）
    // =========================================================================
    private static Control BuildLucySkillModal(Action onCancel, Action<LucyStarterDrawKind> onConfirm)
    {
        var chosen = ChronoArkDlcHelper.GetEffectiveStarterDraw();

        var veil = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.66f),
            AnchorLeft = 0f,
            AnchorTop = 0f,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Stop
        };

        var dialog = new PanelContainer
        {
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft = -345f,
            OffsetRight = 345f,
            OffsetTop = -242f,
            OffsetBottom = 242f
        };
        dialog.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.105f, 0.112f, 0.135f, 0.98f),
            new Color(0.46f, 0.49f, 0.58f, 0.95f),
            borderW: 1, radius: 2, padH: 36, padV: 26));
        veil.AddChild(dialog);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 12);
        dialog.AddChild(vbox);

        var title = new Label
        {
            Text = "选择露西技能",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 28);
        title.AddThemeColorOverride("font_color", Colors.White);
        vbox.AddChild(title);

        var sub = new Label
        {
            Text = "请选择要使用的露西初始技能。",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        sub.AddThemeFontSizeOverride("font_size", 14);
        sub.AddThemeColorOverride("font_color", new Color(0.74f, 0.77f, 0.84f));
        vbox.AddChild(sub);

        // 居中细分割线（不偏移）
        vbox.AddChild(new ColorRect
        {
            Color = new Color(0.38f, 0.41f, 0.50f, 0.65f),
            CustomMinimumSize = new Vector2(0f, 1f)
        });

        var listBox = new VBoxContainer();
        listBox.AddThemeConstantOverride("separation", 12);
        vbox.AddChild(listBox);

        var checkOffTex = LoadTex($"{UiRoot}/skill_check_off.png");
        var checkOnTex = LoadTex($"{UiRoot}/skill_check_on.png");
        var rows = new Dictionary<LucyStarterDrawKind, (PanelContainer Panel, TextureRect CheckIcon)>();

        // 平滑横向渐隐渐变贴图（彻底消除硬切缝）：左侧全透明展示原生 416×86 横幅图，向右平滑过渡到纯深底色
        var rowBgColor = new Color(0.075f, 0.080f, 0.102f, 1f);
        var fadeGradient = new Gradient();
        fadeGradient.SetColor(0, new Color(rowBgColor.R, rowBgColor.G, rowBgColor.B, 0f));
        fadeGradient.SetColor(1, rowBgColor);
        fadeGradient.AddPoint(0.24f, new Color(rowBgColor.R, rowBgColor.G, rowBgColor.B, 0f));
        fadeGradient.AddPoint(0.46f, rowBgColor);
        var fadeTex = new GradientTexture2D
        {
            Gradient = fadeGradient,
            Fill = GradientTexture2D.FillEnum.Linear,
            FillFrom = new Vector2(0f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Width = 256,
            Height = 4
        };

        void RefreshChecks()
        {
            foreach (var (kind, ui) in rows)
            {
                var isSelected = kind == chosen;
                var unlocked = ChronoArkDlcHelper.IsStarterUnlocked(kind);
                ui.Panel.AddThemeStyleboxOverride("panel", MakeStyle(
                    rowBgColor,
                    isSelected ? new Color(0.64f, 0.72f, 1f, 1f) : new Color(0.34f, 0.37f, 0.45f, 0.90f),
                    borderW: isSelected ? 2 : 1, radius: 1, padH: 2, padV: 2));
                ui.CheckIcon.Texture = isSelected ? (checkOnTex ?? checkOffTex) : checkOffTex;
                ui.Panel.Modulate = unlocked ? Colors.White : new Color(0.58f, 0.60f, 0.66f, 0.90f);
            }
        }

        // 右侧悬浮原版卡牌预览容器 + 左侧关键词词条栏（悬停技能横幅时同步展示卡面与关键词，复刻原版事件预览）
        Control? cardPreviewHolder = null;
        NCard? previewCardNode = null;
        try
        {
#pragma warning disable RITSU013
            var tipScene = PreloadManager.Cache.GetScene("res://scenes/ui/card_hover_tip.tscn");
#pragma warning restore RITSU013
            if (tipScene != null)
            {
                cardPreviewHolder = tipScene.Instantiate<Control>(PackedScene.GenEditState.Disabled);
                cardPreviewHolder.AnchorLeft = 0.5f;
                cardPreviewHolder.AnchorRight = 0.5f;
                cardPreviewHolder.AnchorTop = 0.5f;
                cardPreviewHolder.AnchorBottom = 0.5f;
                cardPreviewHolder.OffsetLeft = 364f;
                cardPreviewHolder.OffsetTop = -176f;
                cardPreviewHolder.MouseFilter = Control.MouseFilterEnum.Ignore;
                cardPreviewHolder.Visible = false;
                veil.AddChild(cardPreviewHolder);
                previewCardNode = cardPreviewHolder.GetNodeOrNull<NCard>("%Card");
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"BuildLucySkillModal 初始化卡牌悬停预览失败: {ex.Message}");
        }

        var keywordTipsVBox = new VBoxContainer
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft = -695f,
            OffsetRight = -365f,
            OffsetTop = -176f,
            GrowVertical = Control.GrowDirection.End,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        keywordTipsVBox.AddThemeConstantOverride("separation", 10);
        veil.AddChild(keywordTipsVBox);

        void ShowCardPreview(CardModel? model)
        {
            if (cardPreviewHolder == null || previewCardNode == null || model == null)
                return;

            previewCardNode.Model = model;
            previewCardNode.UpdateVisuals(PileType.Deck, CardPreviewMode.Normal);
            cardPreviewHolder.Visible = true;

            foreach (var child in keywordTipsVBox.GetChildren())
                child.QueueFree();

            var tips = model.HoverTips.OfType<HoverTip>().ToList();
            PackedScene? nativeTipScene = null;
            try
            {
#pragma warning disable RITSU013
                nativeTipScene = PreloadManager.Cache.GetScene("res://scenes/ui/hover_tip.tscn");
#pragma warning restore RITSU013
            }
            catch
            {
                nativeTipScene = null;
            }

            foreach (var tip in tips)
            {
                if (nativeTipScene != null)
                {
                    var nativeTip = nativeTipScene.Instantiate<Control>(PackedScene.GenEditState.Disabled);
                    nativeTip.MouseFilter = Control.MouseFilterEnum.Ignore;
                    keywordTipsVBox.AddChild(nativeTip);

                    if (nativeTip.GetNodeOrNull<MegaLabel>("%Title") is { } titleNode)
                    {
                        if (string.IsNullOrWhiteSpace(tip.Title))
                        {
                            titleNode.Visible = false;
                        }
                        else
                        {
                            titleNode.SetTextAutoSize(tip.Title);
                        }
                    }

                    if (nativeTip.GetNodeOrNull<MegaRichTextLabel>("%Description") is { } descNode)
                    {
                        descNode.Text = tip.Description;
                        descNode.AutowrapMode = tip.ShouldOverrideTextOverflow
                            ? TextServer.AutowrapMode.Off
                            : TextServer.AutowrapMode.WordSmart;
                    }

                    if (nativeTip.GetNodeOrNull<TextureRect>("%Icon") is { } iconNode)
                    {
                        iconNode.Texture = tip.Icon;
                    }

                    nativeTip.ResetSize();
                    continue;
                }

                var tipCard = new PanelContainer
                {
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                tipCard.AddThemeStyleboxOverride("panel", MakeStyle(
                    new Color(0.09f, 0.115f, 0.155f, 0.96f),
                    new Color(0.42f, 0.50f, 0.62f, 0.92f),
                    borderW: 2, radius: 4, padH: 14, padV: 10));

                var tipVBox = new VBoxContainer
                {
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                tipVBox.AddThemeConstantOverride("separation", 4);
                tipCard.AddChild(tipVBox);

                if (!string.IsNullOrWhiteSpace(tip.Title))
                {
                    var tipTitle = new Label
                    {
                        Text = tip.Title,
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    };
                    tipTitle.AddThemeFontSizeOverride("font_size", 18);
                    tipTitle.AddThemeColorOverride("font_color", new Color(0.98f, 0.85f, 0.42f));
                    tipVBox.AddChild(tipTitle);
                }

                var tipDesc = new MegaRichTextLabel
                {
                    AutoSizeEnabled = false,
                    BbcodeEnabled = true,
                    FitContent = true,
                    ScrollActive = false,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                tipDesc.AddThemeFontSizeOverride("normal_font_size", 15);
                tipDesc.AddThemeColorOverride("default_color", new Color(0.92f, 0.94f, 0.98f));
                tipVBox.AddChild(tipDesc);
                tipDesc.InstallEffectsIfNeeded();
                tipDesc.Text = tip.Description;

                keywordTipsVBox.AddChild(tipCard);
            }

            keywordTipsVBox.Visible = tips.Count > 0;
        }

        void HideCardPreview()
        {
            if (cardPreviewHolder != null)
            {
                cardPreviewHolder.Visible = false;
            }
            keywordTipsVBox.Visible = false;
        }

        var skillSpecs = new (LucyStarterDrawKind Kind, string Name, string BannerFile, string FallbackCardFile, Func<CardModel> CardResolver)[]
        {
            (LucyStarterDrawKind.Accelerate, "加速", "lucy_skill_accelerate.png", "LucyAccelerate.png", () => ModelDb.Card<LucyAccelerate>()),
            (LucyStarterDrawKind.Snap, "咔嚓！", "lucy_skill_snap.png", "LucySnap.png", () => ModelDb.Card<LucySnap>()),
            (LucyStarterDrawKind.Showdown, "摊牌", "lucy_skill_showdown.png", "LucyShowdown.png", () => ModelDb.Card<LucyShowdown>())
        };

        foreach (var spec in skillSpecs)
        {
            var unlocked = ChronoArkDlcHelper.IsStarterUnlocked(spec.Kind);
            var rowPanel = new PanelContainer
            {
                CustomMinimumSize = new Vector2(0f, 70f)
            };

            var rowStack = new Control
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                ClipContents = true
            };
            rowPanel.AddChild(rowStack);

            // 左侧原生 416×86 横幅技能图（完整构图不裁脸）
            var bannerTex = LoadTex($"{UiRoot}/{spec.BannerFile}") ?? LoadTex($"{CardsRoot}/{spec.FallbackCardFile}");
            if (bannerTex != null)
            {
                rowStack.AddChild(new TextureRect
                {
                    Texture = bannerTex,
                    AnchorLeft = 0f,
                    AnchorRight = 0.50f,
                    AnchorTop = 0f,
                    AnchorBottom = 1f,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }

            // 全宽平滑渐变遮罩（0~24% 透明展示横幅，24%~46% 柔和渐隐融入右半底色，46%~100% 纯净深底承托标题）
            rowStack.AddChild(new TextureRect
            {
                Texture = fadeTex,
                AnchorLeft = 0f,
                AnchorRight = 1f,
                AnchorTop = 0f,
                AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });

            var hbox = new HBoxContainer
            {
                AnchorLeft = 0.44f,
                AnchorRight = 0.97f,
                AnchorTop = 0f,
                AnchorBottom = 1f,
                Alignment = BoxContainer.AlignmentMode.End,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            hbox.AddThemeConstantOverride("separation", 18);
            rowStack.AddChild(hbox);

            var nameLbl = new Label
            {
                Text = unlocked ? spec.Name : $"{spec.Name}（未解锁）",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            nameLbl.AddThemeFontSizeOverride("font_size", 24);
            nameLbl.AddThemeColorOverride("font_color", Colors.White);
            hbox.AddChild(nameLbl);

            var checkWrap = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            hbox.AddChild(checkWrap);

            // 直接复用原作 Check_Normal.png / Check_Click.png 复选框素材
            var checkIcon = new TextureRect
            {
                Texture = checkOffTex,
                CustomMinimumSize = new Vector2(36f, 36f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            checkWrap.AddChild(checkIcon);

            var clickBtn = new Button
            {
                Flat = true,
                AnchorRight = 1f,
                AnchorBottom = 1f
            };
            var captured = spec.Kind;
            var cardResolver = spec.CardResolver;
            clickBtn.Pressed += () =>
            {
                if (!ChronoArkDlcHelper.IsStarterUnlocked(captured))
                    return;
                chosen = captured;
                RefreshChecks();
            };
            clickBtn.MouseEntered += () => ShowCardPreview(cardResolver());
            clickBtn.MouseExited += HideCardPreview;
            rowStack.AddChild(clickBtn);

            rows[spec.Kind] = (rowPanel, checkIcon);
            listBox.AddChild(rowPanel);
        }

        vbox.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });

        var btnRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        btnRow.AddThemeConstantOverride("separation", 18);
        vbox.AddChild(btnRow);

        var backBtn = new Button
        {
            Text = "返回重选",
            CustomMinimumSize = new Vector2(144f, 42f)
        };
        backBtn.AddThemeFontSizeOverride("font_size", 15);
        backBtn.AddThemeColorOverride("font_color", new Color(0.84f, 0.87f, 0.94f));
        backBtn.AddThemeStyleboxOverride("normal", MakeStyle(
            new Color(0.11f, 0.12f, 0.16f, 0.98f),
            new Color(0.42f, 0.45f, 0.54f, 0.90f),
            borderW: 1, radius: 0, padH: 14, padV: 6));
        backBtn.AddThemeStyleboxOverride("hover", MakeStyle(
            new Color(0.18f, 0.20f, 0.27f, 0.98f),
            new Color(0.68f, 0.72f, 0.84f, 1f),
            borderW: 1, radius: 0, padH: 14, padV: 6));
        backBtn.Pressed += onCancel;
        btnRow.AddChild(backBtn);

        var okBtn = new Button
        {
            Text = "确认",
            CustomMinimumSize = new Vector2(180f, 42f)
        };
        okBtn.AddThemeFontSizeOverride("font_size", 16);
        okBtn.AddThemeColorOverride("font_color", Colors.White);
        okBtn.AddThemeStyleboxOverride("normal", MakeStyle(
            new Color(0.16f, 0.18f, 0.25f, 1f),
            new Color(0.72f, 0.76f, 0.92f, 1f),
            borderW: 1, radius: 0, padH: 14, padV: 6));
        okBtn.AddThemeStyleboxOverride("hover", MakeStyle(
            new Color(0.23f, 0.27f, 0.39f, 1f),
            Colors.White,
            borderW: 1, radius: 0, padH: 14, padV: 6));
        okBtn.Pressed += () => onConfirm(chosen);
        btnRow.AddChild(okBtn);

        RefreshChecks();
        return veil;
    }

    private static async Task FinalizeNeowSelectionAsync(
        Player player,
        List<InvestigatorDefinition> team,
        LucyStarterDrawKind chosenSkill)
    {
        ChronoArkDlcHelper.SelectedStarterDraw = chosenSkill;

        foreach (var def in team)
        {
            await ChronoArkPartyService.RecruitAsync(player, def.Id);
        }

        await ChronoArkPartyService.GrantLucyStarterDrawAsync(player, chosenSkill);
    }

    // =========================================================================
    // 3. 第 2、3 幕先古之民纸质档案卡片轮播招募界面（复刻图 4）
    // =========================================================================
    private void BuildAncientDossierScreen(Player player, List<InvestigatorDefinition> candidates)
    {
        var currentIndex = 0;

        var backdrop = new ColorRect
        {
            Color = new Color(0.02f, 0.03f, 0.05f, 0.76f),
            AnchorLeft = 0f,
            AnchorTop = 0f,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        AddChild(backdrop);

        // 中央轮播舞台
        var stage = new Control
        {
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.44f,
            AnchorBottom = 0.44f,
            OffsetLeft = -620f,
            OffsetRight = 620f,
            OffsetTop = -310f,
            OffsetBottom = 310f
        };
        AddChild(stage);

        var cardsLayer = new Control
        {
            AnchorRight = 1f,
            AnchorBottom = 1f
        };
        stage.AddChild(cardsLayer);

        // 左右切换大箭头（对应图 4 两侧 `<` `>`）
        var prevBtn = new Button
        {
            Text = "‹",
            Flat = true,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft = -360f,
            OffsetRight = -290f,
            OffsetTop = -50f,
            OffsetBottom = 50f,
            Visible = candidates.Count > 1
        };
        prevBtn.AddThemeFontSizeOverride("font_size", 68);
        prevBtn.AddThemeColorOverride("font_color", Colors.White);
        stage.AddChild(prevBtn);

        var nextBtn = new Button
        {
            Text = "›",
            Flat = true,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft = 290f,
            OffsetRight = 360f,
            OffsetTop = -50f,
            OffsetBottom = 50f,
            Visible = candidates.Count > 1
        };
        nextBtn.AddThemeFontSizeOverride("font_size", 68);
        nextBtn.AddThemeColorOverride("font_color", Colors.White);
        stage.AddChild(nextBtn);

        // 底部当前小队栏 + 操作按钮（对应图 4 底部）
        var bottomBar = new PanelContainer
        {
            AnchorLeft = 0f,
            AnchorRight = 1f,
            AnchorTop = 1f,
            AnchorBottom = 1f,
            OffsetTop = -92f,
            OffsetBottom = 0f
        };
        bottomBar.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.03f, 0.035f, 0.05f, 0.94f),
            new Color(0.22f, 0.24f, 0.30f, 0.7f),
            borderW: 1, radius: 0, padH: 26, padV: 10));
        AddChild(bottomBar);

        var bottomRow = new HBoxContainer();
        bottomRow.AddThemeConstantOverride("separation", 14);
        bottomBar.AddChild(bottomRow);

        var partyStrip = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        partyStrip.AddThemeConstantOverride("separation", 10);
        bottomRow.AddChild(partyStrip);

        // 展示当前已入队队员卡片
        var currentParty = ChronoArkPartyService.GetPartyData(player)?.Members ?? [];
        foreach (var m in currentParty)
        {
            var mDef = InvestigatorRegistry.GetById(m.Id);
            if (mDef != null)
            {
                partyStrip.AddChild(BuildDossierPartyThumb(mDef, m));
            }
        }

        var controlsBox = new HBoxContainer();
        controlsBox.AddThemeConstantOverride("separation", 12);
        bottomRow.AddChild(controlsBox);

        var switchHint = new Label
        {
            Text = candidates.Count > 1 ? "[A][D] 更改角色" : "可选候选调查员",
            VerticalAlignment = VerticalAlignment.Center
        };
        switchHint.AddThemeFontSizeOverride("font_size", 15);
        switchHint.AddThemeColorOverride("font_color", new Color(0.76f, 0.80f, 0.88f));
        controlsBox.AddChild(switchHint);

        var recruitBtn = new Button
        {
            Text = "[E] 招募该调查员",
            CustomMinimumSize = new Vector2(180f, 48f)
        };
        recruitBtn.AddThemeFontSizeOverride("font_size", 17);
        recruitBtn.AddThemeStyleboxOverride("normal", MakeStyle(
            new Color(0.16f, 0.18f, 0.28f, 1f),
            new Color(0.62f, 0.68f, 0.96f, 1f),
            borderW: 2, radius: 3, padH: 14, padV: 6));
        controlsBox.AddChild(recruitBtn);

        void ConfirmRecruit()
        {
            var chosen = candidates[currentIndex];
            QueueFree();
            TaskHelper.RunSafely(ChronoArkPartyService.RecruitAsync(player, chosen.Id));
        }

        void RefreshCarousel()
        {
            foreach (var child in cardsLayer.GetChildren())
                child.QueueFree();

            var count = candidates.Count;
            if (count > 1)
            {
                var leftIdx = (currentIndex - 1 + count) % count;
                var leftCard = BuildInvestigatorDossierCard(candidates[leftIdx], isCenter: false, () =>
                {
                    currentIndex = leftIdx;
                    RefreshCarousel();
                });
                leftCard.Position = new Vector2(620f - 280f - 335f, 36f);
                leftCard.RotationDegrees = -3.5f;
                leftCard.Scale = new Vector2(0.86f, 0.86f);
                leftCard.Modulate = new Color(0.46f, 0.48f, 0.54f, 0.82f);
                cardsLayer.AddChild(leftCard);

                if (count > 2)
                {
                    var rightIdx = (currentIndex + 1) % count;
                    var rightCard = BuildInvestigatorDossierCard(candidates[rightIdx], isCenter: false, () =>
                    {
                        currentIndex = rightIdx;
                        RefreshCarousel();
                    });
                    rightCard.Position = new Vector2(620f - 280f + 395f, 22f);
                    rightCard.RotationDegrees = 3.5f;
                    rightCard.Scale = new Vector2(0.86f, 0.86f);
                    rightCard.Modulate = new Color(0.46f, 0.48f, 0.54f, 0.82f);
                    cardsLayer.AddChild(rightCard);
                }
            }

            var centerCard = BuildInvestigatorDossierCard(candidates[currentIndex], isCenter: true, ConfirmRecruit);
            centerCard.Position = new Vector2(620f - 280f, 10f);
            cardsLayer.AddChild(centerCard);
        }

        prevBtn.Pressed += () =>
        {
            currentIndex = (currentIndex - 1 + candidates.Count) % candidates.Count;
            RefreshCarousel();
        };
        nextBtn.Pressed += () =>
        {
            currentIndex = (currentIndex + 1) % candidates.Count;
            RefreshCarousel();
        };
        recruitBtn.Pressed += ConfirmRecruit;

        _onPrevKey = () =>
        {
            if (candidates.Count <= 1) return;
            currentIndex = (currentIndex - 1 + candidates.Count) % candidates.Count;
            RefreshCarousel();
        };
        _onNextKey = () =>
        {
            if (candidates.Count <= 1) return;
            currentIndex = (currentIndex + 1) % candidates.Count;
            RefreshCarousel();
        };
        _onConfirmKey = ConfirmRecruit;

        RefreshCarousel();
    }

    private static Control BuildInvestigatorDossierCard(InvestigatorDefinition def, bool isCenter, Action onClick)
    {
        var card = new Control
        {
            Size = new Vector2(560f, 595f),
            CustomMinimumSize = new Vector2(560f, 595f)
        };

        // 原作纸质档案背景（Paper_.png）+ 紫蓝顶部装饰条
        var bgTex = LoadTex($"{UiRoot}/paper_bg.png");
        if (bgTex != null)
        {
            card.AddChild(new TextureRect
            {
                Texture = bgTex,
                AnchorRight = 1f,
                AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }
        else
        {
            card.AddChild(new ColorRect
            {
                Color = new Color(0.58f, 0.60f, 0.56f, 1f),
                AnchorRight = 1f,
                AnchorBottom = 1f,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        // 顶部紫蓝条（复刻图 4 纸卡顶部蓝紫饰条）
        card.AddChild(new ColorRect
        {
            Color = new Color(0.45f, 0.46f, 0.78f, 0.96f),
            AnchorLeft = 0f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            OffsetBottom = 10f,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });

        // 左上角 INVESTIGATOR 标题
        var headerLbl = new Label
        {
            Text = "INVESTIGATOR",
            Position = new Vector2(22f, 16f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        headerLbl.AddThemeFontSizeOverride("font_size", 22);
        headerLbl.AddThemeColorOverride("font_color", new Color(0.18f, 0.20f, 0.24f));
        card.AddChild(headerLbl);

        // 左侧拍立得相框立绘（使用 Paper_Pic.png 纹理衬底）
        var photoFrame = new PanelContainer
        {
            Position = new Vector2(20f, 48f),
            Size = new Vector2(252f, 444f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        photoFrame.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.92f, 0.93f, 0.94f, 0.98f),
            new Color(0.70f, 0.72f, 0.76f, 1f),
            borderW: 2, radius: 0, padH: 8, padV: 8));
        card.AddChild(photoFrame);

        var photoVBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        photoVBox.AddThemeConstantOverride("separation", 6);
        photoFrame.AddChild(photoVBox);

        var portraitTex = LoadTex(def.AttackArtPath) ?? LoadTex(def.StandingPortraitPath) ?? LoadTex(def.PortraitPath);
        if (portraitTex != null)
        {
            photoVBox.AddChild(new TextureRect
            {
                Texture = portraitTex,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        var barcodeLbl = new Label
        {
            Text = "|||| || ||| |||| ||| || ||||",
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        barcodeLbl.AddThemeFontSizeOverride("font_size", 11);
        barcodeLbl.AddThemeColorOverride("font_color", new Color(0.45f, 0.46f, 0.50f));
        photoVBox.AddChild(barcodeLbl);

        // 右侧编号档案区（01 NAME / 02 POSITION / 03 PASSIVE + 简介）
        var infoVBox = new VBoxContainer
        {
            Position = new Vector2(288f, 48f),
            Size = new Vector2(252f, 444f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        infoVBox.AddThemeConstantOverride("separation", 6);
        card.AddChild(infoVBox);

        void AddSectionTag(string text)
        {
            var tag = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
            tag.AddThemeFontSizeOverride("font_size", 11);
            tag.AddThemeColorOverride("font_color", new Color(0.24f, 0.26f, 0.30f));
            infoVBox.AddChild(tag);
        }

        AddSectionTag("01  NAME");
        var nameLbl = new Label
        {
            Text = def.DisplayName,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        nameLbl.AddThemeFontSizeOverride("font_size", 28);
        nameLbl.AddThemeColorOverride("font_color", new Color(0.10f, 0.12f, 0.16f));
        infoVBox.AddChild(nameLbl);

        AddSectionTag("02  POSITION");
        var posRow = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        posRow.AddThemeConstantOverride("separation", 8);
        infoVBox.AddChild(posRow);

        if (LoadTex(InvestigatorRegistry.GetRoleIconPath(def.Role)) is { } roleTex)
        {
            posRow.AddChild(new TextureRect
            {
                Texture = roleTex,
                CustomMinimumSize = new Vector2(36f, 36f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }

        var roleLbl = new Label
        {
            Text = $"{InvestigatorRegistry.GetRoleDisplayName(def.Role)}  (HP {def.BaseMaxHp})",
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        roleLbl.AddThemeFontSizeOverride("font_size", 15);
        roleLbl.AddThemeColorOverride("font_color", new Color(0.14f, 0.16f, 0.20f));
        posRow.AddChild(roleLbl);

        AddSectionTag("03  PASSIVE");
        var passiveTitleLbl = new Label
        {
            Text = $"【{def.PassiveTitle}】",
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveTitleLbl.AddThemeFontSizeOverride("font_size", 15);
        passiveTitleLbl.AddThemeColorOverride("font_color", new Color(0.14f, 0.14f, 0.22f));
        infoVBox.AddChild(passiveTitleLbl);

        var passiveDesc = new Label
        {
            Text = def.PassiveSummary,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        passiveDesc.AddThemeFontSizeOverride("font_size", 13);
        passiveDesc.AddThemeColorOverride("font_color", new Color(0.14f, 0.16f, 0.20f));
        infoVBox.AddChild(passiveDesc);

        infoVBox.AddChild(new ColorRect
        {
            Color = new Color(0.28f, 0.30f, 0.34f, 0.55f),
            CustomMinimumSize = new Vector2(0f, 1f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        });

        var bioLbl = new Label
        {
            Text = $"{def.Bio}\n\n入队基础牌：{InvestigatorRegistry.GetRoleStarterCardsSummary(def.Role)}",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        bioLbl.AddThemeFontSizeOverride("font_size", 12);
        bioLbl.AddThemeColorOverride("font_color", new Color(0.18f, 0.20f, 0.24f));
        infoVBox.AddChild(bioLbl);

        // 底部深色经典台词横条（复刻图 4 卡片底部的深灰横幅）
        var quoteBand = new ColorRect
        {
            Color = new Color(0.11f, 0.12f, 0.15f, 0.88f),
            Position = new Vector2(20f, 514f),
            Size = new Vector2(520f, 52f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        card.AddChild(quoteBand);

        var quoteLbl = new Label
        {
            Text = def.CampQuote,
            Position = new Vector2(28f, 514f),
            Size = new Vector2(504f, 52f),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        quoteLbl.AddThemeFontSizeOverride("font_size", 15);
        quoteLbl.AddThemeColorOverride("font_color", new Color(0.92f, 0.94f, 0.98f));
        card.AddChild(quoteLbl);

        // 点击整张卡：非居中卡切过去，居中卡点击可确认招募
        var clickBtn = new Button
        {
            Flat = true,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            TooltipText = isCenter ? $"点击或按 [E] 招募 {def.DisplayName}" : $"切换到 {def.DisplayName}"
        };
        clickBtn.Pressed += onClick;
        card.AddChild(clickBtn);

        return card;
    }

    private static Control BuildDossierPartyThumb(InvestigatorDefinition def, InvestigatorRuntimeState state)
    {
        var panel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(182f, 66f)
        };
        panel.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.08f, 0.09f, 0.13f, 0.96f),
            new Color(0.48f, 0.45f, 0.85f, 0.95f),
            borderW: 1, radius: 0, padH: 6, padV: 4));

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        panel.AddChild(row);

        var tex = LoadTex(def.FacePortraitPath) ?? LoadTex(def.PortraitPath);
        if (tex != null)
        {
            row.AddChild(new TextureRect
            {
                Texture = tex,
                CustomMinimumSize = new Vector2(76f, 54f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
            });
        }

        var info = new Label
        {
            Text = $"HP {state.CurrentHp}/{state.MaxHp}\n{def.DisplayName}",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center
        };
        info.AddThemeFontSizeOverride("font_size", 13);
        info.AddThemeColorOverride("font_color", Colors.White);
        row.AddChild(info);

        return panel;
    }

    // =========================================================================
    // 4. 右键「露西的项链」复活弹窗
    // =========================================================================
    private void BuildReviveUi(Player player, IReadOnlyList<InvestigatorRuntimeState> deadMembers)
    {
        var backdrop = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.72f),
            AnchorLeft = 0f,
            AnchorTop = 0f,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        AddChild(backdrop);

        var panel = new PanelContainer
        {
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft = -290f,
            OffsetRight = 290f,
            OffsetTop = -210f,
            OffsetBottom = 210f
        };
        panel.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.08f, 0.09f, 0.13f, 0.97f),
            new Color(0.45f, 0.52f, 0.82f, 0.95f),
            borderW: 2, radius: 4, padH: 18, padV: 18));
        AddChild(panel);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 12);
        panel.AddChild(vbox);

        var header = new Label
        {
            Text = "露西的项链 — 选择一名已阵亡的调查员复活",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        header.AddThemeFontSizeOverride("font_size", 20);
        header.AddThemeColorOverride("font_color", new Color(0.84f, 0.92f, 1f));
        vbox.AddChild(header);

        if (deadMembers.Count == 0)
        {
            var msg = new Label
            {
                Text = "当前没有已阵亡的调查队员。",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            msg.AddThemeFontSizeOverride("font_size", 16);
            vbox.AddChild(msg);
        }
        else
        {
            foreach (var member in deadMembers)
            {
                var def = InvestigatorRegistry.GetById(member.Id);
                var displayName = def?.DisplayName ?? member.Id;
                var btn = new Button
                {
                    Text = $"复活 {displayName}（恢复 50% 生命，共 {Math.Max(1, (int)Math.Ceiling(member.MaxHp * 0.5m))}/{member.MaxHp}）",
                    CustomMinimumSize = new Vector2(480f, 56f),
                    Icon = LoadTex(def?.PortraitPath),
                    ExpandIcon = true
                };
                btn.Pressed += () =>
                {
                    ChronoArkPartyService.ReviveSingleDead(player, member.Id, 0.5m);
                    QueueFree();
                };
                vbox.AddChild(btn);
            }
        }

        var cancelBtn = new Button
        {
            Text = "关闭",
            CustomMinimumSize = new Vector2(180f, 44f)
        };
        cancelBtn.Pressed += QueueFree;
        vbox.AddChild(cancelBtn);
    }
}
