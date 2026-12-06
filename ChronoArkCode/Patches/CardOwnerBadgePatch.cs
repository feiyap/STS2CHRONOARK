using ChronoArk.Investigators;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 卡面持有者头像徽章补丁：
/// 在 <see cref="NCard" /> 的卡图右上角内嵌对应持有者（海因 / 约翰 / 露西）的小头像框，
/// 手牌、牌组、奖励、弃牌堆与检视界面均自动跟随卡牌缩放旋转，并正确处理 <see cref="NCard" /> 对象池复用。
/// </summary>
public sealed class CardOwnerBadgePatch : IPatchMethod
{
    private const string BadgeNodeName = "ChronoArkOwnerBadge";
    private const string PortraitNodeName = "OwnerPortrait";

    private static readonly Dictionary<string, Texture2D?> TextureCache = new(StringComparer.OrdinalIgnoreCase);

    public static string PatchId => "chrono_ark_card_owner_badge";
    public static string Description => "Display the card owner's avatar badge on NCard portraits";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NCard), nameof(NCard._Ready)),
        new(typeof(NCard), nameof(NCard.UpdateVisuals), [typeof(PileType), typeof(CardPreviewMode)]),
        new(typeof(NCard), nameof(NCard.Reload))
    ];

    public static void Postfix(NCard __instance)
    {
        try
        {
            RefreshOwnerBadge(__instance);
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"CardOwnerBadgePatch 刷新卡面持有者头像失败: {ex.Message}");
        }
    }

    private static void RefreshOwnerBadge(NCard cardNode)
    {
        if (!GodotObject.IsInstanceValid(cardNode) || !cardNode.IsNodeReady())
            return;

        var portraitHost = cardNode._portraitBorder ?? cardNode._portrait;
        if (portraitHost == null || !GodotObject.IsInstanceValid(portraitHost))
            return;

        var badge = portraitHost.GetNodeOrNull<PanelContainer>(BadgeNodeName);
        var model = cardNode.Model;

        if (model == null
            || cardNode.Visibility != ModelVisibility.Visible
            || !CardOwnerService.ShouldShowOwnerBadge(model))
        {
            if (badge != null)
                badge.Visible = false;
            return;
        }

        if (badge == null)
        {
            badge = CreateBadgeControl();
            portraitHost.AddChild(badge);
        }

        var path = CardOwnerService.GetOwnerBadgePath(model);
        var tex = LoadTextureCached(path);
        if (tex == null)
        {
            badge.Visible = false;
            return;
        }

        var portraitRect = badge.GetNodeOrNull<TextureRect>(PortraitNodeName);
        if (portraitRect != null)
        {
            portraitRect.Texture = tex;
            var isDead = CardOwnerService.IsOwnerDeadInCombat(model);
            portraitRect.Modulate = isDead ? new Color(0.45f, 0.32f, 0.35f, 0.92f) : Colors.White;
        }

        badge.Visible = true;
    }

    private static PanelContainer CreateBadgeControl()
    {
        var panel = new PanelContainer
        {
            Name = BadgeNodeName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            // 必须保持 ZIndex = 0，严格遵循手牌卡牌节点树顺序，避免穿透渲染到右侧相邻手牌之上。
            ZIndex = 0
        };

        // 锚定在卡图左上侧（能量球与标题缎带左尾正下方），保证手牌扇形叠放时每张牌的持有者头像均清晰可见。
        panel.AnchorLeft = 0f;
        panel.AnchorRight = 0f;
        panel.AnchorTop = 0f;
        panel.AnchorBottom = 0f;
        panel.OffsetLeft = 6f;
        panel.OffsetRight = 62f;
        panel.OffsetTop = 16f;
        panel.OffsetBottom = 56f;

        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.08f, 0.13f, 0.94f),
            BorderColor = new Color(0.76f, 0.84f, 0.96f, 0.92f),
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginLeft = 2,
            ContentMarginRight = 2,
            ContentMarginTop = 2,
            ContentMarginBottom = 2,
            ShadowColor = new Color(0f, 0f, 0f, 0.65f),
            ShadowSize = 4
        };
        panel.AddThemeStyleboxOverride("panel", style);

        var rect = new TextureRect
        {
            Name = PortraitNodeName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        panel.AddChild(rect);

        return panel;
    }

    private static Texture2D? LoadTextureCached(string path)
    {
        if (TextureCache.TryGetValue(path, out var cached))
            return cached;

        Texture2D? loaded = null;
        if (ResourceLoader.Exists(path))
        {
            loaded = ResourceLoader.Load<Texture2D>(path);
        }

        TextureCache[path] = loaded;
        return loaded;
    }
}
