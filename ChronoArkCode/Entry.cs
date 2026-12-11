using System.Reflection;
using ChronoArk.Acts;
using ChronoArk.Patches;
using ChronoArk.Powers;
using ChronoArk.Settings;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Combat.HealthBars;
using STS2RitsuLib.Interop;
using STS2RitsuLib.Patching.Core;
using Logger = MegaCrit.Sts2.Core.Logging.Logger;

namespace ChronoArk;

[ModInitializer(nameof(Initialize))]
public partial class Entry
{
    // ModId 需与 ChronoArk.json 中的 id 保持一致；Slugify 前缀为 CHRONO_ARK。
    public const string ModId = "ChronoArk";
    public const string ResPath = $"res://{ModId}";

    public static Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        // 注册 Godot C# 脚本与 RitsuLib 内容自动发现（角色、卡牌、遗物、楼层、怪物、遭遇、事件、能力、附魔）。
        RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);

        // 注册 Mod 设置页与非战斗快捷键（默认 Tab）。
        ChronoArkSettingsStore.Register();
        ChronoArkPartyHotkeyController.Initialize();

        // 注册 1~3 层楼层进入规则与第 4 层（圣域 / 数据空间）分流逻辑。
        ChronoArkActRegistration.Register();

        // 注册 RitsuLib 原生血条覆盖源（调查员体力极限绿色恢复区段）。
        HealthBarForecastRegistry.Register<InvestigatorPainGaugeForecastSource>(ModId);

        // 应用第 4 幕兼容补丁、露西 UI/交互补丁、编队站位补丁与战斗机制补丁。
        var corePatcher = RitsuLibFramework.CreatePatcher(ModId, "core");
        corePatcher.RegisterPatch<ActRandomListFourthActPatch>();
        corePatcher.RegisterPatch<TreasureRoomActIndexClampPatch>();
        corePatcher.RegisterPatch<FourthActBossSetupPatch>();
        corePatcher.RegisterPatch<LucyNecklaceRightClickPatch>();
        corePatcher.RegisterPatch<LucyTopBarPortraitSkinPatch>();
        corePatcher.RegisterPatch<LucyTopBarPortraitClickPatch>();
        corePatcher.RegisterPatch<LucyPartyStatusHotkeyInputPatch>();
        corePatcher.RegisterPatch<RestSiteHealExecutePatch>();
        corePatcher.RegisterPatch<RestSiteHealDescriptionPatch>();
        corePatcher.RegisterPatch<LucyPartyFormationPatch>();
        corePatcher.RegisterPatch<InvestigatorHealthBarPainGaugePatch>();
        corePatcher.RegisterPatch<TauntTargetingPatch>();
        corePatcher.RegisterPatch<RottenFoodHealPatch>();
        corePatcher.RegisterPatch<EnemyDebuffRedirectPatch>();
        corePatcher.RegisterPatch<InvestigatorDamageRedirectPatch>();
        corePatcher.RegisterPatch<InvestigatorPetOwnBlockPatch>();
        corePatcher.RegisterPatch<InvestigatorTargetCanPlayPatch>();
        corePatcher.RegisterPatch<InvestigatorTargetManagerTrackPatch>();
        corePatcher.RegisterPatch<InvestigatorTargetAllowedCreaturePatch>();
        corePatcher.RegisterPatch<InvestigatorTargetControllerPatch>();
        corePatcher.RegisterPatch<CardOwnerAttackCommandPatch>();
        corePatcher.RegisterPatch<CardOwnerModifyDamagePatch>();
        corePatcher.RegisterPatch<CardOwnerDamagePreviewPatch>();
        corePatcher.RegisterPatch<CardOwnerDexterityPatch>();
        corePatcher.RegisterPatch<CardOwnerFrailPatch>();
        corePatcher.RegisterPatch<CardOwnerDeadUnplayablePatch>();
        corePatcher.RegisterPatch<CardOwnerBadgePatch>();
        corePatcher.RegisterPatch<InvestigatorHealPreviewPatch>();
        corePatcher.RegisterPatch<InvestigatorClearRecordPatch>();
        corePatcher.RegisterPatch<EventPortraitLayoutPatch>();
        corePatcher.RegisterPatch<PainDamageCreateVfxPatch>();
        corePatcher.RegisterPatch<PainDamageAnimVfxPatch>();
        RitsuLibFramework.ApplyRequiredPatcher(
            corePatcher,
            () => Logger.Warn("ChronoArk 核心补丁应用失败，部分楼层或露西 UI 功能可能不可用。"));

        Logger.Info("ChronoArk initialized.");
    }
}
