using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;
using STS2RitsuLib.Utils;

namespace ChronoArk.Assets;

/// <summary>
/// 超时空方舟美术资源路径解析与静态怪物视觉构建助手。
/// </summary>
internal static class ChronoArkAssetHelper
{
    private const string CardsRoot = $"{Entry.ResPath}/images/cards";
    private const string PowersRoot = $"{Entry.ResPath}/images/powers";
    private const string EnchantmentsRoot = $"{Entry.ResPath}/images/enchantments";
    private const string RelicsRoot = $"{Entry.ResPath}/images/relics";
    private const string MonstersRoot = $"{Entry.ResPath}/images/monsters";
    private const string EventsRoot = $"{Entry.ResPath}/images/events";

    internal static CardAssetProfile Card(string cardClassName, CardType fallbackType)
    {
        var path = $"{CardsRoot}/{cardClassName}.png";
        if (GodotResourcePath.ResourceExists(path))
        {
            return new CardAssetProfile(PortraitPath: path);
        }

        return fallbackType switch
        {
            CardType.Attack => ContentAssetProfiles.Card("silent", "strike_silent"),
            CardType.Power => ContentAssetProfiles.Card("silent", "accuracy"),
            _ => ContentAssetProfiles.Card("silent", "defend_silent")
        };
    }

    internal static PowerAssetProfile Power(string powerClassName, string fallbackVanillaSlug)
    {
        var path = $"{PowersRoot}/{powerClassName}.png";
        return GodotResourcePath.ResourceExists(path)
            ? new PowerAssetProfile(IconPath: path, BigIconPath: path)
            : ContentAssetProfiles.Power(fallbackVanillaSlug);
    }

    internal static EnchantmentAssetProfile Enchantment(string enchantmentClassName, string fallbackVanillaSlug)
    {
        var path = $"{EnchantmentsRoot}/{enchantmentClassName}.png";
        return GodotResourcePath.ResourceExists(path)
            ? new EnchantmentAssetProfile(IconPath: path)
            : ContentAssetProfiles.Enchantment(fallbackVanillaSlug);
    }

    internal static RelicAssetProfile Relic(string relicClassName, string fallbackVanillaSlug)
    {
        var path = $"{RelicsRoot}/{relicClassName}.png";
        return GodotResourcePath.ResourceExists(path)
            ? new RelicAssetProfile(IconPath: path, IconOutlinePath: path, BigIconPath: path)
            : ContentAssetProfiles.Relic(fallbackVanillaSlug);
    }

    internal static EventAssetProfile Event(string eventClassName, string fallbackVanillaSlug)
    {
        var baseProfile = ContentAssetProfiles.Event(fallbackVanillaSlug);
        var path = $"{EventsRoot}/{eventClassName}.png";
        return GodotResourcePath.ResourceExists(path)
            ? baseProfile with { InitialPortraitPath = path }
            : baseProfile;
    }

    /// <summary>
    /// 基于透明抠图立绘创建统一比例的 <see cref="NCreatureVisuals" />，自动对齐底边、碰撞框、意图锚点并附加轻微呼吸起伏。
    /// </summary>
    internal static NCreatureVisuals? CreateMonsterVisuals(string monsterClassName, float targetHeight = 320f)
    {
        var path = $"{MonstersRoot}/{monsterClassName}.png";
        if (!GodotResourcePath.ResourceExists(path))
            return null;

        Texture2D? texture = null;
        try
        {
            texture = PreloadManager.Cache.GetTexture2D(path);
        }
        catch
        {
            texture = ResourceLoader.Load<Texture2D>(path);
        }

        if (texture == null)
            return null;

        var visualsRoot = RitsuGodotNodeFactories.CreateFromResource<NCreatureVisuals>(texture);
        var texSize = texture.GetSize();
        if (texSize.Y <= 0f)
            return visualsRoot;

        var scaleFactor = targetHeight / texSize.Y;
        var scaledW = Math.Max(140f, texSize.X * scaleFactor);
        var scaledH = targetHeight;

        if (visualsRoot.GetNodeOrNull<Sprite2D>("%Visuals") is { } sprite)
        {
            sprite.Scale = new Vector2(scaleFactor, scaleFactor);
            sprite.Position = new Vector2(0f, -scaledH * 0.5f);

            // 给静态敌方立绘加上轻柔呼吸缩放循环，避免画面僵硬。
            sprite.TreeEntered += () =>
            {
                if (!GodotObject.IsInstanceValid(sprite))
                    return;

                var tween = sprite.CreateTween();
                tween.SetLoops();
                var baseScale = new Vector2(scaleFactor, scaleFactor);
                var stretchedScale = new Vector2(scaleFactor * 1.018f, scaleFactor * 0.985f);
                tween.TweenProperty(sprite, "scale", stretchedScale, 1.35)
                    .SetTrans(Tween.TransitionType.Sine)
                    .SetEase(Tween.EaseType.InOut);
                tween.TweenProperty(sprite, "scale", baseScale, 1.35)
                    .SetTrans(Tween.TransitionType.Sine)
                    .SetEase(Tween.EaseType.InOut);
            };
        }

        var boundsW = scaledW * 1.08f;
        var boundsH = scaledH * 1.04f;
        if (visualsRoot.GetNodeOrNull<Control>("Bounds") is { } bounds)
        {
            bounds.Size = new Vector2(boundsW, boundsH);
            bounds.Position = new Vector2(-boundsW * 0.5f, -boundsH);
        }

        if (visualsRoot.GetNodeOrNull<Marker2D>("IntentPos") is { } intent)
        {
            intent.Position = new Vector2(0f, -boundsH - 36f);
        }

        if (visualsRoot.GetNodeOrNull<Marker2D>("%CenterPos") is { } center)
        {
            center.Position = new Vector2(0f, -boundsH * 0.5f);
        }

        return visualsRoot;
    }
}
