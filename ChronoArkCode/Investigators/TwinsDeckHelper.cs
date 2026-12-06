using System.Runtime.CompilerServices;
using ChronoArk.Cards;
using ChronoArk.Cards.Helia;
using ChronoArk.Cards.Selena;
using ChronoArk.Enchantments;
using ChronoArk.Monsters.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace ChronoArk.Investigators;

/// <summary>
/// 双子（海拉 & 赛琳娜）专属机制公共服务：
/// - 有效堆中耗能计算（原耗能 + 先天星辉 + 星辉附魔 + 兜底/临时星辉）；
/// - 抽牌堆顶/底查看与置顶、弃牌堆顶读取；
/// - 相邻调查员查询（供「月光之环」）；
/// - 手牌中「太阳之泪」与「月亮之泪」相邻自动合成「带食月落」；
/// - 痛苦减益判定（供「太阳风」当回合解锁）。
/// </summary>
public static class TwinsDeckHelper
{
    private static readonly ConditionalWeakTable<CardModel, StarlightExtraBox> ExtraStarlight = new();
    private static readonly ConditionalWeakTable<CardModel, StarlightExtraBox> TempUntilDrawStarlight = new();
    private static bool _fusingTears;

    private sealed class StarlightExtraBox
    {
        public int Bonus;
    }

    /// <summary>
    /// 计算卡牌位于抽牌堆/弃牌堆时的「有效耗能」（包含先天星辉与星辉附魔；X 费基础计 0）。
    /// </summary>
    public static int GetEffectiveDeckCost(CardModel? card)
    {
        if (card == null)
            return 0;

        var baseCost = card.EnergyCost.CostsX ? 0 : Math.Max(0, card.EnergyCost.GetResolved());
        var innate = card is ChronoArkCardBase ca ? ca.InnateStarlightBonus : 0;
        var enchant = card.Enchantment is StarlightEnchantment star ? Math.Max(0, star.Amount) : 0;
        var extra = ExtraStarlight.TryGetValue(card, out var box) ? Math.Max(0, box.Bonus) : 0;
        var temp = TempUntilDrawStarlight.TryGetValue(card, out var tbox) ? Math.Max(0, tbox.Bonus) : 0;

        return baseCost + innate + enchant + extra + temp;
    }

    /// <summary>
    /// 为目标卡牌赋予「星辉 X」：
    /// - 若卡牌尚无附魔或已有「星辉」，直接附魔/叠加 <see cref="StarlightEnchantment" /> 以便玩家在牌面直观看见；
    /// - 若卡牌已有其他附魔，写入兜底星辉计数确保不丢失效果；
    /// - 若 <paramref name="untilDrawn" /> 为 true（如「明日之星」），则在抽入手牌时自动清除该临时星辉层数。
    /// </summary>
    public static void GrantStarlight(CardModel card, int amount, bool untilDrawn = false)
    {
        if (amount <= 0)
            return;

        if (untilDrawn)
        {
            var box = TempUntilDrawStarlight.GetOrCreateValue(card);
            box.Bonus += amount;
            return;
        }

        if (card.Enchantment == null || card.Enchantment is StarlightEnchantment)
        {
            var applied = CardCmd.Enchant<StarlightEnchantment>(card, amount);
            if (applied != null)
                return;
        }

        var extra = ExtraStarlight.GetOrCreateValue(card);
        extra.Bonus += amount;
    }

    /// <summary>抽入手牌时清除「直到抽取前」的临时星辉（如「明日之星」）。</summary>
    public static void OnCardDrawn(CardModel card)
    {
        if (TempUntilDrawStarlight.TryGetValue(card, out var box))
        {
            box.Bonus = 0;
        }
    }

    /// <summary>获取抽牌堆顶部最多 <paramref name="count" /> 张牌（索引 0 为最顶牌）。</summary>
    public static List<CardModel> GetDrawPileTop(Player player, int count)
    {
        var cards = player.PlayerCombatState?.DrawPile?.Cards;
        if (cards == null || cards.Count == 0 || count <= 0)
            return [];

        return cards.Take(count).ToList();
    }

