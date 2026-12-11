using ChronoArk.Investigators;
using ChronoArk.Settings;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Utils;

namespace ChronoArk.UI;

/// <summary>
/// 调查员状态查看界面：
/// 支持点击左上角露西头像或在非战斗中按下可配置快捷键（默认 Tab）唤出/关闭，
/// 直观展示全体调查员的当前血量、体力极限、濒死/阵亡状态、嘲讽权重、被动能力与归属牌组统计。
/// </summary>
public sealed partial class InvestigatorStatusOverlay : CanvasLayer
{
    public const string OverlayNodeName = "ChronoArkInvestigatorStatusOverlay";
    private const string SelectionOverlayNodeName = "ChronoArkInvestigatorSelectionOverlay";
    private const string UiRoot = $"{Entry.ResPath}/images/ui/char_select";

    public static bool IsOpen
    {
        get
        {
            if (Engine.GetMainLoop() is not SceneTree { Root: { } root })
                return false;

            var node = root.GetNodeOrNull<Node>(OverlayNodeName);
            return node != null && GodotObject.IsInstanceValid(node);
        }
    }

    public static bool IsSelectionOverlayOpen()
    {
        if (Engine.GetMainLoop() is not SceneTree { Root: { } root })
            return false;

        var node = root.GetNodeOrNull<Node>(SelectionOverlayNodeName);
        return node != null && GodotObject.IsInstanceValid(node);
    }

    public static void Toggle(Player player)
    {
        if (IsOpen)
        {
            Close();
            return;
        }

        ShowFor(player);
    }

    public static void ShowFor(Player player)
    {
        if (Engine.GetMainLoop() is not SceneTree { Root: { } root })
            return;

        CloseExisting(root);

        var overlay = new InvestigatorStatusOverlay
        {
            Name = OverlayNodeName,
            Layer = 120
        };
        overlay.BuildUi(player);
        root.AddChild(overlay);
    }

    public static void Close()
    {
        if (Engine.GetMainLoop() is not SceneTree { Root: { } root })
            return;

        CloseExisting(root);
    }

    private static void CloseExisting(Node root)
    {
        if (root.GetNodeOrNull<Node>(OverlayNodeName) is { } existing && GodotObject.IsInstanceValid(existing))
        {
            existing.QueueFree();
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true } keyEvent || keyEvent.IsEcho())
            return;

