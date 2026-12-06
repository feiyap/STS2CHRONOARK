using System.Runtime.CompilerServices;
using ChronoArk.Cards.Basic;
using ChronoArk.Cards.Johan;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace ChronoArk.Investigators;

public enum PokerSuit
{
    Heart = 0,
    Spade = 1,
    Club = 2
}

/// <summary>
/// 战斗内临时追踪器：
/// - 追踪「摊牌」握在手中时为手牌分配的花色与最近打出卡牌的花色序列；
/// - 追踪约翰「近身射击」在上回合与本回合的打出次数（供「爆炸箭」增伤使用）。
/// </summary>
public sealed class ChronoArkCombatTracker
{
    private static readonly ConditionalWeakTable<Player, ChronoArkCombatTracker> Table = new();

    private readonly Dictionary<CardModel, PokerSuit> _cardSuits = [];
    private readonly List<PokerSuit> _playedSuitHistory = [];

    public int CloseRangeShotsLastTurn { get; private set; }
    public int CloseRangeShotsThisTurn { get; private set; }
    public int CardsPlayedThisTurn { get; private set; }
    public bool SolarWindUnlockedThisTurn { get; private set; }

    public int CloseRangeShotsRecentTwoTurns => CloseRangeShotsLastTurn + CloseRangeShotsThisTurn;

    public static ChronoArkCombatTracker For(Player player) => Table.GetOrCreateValue(player);

    public void ResetForCombat()
    {
        _cardSuits.Clear();
        _playedSuitHistory.Clear();
        CloseRangeShotsLastTurn = 0;
        CloseRangeShotsThisTurn = 0;
        CardsPlayedThisTurn = 0;
        SolarWindUnlockedThisTurn = false;
    }

    public void OnTurnStarted()
    {
        CloseRangeShotsLastTurn = CloseRangeShotsThisTurn;
        CloseRangeShotsThisTurn = 0;
        CardsPlayedThisTurn = 0;
        SolarWindUnlockedThisTurn = false;
    }

    public void UnlockSolarWindThisTurn() => SolarWindUnlockedThisTurn = true;

    public void RefreshHandSuitsIfHoldingShowdown(Player player)
    {
        var hand = player.PlayerCombatState?.Hand?.Cards;
        if (hand == null || !hand.Any(c => c is LucyShowdown))
            return;

        var rng = player.RunState.Rng.CombatCardSelection;
        foreach (var card in hand)
        {
            if (!_cardSuits.ContainsKey(card))
            {
                _cardSuits[card] = (PokerSuit)rng.NextInt(0, 3);
            }
        }
    }

    public void RecordCardPlayed(Player player, CardModel card)
    {
        CardsPlayedThisTurn++;

        if (card is JohanCloseRangeShot)
        {
            CloseRangeShotsThisTurn++;
        }

        if (card is LucyShowdown)
            return;

        RefreshHandSuitsIfHoldingShowdown(player);
        if (_cardSuits.TryGetValue(card, out var suit))
        {
            _playedSuitHistory.Add(suit);
        }
        else if (player.PlayerCombatState?.Hand?.Cards.Any(c => c is LucyShowdown) == true)
        {
            var fallback = (PokerSuit)player.RunState.Rng.CombatCardSelection.NextInt(0, 3);
            _playedSuitHistory.Add(fallback);
        }
    }

    public IReadOnlyList<PokerSuit> GetLastPlayedSuits(int maxCount)
    {
        if (_playedSuitHistory.Count == 0 || maxCount <= 0)
            return [];

        var take = Math.Min(maxCount, _playedSuitHistory.Count);
        return _playedSuitHistory.Skip(_playedSuitHistory.Count - take).ToList();
    }
}
