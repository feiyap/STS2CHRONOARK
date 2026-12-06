using ChronoArk.Cards;
using ChronoArk.Cards.Selena;
using ChronoArk.Investigators;
using ChronoArk.Monsters.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 调查员指向治疗牌动态数值预览补丁：
/// 当治疗牌指向某名调查员 Pet 时，实时按目标的体力极限（100% / 超出部分 33%）与腐烂食物减疗效果
/// 刷新 <see cref="HealVar.PreviewValue" />，使卡面在瞄准时直接显示结算后的实际治疗量（如无体力极限时 5 → 2）。
/// </summary>
public sealed class InvestigatorHealPreviewPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_investigator_heal_preview";
    public static string Description => "Preview effective post-PainGauge heal amount when targeting an investigator pet";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(
            typeof(CardModel),
            nameof(CardModel.UpdateDynamicVarPreview),
            [typeof(CardPreviewMode), typeof(Creature), typeof(DynamicVarSet)])
    ];

    public static void Postfix(
        CardModel __instance,
        CardPreviewMode previewMode,
        Creature? target,
        DynamicVarSet dynamicVarSet)
    {
        if (previewMode == CardPreviewMode.Upgrade || __instance.IsCanonical || target == null)
            return;

        if (__instance is not IInvestigatorTargetCard)
            return;

        var owner = __instance.Owner;
        if (owner == null || target.Monster is not InvestigatorPetMonsterBase)
            return;

        // 解析该治疗牌实际会治疗的单一调查员目标：
        // - 「月光之环」治疗两侧相邻调查员（仅 1 名相邻时预览该邻位，多名时保留原值）；
        // - 「月海」治疗目标以外的其他调查员（仅 1 名其他队员时预览该队员，多名时保留原值）；
        // - 其余单目标治疗牌直接预览所指向的 target。
        Creature? resolvedHealTarget = target;
        if (__instance is SelenaMoonRing)
        {
            var neighbors = TwinsDeckHelper.GetAdjacentInvestigators(owner, target);
            resolvedHealTarget = neighbors.Count == 1 ? neighbors[0] : null;
        }
        else if (__instance is SelenaLunarSea)
        {
            var others = ChronoArkPartyService.GetAlivePetCreatures(owner)
                .Where(p => p != target)
                .ToList();
            resolvedHealTarget = others.Count == 1 ? others[0] : null;
        }

        if (resolvedHealTarget?.Monster is not InvestigatorPetMonsterBase invPet)
            return;

        var state = ChronoArkPartyService.GetMember(owner, invPet.InvestigatorId);
        if (state == null)
            return;

        var hasRottenFood = resolvedHealTarget.HasPower<RottenFoodPower>()
            || owner.Creature.HasPower<RottenFoodPower>();

        foreach (var v in dynamicVarSet.Values)
        {
            if (v is not HealVar healVar)
                continue;

            var effective = state.PreviewHeal((int)healVar.BaseValue);
            if (hasRottenFood && effective > 0)
            {
                effective = Math.Max(1, (int)Math.Floor(effective * 0.5m));
            }

            healVar.PreviewValue = effective;
        }
    }
}
