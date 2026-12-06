using ChronoArk.Assets;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Enchantments;

/// <summary>
/// 附魔「补充箭矢」：赋予卡牌「保留」与「消耗」；打出时获得 1 层「补充箭矢」。
/// </summary>
[RegisterEnchantment]
public sealed class ReplenishArrowsEnchantment : ModEnchantmentTemplate
{
    public override EnchantmentAssetProfile AssetProfile => ChronoArkAssetHelper.Enchantment(nameof(ReplenishArrowsEnchantment), "sharp");

    protected override void OnEnchant()
    {
        Card.AddKeyword(CardKeyword.Retain);
        Card.AddKeyword(CardKeyword.Exhaust);
    }

    public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay? cardPlay)
    {
        if (Card.Owner?.Creature == null)
            return;

        // 优先施加在约翰 Pet 身上（其次是卡牌持有者，最后回退玩家本体）。
        var target = ChronoArkPartyService.GetPetCreature(Card.Owner, InvestigatorRegistry.JohanId);
        if (target == null || !target.IsAlive)
        {
            target = CardOwnerService.GetEffectiveCasterCreature(Card) ?? Card.Owner.Creature;
        }

        await PowerCmd.Apply<ReplenishArrowsPower>(choiceContext, target, 1m, target, Card);
    }
}