        if (keyEvent.Keycode == Key.Escape || ChronoArkPartyHotkeyController.MatchesKeyEvent(keyEvent))
        {
            ChronoArkPartyHotkeyController.MarkHandledThisFrame();
            GetViewport()?.SetInputAsHandled();
            QueueFree();
        }
    }

    private void BuildUi(Player player)
    {
        var party = ChronoArkPartyService.GetPartyData(player);
        var members = party?.Members ?? [];
        var inActiveCombat = CombatManager.Instance.IsInProgress && !CombatManager.Instance.IsOverOrEnding;
        var hotkeyLabel = ChronoArkPartyHotkeyController.GetDisplayBinding();

        // 1. 全屏半透明遮罩（点击空白区域关闭界面）
        var backdrop = new ColorRect
        {
            Color = new Color(0.02f, 0.03f, 0.06f, 0.78f),
            AnchorLeft = 0f,
            AnchorTop = 0f,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        backdrop.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                QueueFree();
            }
        };
        AddChild(backdrop);

        // 2. 居中主面板
        var mainPanel = new PanelContainer
        {
            AnchorLeft = 0.07f,
            AnchorRight = 0.93f,
            AnchorTop = 0.08f,
            AnchorBottom = 0.92f,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        mainPanel.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.055f, 0.068f, 0.105f, 0.97f),
            new Color(0.32f, 0.64f, 0.88f, 0.92f),
            borderW: 2,
            radius: 8,
            padH: 24,
            padV: 20));
        AddChild(mainPanel);

        var rootVBox = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        rootVBox.AddThemeConstantOverride("separation", 14);
        mainPanel.AddChild(rootVBox);

        // 3. 顶部标题栏
        var headerRow = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        headerRow.AddThemeConstantOverride("separation", 14);
        rootVBox.AddChild(headerRow);

        var titleLbl = new Label
        {
            Text = "调查团状态",
            VerticalAlignment = VerticalAlignment.Center
        };
        titleLbl.AddThemeFontSizeOverride("font_size", 28);
        titleLbl.AddThemeColorOverride("font_color", new Color(0.84f, 0.95f, 1f));
        headerRow.AddChild(titleLbl);

        var aliveCount = members.Count(m => !m.IsDead);
        var summaryBadge = MakeBadge(
            members.Count > 0 ? $"存活 {aliveCount} / {members.Count}" : "尚未招募队员",
            new Color(0.11f, 0.19f, 0.28f, 0.95f),
            new Color(0.36f, 0.72f, 0.92f, 0.85f),
            new Color(0.82f, 0.95f, 1f));
        headerRow.AddChild(summaryBadge);

        if (player.Creature != null)
        {
            var lucyBadge = MakeBadge(
                $"露西 HP {player.Creature.CurrentHp}/{player.Creature.MaxHp}",
                new Color(0.12f, 0.14f, 0.22f, 0.92f),
                new Color(0.45f, 0.50f, 0.72f, 0.75f),
                new Color(0.88f, 0.90f, 0.98f));
            headerRow.AddChild(lucyBadge);
        }

        var phaseBadge = MakeBadge(
            inActiveCombat ? "战斗中" : "非战斗",
            inActiveCombat ? new Color(0.28f, 0.12f, 0.14f, 0.92f) : new Color(0.10f, 0.22f, 0.16f, 0.92f),
            inActiveCombat ? new Color(0.82f, 0.36f, 0.38f, 0.85f) : new Color(0.32f, 0.78f, 0.52f, 0.85f),
            inActiveCombat ? new Color(1f, 0.82f, 0.84f) : new Color(0.76f, 0.98f, 0.84f));
        headerRow.AddChild(phaseBadge);

        headerRow.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });

        var hotkeyHint = new Label
        {
            Text = $"快捷键 [{hotkeyLabel}]  |  [Esc] 关闭",
            VerticalAlignment = VerticalAlignment.Center
        };
        hotkeyHint.AddThemeFontSizeOverride("font_size", 14);
        hotkeyHint.AddThemeColorOverride("font_color", new Color(0.66f, 0.74f, 0.84f));
        headerRow.AddChild(hotkeyHint);

        var closeBtn = new Button
        {
            Text = "关闭",
            CustomMinimumSize = new Vector2(92f, 36f)
        };
        closeBtn.AddThemeFontSizeOverride("font_size", 15);
        closeBtn.Pressed += QueueFree;
        headerRow.AddChild(closeBtn);

        // 分割线
        rootVBox.AddChild(new ColorRect
        {
            Color = new Color(0.28f, 0.52f, 0.74f, 0.45f),
            CustomMinimumSize = new Vector2(0f, 2f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        });

        // 4. 内容区（支持滚动与自适应多列）
        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        rootVBox.AddChild(scroll);

        if (members.Count == 0)
        {
            var emptyBox = new CenterContainer
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill
            };
            scroll.AddChild(emptyBox);

            var emptyLbl = new Label
            {
                Text = "当前尚未招募任何调查员。\n在涅奥或各层先古之民处组建你的调查团后，可在此随时查看队员状态。",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            emptyLbl.AddThemeFontSizeOverride("font_size", 19);
            emptyLbl.AddThemeColorOverride("font_color", new Color(0.74f, 0.80f, 0.88f));
            emptyBox.AddChild(emptyLbl);
        }
        else
        {
            var cardsGrid = new GridContainer
            {
                Columns = Math.Clamp(members.Count, 1, 4),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill
            };
            cardsGrid.AddThemeConstantOverride("h_separation", 16);
            cardsGrid.AddThemeConstantOverride("v_separation", 16);
            scroll.AddChild(cardsGrid);

            var deckCards = player.Deck?.Cards?.ToList() ?? [];

            foreach (var member in members)
            {
                cardsGrid.AddChild(BuildMemberCard(player, member, deckCards, inActiveCombat));
            }
        }

        // 5. 底部提示栏
        var footerLbl = new Label
        {
            Text = $"提示：点击左上角露西头像或在非战斗中按 [{hotkeyLabel}] 可随时开关此界面（可在「模组设置 → 超时空方舟」中修改快捷键）；篝火休息将恢复全体存活调查员 25% 体力。",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        footerLbl.AddThemeFontSizeOverride("font_size", 13);
        footerLbl.AddThemeColorOverride("font_color", new Color(0.62f, 0.70f, 0.80f));
        rootVBox.AddChild(footerLbl);
    }

    private Control BuildMemberCard(
        Player player,
        InvestigatorRuntimeState state,
        IReadOnlyList<CardModel> deckCards,
        bool inActiveCombat)
    {
        var def = InvestigatorRegistry.GetById(state.Id);
        var displayName = def?.DisplayName ?? state.Id;
        var role = def?.Role ?? InvestigatorRole.Attacker;

        var borderColor = state.IsDead
            ? new Color(0.55f, 0.24f, 0.26f, 0.88f)
            : state.IsDeathsDoor
                ? new Color(0.92f, 0.56f, 0.20f, 0.95f)
                : new Color(0.32f, 0.58f, 0.82f, 0.82f);

        var card = new PanelContainer
        {
            CustomMinimumSize = new Vector2(260f, 0f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin
        };
        card.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.085f, 0.102f, 0.150f, 0.96f),
            borderColor,
            borderW: 2,
            radius: 6,
            padH: 14,
            padV: 14));

        var vbox = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        vbox.AddThemeConstantOverride("separation", 10);
        card.AddChild(vbox);

        // 1. 立绘横幅 + 状态角标
        var portraitHost = new Control
        {
            CustomMinimumSize = new Vector2(0f, 150f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClipContents = true
        };
        vbox.AddChild(portraitHost);

        portraitHost.AddChild(new ColorRect
        {
            Color = new Color(0.045f, 0.055f, 0.090f, 1f),
            AnchorRight = 1f,
            AnchorBottom = 1f
        });

        var portraitTex = LoadTex(def?.FacePortraitPath)
            ?? LoadTex(def?.CellPortraitPath)
            ?? LoadTex(def?.PortraitPath);
        if (portraitTex != null)
        {
            portraitHost.AddChild(new TextureRect
            {
                Texture = portraitTex,
                AnchorRight = 1f,
                AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                Modulate = state.IsDead ? new Color(0.45f, 0.45f, 0.50f, 0.92f) : Colors.White
            });
        }

        // 状态角标
        var (statusText, statusBg, statusBorder, statusFg) = state.IsDead
            ? ("已阵亡", new Color(0.38f, 0.10f, 0.12f, 0.95f), new Color(0.90f, 0.34f, 0.38f, 0.95f), new Color(1f, 0.84f, 0.86f))
            : state.IsDeathsDoor
                ? ("濒死", new Color(0.42f, 0.22f, 0.05f, 0.95f), new Color(0.96f, 0.62f, 0.20f, 0.95f), new Color(1f, 0.92f, 0.72f))
                : ("存活", new Color(0.08f, 0.26f, 0.18f, 0.92f), new Color(0.32f, 0.80f, 0.54f, 0.92f), new Color(0.80f, 1f, 0.88f));

        var statusPill = MakeBadge(statusText, statusBg, statusBorder, statusFg);
        statusPill.AnchorLeft = 1f;
        statusPill.AnchorRight = 1f;
        statusPill.AnchorTop = 0f;
        statusPill.AnchorBottom = 0f;
        statusPill.OffsetLeft = -78f;
        statusPill.OffsetRight = -8f;
        statusPill.OffsetTop = 8f;
        statusPill.OffsetBottom = 34f;
        portraitHost.AddChild(statusPill);

        // 2. 名称、职业与嘲讽权重
        var nameRow = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        nameRow.AddThemeConstantOverride("separation", 8);
        vbox.AddChild(nameRow);

        var roleIconTex = LoadTex(GetRoleIconPath(role));
        if (roleIconTex != null)
        {
            nameRow.AddChild(new TextureRect
            {
                Texture = roleIconTex,
                CustomMinimumSize = new Vector2(24f, 24f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
            });
        }

        var nameLbl = new Label
        {
            Text = displayName,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center
        };
        nameLbl.AddThemeFontSizeOverride("font_size", 21);
        nameLbl.AddThemeColorOverride("font_color", state.IsDead ? new Color(0.68f, 0.68f, 0.74f) : Colors.White);
        nameRow.AddChild(nameLbl);

        var roleLbl = new Label
        {
            Text = $"{GetRoleName(role)} · 嘲讽 {state.TauntWeight}",
            VerticalAlignment = VerticalAlignment.Center
        };
        roleLbl.AddThemeFontSizeOverride("font_size", 13);
        roleLbl.AddThemeColorOverride("font_color", new Color(0.68f, 0.78f, 0.90f));
        nameRow.AddChild(roleLbl);

        // 3. 血量与体力极限可视化进度条
        vbox.AddChild(BuildHealthBar(state));

        // 血量细分说明（体力极限 / 濒死警告 / 战内实时格挡与能力）
        if (state.IsDead)
        {
            var deadInfo = new Label
            {
                Text = "已阵亡：进入篝火自动复活并恢复 10% 生命，也可在非战斗时用项链复活。",
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            deadInfo.AddThemeFontSizeOverride("font_size", 12);
            deadInfo.AddThemeColorOverride("font_color", new Color(0.95f, 0.56f, 0.58f));
            vbox.AddChild(deadInfo);
        }
        else if (state.IsDeathsDoor)
        {
            var doorInfo = new Label
            {
                Text = $"濒死状态（体力极限 {state.PainGaugeHp}/{state.MaxHp}）：再次受到未格挡伤害将阵亡！",
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            doorInfo.AddThemeFontSizeOverride("font_size", 12);
            doorInfo.AddThemeColorOverride("font_color", new Color(1f, 0.76f, 0.38f));
            vbox.AddChild(doorInfo);
        }
        else if (state.PainGaugeHp > state.CurrentHp)
        {
            var painInfo = new Label
            {
                Text = $"绿色体力极限：{state.PainGaugeHp}/{state.MaxHp}（极限内治疗 100%，战后自动回满至极限）",
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            painInfo.AddThemeFontSizeOverride("font_size", 12);
            painInfo.AddThemeColorOverride("font_color", new Color(0.48f, 0.92f, 0.66f));
            vbox.AddChild(painInfo);
        }
        else
        {
            var normalInfo = new Label
            {
                Text = $"体力极限：{state.PainGaugeHp}/{state.MaxHp}（篝火休息预计 +{ChronoArkPartyService.ComputeRestSiteHealAmount(player, state).FinalAmount}）",
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            normalInfo.AddThemeFontSizeOverride("font_size", 12);
            normalInfo.AddThemeColorOverride("font_color", new Color(0.70f, 0.80f, 0.90f));
            vbox.AddChild(normalInfo);
        }

        // 若处于战斗中，额外显示战场 Pet 的实时格挡与能力
        var livePet = ChronoArkPartyService.GetPetCreature(player, state.Id);
        if (inActiveCombat && livePet != null && livePet.IsAlive)
        {
            var parts = new List<string>();
            if (livePet.Block > 0)
                parts.Add($"格挡 {livePet.Block}");

            foreach (var p in livePet.Powers)
            {
                if (p.Amount == 0)
                    continue;

                var title = p.Title?.GetFormattedText();
                if (!string.IsNullOrWhiteSpace(title))
                {
                    parts.Add($"{title} {p.Amount}");
                }
            }

            if (parts.Count > 0)
            {
                var combatStats = new Label
                {
                    Text = "战场状态：" + string.Join(" / ", parts),
                    AutowrapMode = TextServer.AutowrapMode.WordSmart
                };
                combatStats.AddThemeFontSizeOverride("font_size", 12);
                combatStats.AddThemeColorOverride("font_color", new Color(0.64f, 0.88f, 1f));
                vbox.AddChild(combatStats);
            }
        }

        // 4. 专属被动栏
        if (def != null)
        {
            var passivePanel = new PanelContainer
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            passivePanel.AddThemeStyleboxOverride("panel", MakeStyle(
                new Color(0.06f, 0.075f, 0.115f, 0.92f),
                new Color(0.24f, 0.30f, 0.44f, 0.65f),
                borderW: 1,
                radius: 4,
                padH: 10,
                padV: 8));
            vbox.AddChild(passivePanel);

            var passiveVBox = new VBoxContainer();
            passiveVBox.AddThemeConstantOverride("separation", 4);
            passivePanel.AddChild(passiveVBox);

            var passiveTitleRow = new HBoxContainer();
            passiveTitleRow.AddThemeConstantOverride("separation", 8);
            passiveVBox.AddChild(passiveTitleRow);

            var passiveTex = LoadTex(def.PassiveIconPath);
            if (passiveTex != null)
            {
                passiveTitleRow.AddChild(new TextureRect
                {
                    Texture = passiveTex,
                    CustomMinimumSize = new Vector2(24f, 24f),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
                });
            }

            var passiveTitle = new Label
            {
                Text = $"被动 · {def.PassiveTitle}",
                VerticalAlignment = VerticalAlignment.Center
            };
            passiveTitle.AddThemeFontSizeOverride("font_size", 14);
            passiveTitle.AddThemeColorOverride("font_color", new Color(1f, 0.86f, 0.48f));
            passiveTitleRow.AddChild(passiveTitle);

            var passiveSummary = new Label
            {
                Text = def.PassiveSummary,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            passiveSummary.AddThemeFontSizeOverride("font_size", 12);
            passiveSummary.AddThemeColorOverride("font_color", new Color(0.84f, 0.88f, 0.94f));
            passiveVBox.AddChild(passiveSummary);
        }

        // 5. 归属牌组统计
        var ownedCards = deckCards
            .Where(c => string.Equals(CardOwnerService.GetOwnerInvestigatorId(c), state.Id, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var deckPanel = new PanelContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        deckPanel.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.06f, 0.075f, 0.115f, 0.88f),
            new Color(0.22f, 0.28f, 0.40f, 0.55f),
            borderW: 1,
            radius: 4,
            padH: 10,
            padV: 8));
        vbox.AddChild(deckPanel);

        var deckVBox = new VBoxContainer();
        deckVBox.AddThemeConstantOverride("separation", 4);
        deckPanel.AddChild(deckVBox);

        var deckHeader = new Label
        {
            Text = $"牌组归属：{ownedCards.Count} 张"
        };
        deckHeader.AddThemeFontSizeOverride("font_size", 13);
        deckHeader.AddThemeColorOverride("font_color", new Color(0.74f, 0.88f, 1f));
        deckVBox.AddChild(deckHeader);

        if (ownedCards.Count > 0)
        {
            var grouped = ownedCards
                .GroupBy(c => c.Title)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.Ordinal)
                .Take(6)
                .Select(g => g.Count() > 1 ? $"{g.Key} ×{g.Count()}" : g.Key)
                .ToList();

            var extraCount = ownedCards.Select(c => c.Title).Distinct(StringComparer.Ordinal).Count() - grouped.Count;
            var cardListText = string.Join("、", grouped) + (extraCount > 0 ? $" 等" : string.Empty);

            var cardListLbl = new Label
            {
                Text = cardListText,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            cardListLbl.AddThemeFontSizeOverride("font_size", 12);
            cardListLbl.AddThemeColorOverride("font_color", new Color(0.78f, 0.82f, 0.90f));
            deckVBox.AddChild(cardListLbl);
        }
        else
        {
            var noneLbl = new Label { Text = "暂无归属卡牌" };
            noneLbl.AddThemeFontSizeOverride("font_size", 12);
            noneLbl.AddThemeColorOverride("font_color", new Color(0.56f, 0.60f, 0.68f));
            deckVBox.AddChild(noneLbl);
        }

        // 6. 非战斗时，若调查员已阵亡，提供快捷复活按钮
        if (state.IsDead && !inActiveCombat)
        {
            var reviveHp = Math.Max(1, (int)Math.Ceiling(state.MaxHp * 0.5m));
            var reviveBtn = new Button
            {
                Text = $"使用项链复活（恢复至 {reviveHp}/{state.MaxHp}）",
                CustomMinimumSize = new Vector2(0f, 36f)
            };
            reviveBtn.AddThemeFontSizeOverride("font_size", 13);
            var capturedId = state.Id;
            reviveBtn.Pressed += () =>
            {
                if (ChronoArkPartyService.ReviveSingleDead(player, capturedId, 0.5m))
                {
                    ShowFor(player);
                }
            };
            vbox.AddChild(reviveBtn);
        }

        return card;
    }

    private static Control BuildHealthBar(InvestigatorRuntimeState state)
    {
        var maxHp = Math.Max(1, state.MaxHp);
        var curHp = state.IsDead ? 0 : Math.Clamp(state.CurrentHp, 0, maxHp);
        var painHp = state.IsDead ? 0 : Math.Clamp(Math.Max(state.PainGaugeHp, curHp), 0, maxHp);

        var curRatio = (float)curHp / maxHp;
        var painRatio = (float)painHp / maxHp;

        var barFrame = new PanelContainer
        {
            CustomMinimumSize = new Vector2(0f, 28f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        barFrame.AddThemeStyleboxOverride("panel", MakeStyle(
            new Color(0.11f, 0.13f, 0.18f, 1f),
            new Color(0.28f, 0.34f, 0.46f, 0.90f),
            borderW: 1,
            radius: 4,
            padH: 2,
            padV: 2));

        var inner = new Control
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            ClipContents = true
        };
        barFrame.AddChild(inner);

        // 绿色体力极限底层条
        if (!state.IsDead && painRatio > curRatio)
        {
            inner.AddChild(new ColorRect
            {
                Color = new Color(0.22f, 0.78f, 0.46f, 0.88f),
                AnchorLeft = 0f,
                AnchorTop = 0f,
                AnchorRight = painRatio,
                AnchorBottom = 1f
            });
        }

        // 当前血量条
        if (curRatio > 0f)
        {
            var hpColor = state.IsDeathsDoor
                ? new Color(0.92f, 0.54f, 0.16f, 0.95f)
                : new Color(0.84f, 0.27f, 0.33f, 0.96f);

            inner.AddChild(new ColorRect
            {
                Color = hpColor,
                AnchorLeft = 0f,
                AnchorTop = 0f,
                AnchorRight = curRatio,
                AnchorBottom = 1f
            });
        }

        // 血量文字
        var hpText = state.IsDead
            ? $"HP 0 / {maxHp}（阵亡）"
            : state.IsDeathsDoor
                ? $"HP 0 / {maxHp}（濒死）"
                : $"HP {curHp} / {maxHp}";

        var hpLbl = new Label
        {
            Text = hpText,
            AnchorLeft = 0f,
            AnchorTop = 0f,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        hpLbl.AddThemeFontSizeOverride("font_size", 14);
        hpLbl.AddThemeColorOverride("font_color", Colors.White);
        hpLbl.AddThemeConstantOverride("outline_size", 2);
        hpLbl.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.85f));
        inner.AddChild(hpLbl);

        return barFrame;
    }

    private static PanelContainer MakeBadge(string text, Color bg, Color border, Color fg)
    {
        var pill = new PanelContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
        };
        pill.AddThemeStyleboxOverride("panel", MakeStyle(bg, border, borderW: 1, radius: 4, padH: 10, padV: 3));

        var lbl = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        lbl.AddThemeFontSizeOverride("font_size", 13);
        lbl.AddThemeColorOverride("font_color", fg);
        pill.AddChild(lbl);
        return pill;
    }

    private static string GetRoleName(InvestigatorRole role) => role switch
    {
        InvestigatorRole.Support => "治疗",
        InvestigatorRole.Defender => "防御",
        _ => "输出"
    };

    private static string GetRoleIconPath(InvestigatorRole role) => role switch
    {
        InvestigatorRole.Support => $"{UiRoot}/role_heal.png",
        InvestigatorRole.Defender => $"{UiRoot}/role_tank.png",
        _ => $"{UiRoot}/role_deal.png"
    };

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
}
