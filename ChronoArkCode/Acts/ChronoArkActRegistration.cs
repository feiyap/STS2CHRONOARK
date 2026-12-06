using ChronoArk.Relics;
using ChronoArk.Settings;
using STS2RitsuLib.Content;

namespace ChronoArk.Acts;

/// <summary>
/// 通过 RitsuLib <see cref="ModContentRegistry" /> 注册 1~3 层楼层池/强制规则与第 4 层双路线分流。
/// </summary>
public static class ChronoArkActRegistration
{
    public static void Register()
    {
        var registry = ModContentRegistry.For(Entry.ModId);

        // 1~3 层：先声明均匀池与候选项（Random 模式生效），再注册高优先级 Force（Always 模式生效）。
        RegisterSlotWithMode<MistyGardenAct>(registry, slotIndex: 0);
        RegisterSlotWithMode<BloodyParkAct>(registry, slotIndex: 1);
        RegisterSlotWithMode<WhiteGraveAct>(registry, slotIndex: 2);

        // 第 4 层（槽位 3）：
        // - ForceDataSpace 或持有「时钟塔密钥」遗物 → 强制进入「数据空间」（优先级 100）
        // - ForceSanctuary 或默认情况 → 进入「圣域」（优先级 50）
        registry.RegisterActEnterForce<DataSpaceAct>(
            slotIndex: 3,
            priority: 100,
            ctx =>
            {
                var mode = ChronoArkSettingsStore.Get().Act4Mode;
                if (mode == ChronoArkAct4Mode.Disabled)
                    return false;
                if (mode == ChronoArkAct4Mode.ForceDataSpace)
                    return true;
                if (mode == ChronoArkAct4Mode.ForceSanctuary)
                    return false;

                return ctx.RunState.Players.Any(p => p.Relics.Any(r => r is ClockTowerKeyRelic));
            });

        registry.RegisterActEnterForce<SanctuaryAct>(
            slotIndex: 3,
            priority: 50,
            _ => ChronoArkSettingsStore.Get().Act4Mode != ChronoArkAct4Mode.Disabled);
    }

    private static void RegisterSlotWithMode<TAct>(ModContentRegistry registry, int slotIndex)
        where TAct : ChronoArkActBase
    {
        registry.RegisterActEnterUniformPool(slotIndex);
        registry.RegisterActEnterUniformPoolCandidate<TAct>(
            slotIndex,
            _ => ChronoArkSettingsStore.Get().Acts1To3Mode == ChronoArkActs1To3Mode.Random);

        registry.RegisterActEnterForce<TAct>(
            slotIndex,
            priority: 80,
            _ => ChronoArkSettingsStore.Get().Acts1To3Mode == ChronoArkActs1To3Mode.Always);
    }
}
