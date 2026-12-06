using ChronoArk.Assets;
using ChronoArk.Cards.Helia;
using ChronoArk.Characters;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Relics.Twins;

/// <summary>
/// 双子共同被动遗物「共享生命」（海拉 & 赛琳娜）：
/// 1. 濒死状态下再受致命伤害时，若姐妹另一方存活且未濒死，由对方将伤害减半并转为非攻击效果伤害代承；
/// 2. 复活/局外恢复其中一人时，姐妹另一方同步受益；
/// 3. 战斗内驱动双子专属全局监听：手牌相邻「太阳之泪 + 月亮之泪」自动合成「带食月落」、临时星辉抽牌清除、「太阳风」痛苦减益解锁。
/// </summary>
[RegisterRelic(typeof(ChronoArkRelicPool))]
public sealed class TwinsSharedLifeRelic : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override RelicAssetProfile AssetProfile => ChronoArkAssetHelper.Relic(nameof(TwinsSharedLifeRelic), "burning_blood");

    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (Owner == null || card.Owner != Owner)
            return;

        TwinsDeckHelper.OnCardDrawn(card);
        await TwinsDeckHelper.CheckAdjacentTearsFusionAsync(choiceContext, Owner);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner == null || cardPlay.Card.Owner != Owner || !cardPlay.IsLastInSeries)
            return;

        await TwinsDeckHelper.CheckAdjacentTearsFusionAsync(choiceContext, Owner);
    }

    public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (Owner == null || card.Owner != Owner)
            return;

        await TwinsDeckHelper.CheckAdjacentTearsFusionAsync(choiceContext, Owner);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (Owner == null || card.Owner != Owner)
            return;

        await TwinsDeckHelper.CheckAdjacentTearsFusionAsync(choiceContext, Owner);
    }

    public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
    {
        if (Owner == null || card.Owner != Owner)
            return;

        await TwinsDeckHelper.CheckAdjacentTearsFusionAsync(new ThrowingPlayerChoiceContext(), Owner);
    }

    public override Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (Owner == null || amount <= 0m)
            return Task.CompletedTask;

        if (TwinsDeckHelper.IsPainDebuff(power))
        {
            var hand = Owner.PlayerCombatState?.Hand?.Cards;
            if (hand != null && hand.Any(c => c is HeliaSolarWind))
            {
                ChronoArkCombatTracker.For(Owner).UnlockSolarWindThisTurn();
            }
        }

        return Task.CompletedTask;
    }
}
