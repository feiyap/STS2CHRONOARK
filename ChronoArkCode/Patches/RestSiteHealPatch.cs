using System.Reflection;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 篝火「休息」执行补丁：
/// 当玩家持有露西项链且已有调查员入队时，将休息效果改为恢复所有存活调查员 25% 最大体力（含皇家枕头等增疗遗物加成），
/// 并完整保留原版 AfterRestSiteHeal 与 ModifyRestSiteHealRewards 钩子。
/// </summary>
public sealed class RestSiteHealExecutePatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_rest_site_heal_execute";
    public static string Description => "Redirect Rest Site Heal to restore 25% Max HP (plus heal bonus relics) to all investigators";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(HealRestSiteOption), nameof(HealRestSiteOption.ExecuteRestSiteHeal), [typeof(Player), typeof(bool)])
    ];

    public static bool Prefix(Player player, bool isMimicked, ref Task __result)
    {
        if (!ChronoArkPartyService.ShouldUsePartyRestSiteHeal(player))
            return true;

        __result = ExecutePartyRestSiteHealAsync(player, isMimicked);
        return false;
    }

    private static async Task ExecutePartyRestSiteHealAsync(Player player, bool isMimicked)
    {
        ChronoArkPartyService.RestSiteHealAll(player);
        await Hook.AfterRestSiteHeal(player.RunState, player, isMimicked);

        var rewards = new List<Reward>();
        Hook.ModifyRestSiteHealRewards(player.RunState, player, rewards, isMimicked);
        await RewardsCmd.OfferCustom(player, rewards);
    }
}

/// <summary>
/// 篝火「休息」说明文案补丁：
/// 显示为恢复所有调查员 25% 体力，并逐名列出每位存活调查员的预计恢复数值（含增疗遗物加成）与附加遗物说明。
/// </summary>
public sealed class RestSiteHealDescriptionPatch : IPatchMethod
{
    private static readonly PropertyInfo? OwnerProperty = typeof(RestSiteOption).GetProperty(
        "Owner",
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

    public static string PatchId => "chrono_ark_rest_site_heal_description";
    public static string Description => "Display investigator 25% rest-site heal amounts in HealRestSiteOption description";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(HealRestSiteOption), "get_Description")
    ];

    public static void Postfix(HealRestSiteOption __instance, ref LocString __result)
    {
        var owner = OwnerProperty?.GetValue(__instance) as Player;
        if (owner == null || !ChronoArkPartyService.ShouldUsePartyRestSiteHeal(owner))
            return;

        var loc = new LocString("rest_site_ui", "CHRONO_ARK_OPTION_HEAL_PARTY.description");
        var entries = ChronoArkPartyService.GetRestSiteHealPreviewEntries(owner);

        var isEnglish = string.Equals(
            LocManager.Instance?.Language,
            "eng",
            StringComparison.OrdinalIgnoreCase);

        var separator = isEnglish ? ", " : "、";
        var details = entries.Count == 0
            ? (isEnglish ? "No living investigators" : "无存活调查员")
            : string.Join(separator, entries.Select(e =>
            {
                var healText = e.FinalAmount > e.BaseAmount
                    ? $"[green]+{e.FinalAmount}[/green]"
                    : $"+{e.FinalAmount}";
                var fullTag = e.State.CurrentHp >= e.State.MaxHp
                    ? (isEnglish ? " (Full)" : "（已满）")
                    : string.Empty;
                return $"{e.DisplayName} {healText}{fullTag}";
            }));

        loc.Add("Details", details);

        var extraTexts = Hook.ModifyExtraRestSiteHealText(owner.RunState, owner, Array.Empty<LocString>());
        if (extraTexts.Any())
        {
            loc.Add("ExtraText", "\n" + string.Join("\n", extraTexts.Select(s => s.GetFormattedText())));
        }
        else
        {
            loc.Add("ExtraText", string.Empty);
        }

        __result = loc;
    }
}
