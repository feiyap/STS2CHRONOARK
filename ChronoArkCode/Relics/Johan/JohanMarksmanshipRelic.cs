using ChronoArk.Cards.Johan;
using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Relics.Johan;

/// <summary>
/// 约翰被动遗物「射击术」：每当从手中释放 1 费或以上牌时，若手中没有「近身射击」，生成 1 张「近身射击」加入手牌。
/// </summary>
[RegisterRelic(typeof(ChronoArkRelicPool))]
public sealed class JohanMarksmanshipRelic : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override RelicAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Relic(nameof(JohanMarksmanshipRelic), "ring_of_the_snake");

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner == null || cardPlay.Card.Owner != Owner || !cardPlay.IsLastInSeries)
            return;

        if (cardPlay.Card is JohanCloseRangeShot)
            return;

        // 判定是否为 1 费或以上的牌（包含实际花费 >= 1 或基础费用 >= 1 且非 0 费释放）。
        var spentOrCost = Math.Max(cardPlay.Resources.EnergySpent, cardPlay.Resources.EnergyValue);
        if (spentOrCost < 1)
            return;

        var hand = Owner.PlayerCombatState?.Hand;
        if (hand == null || hand.Cards.Any(c => c is JohanCloseRangeShot))
            return;

        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        Flash();
        var shot = combatState.CreateCard<JohanCloseRangeShot>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(shot, PileType.Hand, Owner);
    }
}
