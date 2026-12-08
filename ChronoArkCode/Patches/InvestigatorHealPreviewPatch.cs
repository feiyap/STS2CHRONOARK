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
        if (previewMode == CardPreviewMode.Upgrade || __instance.IsCanonical || __instance is not ChronoArkCardBase chronoCard)
            return;

        var owner = __instance.Owner;
        if (owner == null)
            return;

        var dex = chronoCard.GetCardDexterityBonus();

        // 解析单目标调查员指向治疗牌的目标状态（用于体力极限 100%/33% 与腐烂食物 50% 折算预览）。
        InvestigatorRuntimeState? singleTargetState = null;
        var hasRottenFood = false;
        if (target != null
            && __instance is IInvestigatorTargetCard
            && target.Monster is InvestigatorPetMonsterBase)
        {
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

            if (resolvedHealTarget?.Monster is InvestigatorPetMonsterBase invPet)
            {
                singleTargetState = ChronoArkPartyService.GetMember(owner, invPet.InvestigatorId);
                hasRottenFood = resolvedHealTarget.HasPower<RottenFoodPower>()
                    || owner.Creature.HasPower<RottenFoodPower>();
            }
        }

        foreach (var v in dynamicVarSet.Values)
        {
            var isHealVar = v is HealVar;
            var isMoonlightExtraHeal = __instance is SelenaMoonlightHeal && v.Name is "OwnerHeal" or "AllHeal";
            if (!isHealVar && !isMoonlightExtraHeal)
                continue;

            var dexAdjusted = Math.Max(0, (int)v.BaseValue + dex);
            if (isHealVar && singleTargetState != null)
            {
                var effective = singleTargetState.PreviewHeal(dexAdjusted);
                if (hasRottenFood && effective > 0)
                {
                    effective = Math.Max(1, (int)Math.Floor(effective * 0.5m));
                }

                v.PreviewValue = effective;
            }
            else
            {
                v.PreviewValue = dexAdjusted;
            }
        }
    }
}
