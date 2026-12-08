using Godot;
using MegaCrit.Sts2.Core.Nodes.Events;
using STS2RitsuLib.Patching.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Patches;

/// <summary>
/// 事件插画左侧排版补丁：
/// STS2 默认事件布局中 <c>%Portrait</c> 为全屏居中容器（面向 1920×1080 原版全屏场景图）；
/// 本 Mod 移植的《超时空方舟》事件插画为紧凑透明抠图，若居中显示会与右侧标题和选项重叠。
/// 本补丁在 <see cref="NEventLayout.SetPortrait" /> 时将本 Mod 自定义事件插画锚定至屏幕左侧展示区。
/// </summary>
public sealed class EventPortraitLayoutPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_event_portrait_layout";
    public static string Description => "Align ChronoArk custom event portraits to the left side of default event layout";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NEventLayout), nameof(NEventLayout.SetPortrait), [typeof(Texture2D), typeof(Texture2D)])
    ];

    public static void Postfix(NEventLayout __instance)
    {
        if (__instance._event is not ModEventTemplate modEvent)
            return;

        if (modEvent.GetType().Namespace?.StartsWith("ChronoArk.", StringComparison.Ordinal) != true)
            return;

        var portraitPath = modEvent.AssetProfile.InitialPortraitPath;
        if (string.IsNullOrWhiteSpace(portraitPath)
            || !portraitPath.StartsWith($"{Entry.ResPath}/images/events/", StringComparison.Ordinal))
        {
            return;
        }

        if (__instance._portrait is not { } portrait || !GodotObject.IsInstanceValid(portrait))
            return;

        // 仅在父节点非自动布局容器时修改锚点，避免与容器冲突。
        if (portrait.GetParent() is not Container)
        {
            portrait.SetAnchorsPreset(Control.LayoutPreset.FullRect, keepOffsets: false);
            portrait.AnchorLeft = 0.04f;
            portrait.AnchorRight = 0.44f;
            portrait.AnchorTop = 0.14f;
            portrait.AnchorBottom = 0.90f;
            portrait.OffsetLeft = 0f;
            portrait.OffsetRight = 0f;
            portrait.OffsetTop = 0f;
            portrait.OffsetBottom = 0f;
        }

        portrait.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
    }
}