    /// <summary>获取抽牌堆底部最多 <paramref name="count" /> 张牌。</summary>
    public static List<CardModel> GetDrawPileBottom(Player player, int count)
    {
        var cards = player.PlayerCombatState?.DrawPile?.Cards;
        if (cards == null || cards.Count == 0 || count <= 0)
            return [];

        return cards.TakeLast(count).Reverse().ToList();
    }

    /// <summary>获取弃牌堆顶部（最近进入弃牌堆的 1 张牌）。</summary>
    public static CardModel? GetDiscardPileTop(Player player)
    {
        var cards = player.PlayerCombatState?.DiscardPile?.Cards;
        if (cards == null || cards.Count == 0)
            return null;

        return cards[^1];
    }

    /// <summary>将指定卡牌移动至抽牌堆最上方。</summary>
    public static async Task MoveToTopOfDrawPileAsync(CardModel card)
    {
        await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top);
    }

    /// <summary>从指定候选列表选择 1 张牌（复用 STS2 原生 SimpleGrid 选牌界面）。</summary>
    public static async Task<CardModel?> ChooseOneFromListAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        IReadOnlyList<CardModel> candidates,
        LocString prompt)
    {
        if (candidates.Count == 0)
            return null;

        if (candidates.Count == 1)
            return candidates[0];

        var prefs = new CardSelectorPrefs(prompt, 1);
        return (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, player, prefs)).FirstOrDefault();
    }

    /// <summary>
    /// 翻开并展示抽牌堆顶或弃牌堆顶的牌给玩家查看，等待玩家点击确认按钮后再继续触发后续效果。
    /// 若待翻开的列表为空则直接返回，不弹出空窗口。
    /// </summary>
    public static async Task RevealCardsAndConfirmAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        IReadOnlyList<CardModel> revealedCards,
        LocString prompt)
    {
        if (revealedCards.Count == 0)
            return;

        var prefs = new CardSelectorPrefs(prompt, minCount: 0, maxCount: 0)
        {
            RequireManualConfirmation = true
        };
        await CardSelectCmd.FromSimpleGrid(choiceContext, revealedCards, player, prefs);
    }

    /// <summary>构造翻开抽牌堆顶单张牌的确认提示文本（附有效耗能）。</summary>
    public static LocString MakeRevealDrawTopPrompt(int effectiveCost)
    {
        var loc = new LocString("cards", "CHRONO_ARK_TWINS_REVEAL_DRAW_TOP");
        loc.Add("Cost", effectiveCost);
        return loc;
    }

    /// <summary>构造翻开抽牌堆顶单张牌的确认提示文本（附持有者名称，供「星风」）。</summary>
    public static LocString MakeRevealDrawTopOwnerPrompt(string ownerName)
    {
        var loc = new LocString("cards", "CHRONO_ARK_TWINS_REVEAL_DRAW_TOP_OWNER");
        loc.Add("OwnerName", ownerName);
        return loc;
    }

    /// <summary>构造翻开抽牌堆顶多张牌的确认提示文本（附张数与有效耗能摘要）。</summary>
    public static LocString MakeRevealDrawTopMultiPrompt(int count, string detail)
    {
        var loc = new LocString("cards", "CHRONO_ARK_TWINS_REVEAL_DRAW_TOP_MULTI");
        loc.Add("Count", count);
        loc.Add("Detail", detail);
        return loc;
    }

    /// <summary>构造翻开弃牌堆顶单张牌的确认提示文本（附有效耗能）。</summary>
    public static LocString MakeRevealDiscardTopPrompt(int effectiveCost)
    {
        var loc = new LocString("cards", "CHRONO_ARK_TWINS_REVEAL_DISCARD_TOP");
        loc.Add("Cost", effectiveCost);
        return loc;
    }

    /// <summary>为「月光之环」解析目标调查员两侧相邻的存活调查员 Pet；若仅 2 名存活调查员则取另一人。</summary>
    public static List<Creature> GetAdjacentInvestigators(Player player, Creature? centerTarget)
    {
        var alivePets = ChronoArkPartyService.GetAlivePetCreatures(player).ToList();
        if (alivePets.Count == 0)
            return [];

        if (centerTarget == null)
            return alivePets.Take(1).ToList();

        var idx = alivePets.IndexOf(centerTarget);
        if (idx < 0)
            return alivePets.Take(1).ToList();

        var result = new List<Creature>();
        if (idx - 1 >= 0)
            result.Add(alivePets[idx - 1]);
        if (idx + 1 < alivePets.Count)
            result.Add(alivePets[idx + 1]);

        if (result.Count == 0 && alivePets.Count == 1)
            result.Add(alivePets[0]);

        return result;
    }

    /// <summary>判断某能力是否属于「痛苦减益」（供海拉「太阳风」在手牌时触发本回合解锁）。</summary>
    public static bool IsPainDebuff(PowerModel power)
    {
        if (power is SolarFlamePower or BurnPower or BleedPower or CruelPainPower or PoisonPower)
            return true;

        var name = power.GetType().Name;
        return power.Type == PowerType.Debuff
            && (name.Contains("Poison", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Doom", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Bleed", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Burn", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 检测手牌中是否存在彼此相邻的「太阳之泪」与「月亮之泪」；
    /// 若相邻则立刻放逐二者，并按当前存活调查员人数在抽牌堆顶各生成 1 张对应持有者的「带食月落」。
    /// </summary>
    public static async Task CheckAdjacentTearsFusionAsync(PlayerChoiceContext choiceContext, Player player)
    {
        if (_fusingTears)
            return;

        var hand = player.PlayerCombatState?.Hand?.Cards;
        var combatState = player.Creature?.CombatState;
        if (hand == null || hand.Count < 2 || combatState == null)
            return;

        HeliaTearsOfTheSun? sunTear = null;
        SelenaTearsOfTheMoon? moonTear = null;

        for (var i = 0; i < hand.Count - 1; i++)
        {
            if (hand[i] is HeliaTearsOfTheSun s1 && hand[i + 1] is SelenaTearsOfTheMoon m1)
            {
                sunTear = s1;
                moonTear = m1;
                break;
            }

            if (hand[i] is SelenaTearsOfTheMoon m2 && hand[i + 1] is HeliaTearsOfTheSun s2)
            {
                sunTear = s2;
                moonTear = m2;
                break;
            }
        }

        if (sunTear == null || moonTear == null)
            return;

        _fusingTears = true;
        try
        {
            var upgradeGenerated = sunTear.IsUpgraded || moonTear.IsUpgraded;
            await CardCmd.Exhaust(choiceContext, sunTear);
            await CardCmd.Exhaust(choiceContext, moonTear);

            var alivePets = ChronoArkPartyService.GetAlivePetCreatures(player);
            if (alivePets.Count > 0)
            {
                // 倒序置顶使最前位队员（海拉/1号位）的带食月落排在抽牌堆最顶端。
                for (var i = alivePets.Count - 1; i >= 0; i--)
                {
                    var pet = alivePets[i];
                    var selenerion = combatState.CreateCard<TwinsSelenerion>(player);
                    if (upgradeGenerated)
                    {
                        selenerion.UpgradeInternal();
                    }

                    if (pet.Monster is InvestigatorPetMonsterBase inv)
                    {
                        CardOwnerService.BindOwner(selenerion, inv.InvestigatorId);
                    }

                    await CardPileCmd.AddGeneratedCardToCombat(selenerion, PileType.Draw, player, CardPilePosition.Top);
                }
            }
            else
            {
                var selenerion = combatState.CreateCard<TwinsSelenerion>(player);
                if (upgradeGenerated)
                {
                    selenerion.UpgradeInternal();
                }

                await CardPileCmd.AddGeneratedCardToCombat(selenerion, PileType.Draw, player, CardPilePosition.Top);
            }
        }
        finally
        {
            _fusingTears = false;
        }
    }
}
