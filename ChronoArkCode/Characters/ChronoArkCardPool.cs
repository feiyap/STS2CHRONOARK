using ChronoArk.Cards;
using ChronoArk.Investigators;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Characters;

public sealed class ChronoArkCardPool : TypeListCardPoolModel
{
    public override string Title => "ChronoArk";

    // 使用超时空方舟原版紫蓝菱形法力水晶（Mana_Big / Mana_S）作为专属法力图标，搭配深蓝卡框。
    public override string EnergyColorName => "chrono_ark";
    public override string CardFrameMaterialPath => "card_frame_blue";
    public override string? BigEnergyIconPath => $"{Entry.ResPath}/images/ui/energy/mana_big.png";
    public override string? TextEnergyIconPath => $"{Entry.ResPath}/images/ui/energy/mana_text.png";
    public override Vector2I? TextEnergyIconSize => new Vector2I(24, 24);

    public override Color DeckEntryCardColor => LucyCharacter.ThemeColor;
    public override Color EnergyOutlineColor => new(0.14f, 0.08f, 0.34f);
    public override bool IsColorless => false;

    /// <summary>
    /// 对局进行中时，仅向奖励/商店池开放已入队调查员的专属卡牌；图鉴界面仍展示全部卡牌。
    /// </summary>
    protected override IEnumerable<CardModel> FilterThroughEpochs(UnlockState unlockState, IEnumerable<CardModel> cards)
    {
        var list = base.FilterThroughEpochs(unlockState, cards);
        if (!RunManager.Instance.IsInProgress || RunManager.Instance.State == null)
            return list;

        var lucyPlayer = RunManager.Instance.State.Players
            .FirstOrDefault(p => p.Character is LucyCharacter || ChronoArkPartyService.GetNecklace(p) != null);
        if (lucyPlayer == null)
            return list;

        var filtered = list.Where(card =>
        {
            if (card is not ChronoArkCardBase caCard)
                return true;

            if (!string.IsNullOrEmpty(caCard.OwnerInvestigatorId))
                return ChronoArkPartyService.HasRecruited(lucyPlayer, caCard.OwnerInvestigatorId);

            if (caCard.RequiredAnyInvestigatorIds is { Length: > 0 } reqIds)
                return reqIds.Any(id => ChronoArkPartyService.HasRecruited(lucyPlayer, id));

            return true;
        }).ToList();

        return filtered.Count > 0 ? filtered : list;
    }
}
