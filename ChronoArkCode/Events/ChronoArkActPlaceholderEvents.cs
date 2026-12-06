using ChronoArk.Acts;
using ChronoArk.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Events;

/// <summary>
/// 第一阶段通用占位事件基类：复用原版事件插画，验证各楼层事件池连通性。
/// </summary>
public abstract class ChronoArkSimplePlaceholderEventBase : ModEventTemplate
{
    protected virtual string FallbackVanillaEventSlug => "wellspring";

    public override EventAssetProfile AssetProfile => ContentAssetProfiles.Event(FallbackVanillaEventSlug);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, OnRest, InitialOptionKey("REST")),
        new EventOption(this, OnLeave, InitialOptionKey("LEAVE"))
    ];

    private async Task OnRest()
    {
        if (Owner != null)
            await CreatureCmd.Heal(Owner.Creature, 8);
        SetEventFinished(PageDescription("REST"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

// 一层「迷雾庭院」已切换至正式事件（Events/MistyGarden/）。

[RegisterActEvent(typeof(BloodyParkAct))]
public sealed class BloodyParkPlaceholderEvent : ChronoArkSimplePlaceholderEventBase
{
    protected override string FallbackVanillaEventSlug => "colorful_philosophers";
}

/// <summary>
/// 三层「白色墓地」真结局分流事件占位：可选择获取「时钟塔密钥」以在通关第 3 层后进入「数据空间」。
/// </summary>
[RegisterActEvent(typeof(WhiteGraveAct))]
public sealed class WhiteGraveClockTowerEchoEvent : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => ContentAssetProfiles.Event("grave_of_the_forgotten");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var hasKey = Owner != null && Owner.Relics.Any(r => r is ClockTowerKeyRelic);
        var options = new List<EventOption>();
        if (!hasKey && Owner != null)
        {
            options.Add(CreateModRelicOption<ClockTowerKeyRelic>(OnTakeKey));
        }

        options.Add(new EventOption(this, OnLeave, InitialOptionKey("LEAVE")));
        return options;
    }

    private async Task OnTakeKey()
    {
        if (Owner != null)
            await RelicCmd.Obtain(ModelDb.Relic<ClockTowerKeyRelic>().ToMutable(), Owner);
        SetEventFinished(PageDescription("TAKE_KEY"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

[RegisterActEvent(typeof(SanctuaryAct))]
public sealed class SanctuaryPlaceholderEvent : ChronoArkSimplePlaceholderEventBase
{
    protected override string FallbackVanillaEventSlug => "reflections";
}

[RegisterActEvent(typeof(DataSpaceAct))]
public sealed class DataSpacePlaceholderEvent : ChronoArkSimplePlaceholderEventBase
{
    protected override string FallbackVanillaEventSlug => "tinker_time";
}
