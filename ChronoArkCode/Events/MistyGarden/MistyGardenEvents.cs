using ChronoArk.Acts;
using ChronoArk.Assets;
using ChronoArk.Encounters.MistyGarden;
using ChronoArk.Investigators;
using ChronoArk.Relics.MistyGarden;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Events.MistyGarden;

internal static class MistyEventHelper
{
    public static async Task HealPartyOrPlayerAsync(Player player, decimal ratio, int fallbackFlatHeal)
    {
        var necklace = ChronoArkPartyService.GetNecklace(player);
        if (necklace != null && necklace.PartyData.Members.Count > 0)
        {
            foreach (var m in necklace.PartyData.Members.Where(m => !m.IsDead))
            {
                var amount = Math.Max(1, (int)Math.Ceiling(m.MaxHp * ratio));
                m.ApplyHeal(amount);
            }
            necklace.SyncSerializedState();
        }
        else
        {
            await CreatureCmd.Heal(player.Creature, fallbackFlatHeal);
        }
    }

    public static async Task DamagePartyOrPlayerAsync(Player player, decimal ratio, int fallbackDamage)
    {
        var necklace = ChronoArkPartyService.GetNecklace(player);
        if (necklace != null && necklace.PartyData.Members.Any(m => !m.IsDead))
        {
            foreach (var m in necklace.PartyData.Members.Where(m => !m.IsDead))
            {
                var loss = Math.Max(1, (int)Math.Floor(m.MaxHp * ratio));
                m.ApplyDamage(loss);
            }
            necklace.SyncSerializedState();

            if (necklace.PartyData.Members.All(m => m.IsDead))
            {
                await CreatureCmd.Kill(player.Creature);
            }
        }
        else
        {
            await CreatureCmd.Damage(
                new ThrowingPlayerChoiceContext(),
                player.Creature,
                fallbackDamage,
                ValueProp.Unblockable | ValueProp.Unpowered,
                null,
                null);
        }
    }
}

/// <summary>
/// 1. 埋剑圣地：
/// - 拔出森林之剑：获得遗物「森林之剑」（战初力量+1），并将当前关底 Boss 替换为「多尔希爵士」（战胜后升级为「真正的森林之剑」）；
/// - 向圣剑祈祷：自选升级 1 张牌；
/// - 离开。
/// </summary>
[RegisterActEvent(typeof(MistyGardenAct))]
public sealed class MistyBuriedSwordEvent : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => ChronoArkAssetHelper.Event(nameof(MistyBuriedSwordEvent), "sunken_statue");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>();
        if (Owner != null && !Owner.Relics.Any(r => r is ForestSwordRelic or TrueForestSwordRelic))
        {
            options.Add(CreateModRelicOption<ForestSwordRelic>(OnPullSword));
        }

        options.Add(new EventOption(this, OnPray, InitialOptionKey("PRAY")));
        options.Add(new EventOption(this, OnLeave, InitialOptionKey("LEAVE")));
        return options;
    }

    private async Task OnPullSword()
    {
        if (Owner != null)
        {
            await RelicCmd.Obtain(ModelDb.Relic<ForestSwordRelic>().ToMutable(), Owner);
            Owner.RunState.Act.SetBossEncounter(ModelDb.Encounter<SirDorchiBossEncounter>());
        }

        SetEventFinished(PageDescription("PULL_SWORD"));
    }

    private async Task OnPray()
    {
        if (Owner != null)
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1);
            var selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
            foreach (var card in selected)
            {
                CardCmd.Upgrade(card);
            }
        }

        SetEventFinished(PageDescription("PRAY"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

/// <summary>
/// 2. 侍女的宿舍（厨房女仆事件战斗）：
/// - 推门搜查：触发「厨房女仆」事件战斗，胜利获得 50 金币 + 1 件随机遗物；
/// - 悄悄拿走补给品：全队回复 20% 生命，加入 1 张「疑虑」诅咒；
/// - 离开。
/// </summary>
[RegisterActEvent(typeof(MistyGardenAct))]
public sealed class MistyMaidDormitoryEvent : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => ChronoArkAssetHelper.Event(nameof(MistyMaidDormitoryEvent), "unrest_site");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, OnSearch, InitialOptionKey("SEARCH")),
        new EventOption(this, OnStealSupplies, InitialOptionKey("SUPPLIES"), HoverTipFactory.FromCardWithCardHoverTips<Doubt>()),
        new EventOption(this, OnLeave, InitialOptionKey("LEAVE"))
    ];

    private Task OnSearch()
    {
        if (Owner != null)
        {
            EnterCombatWithoutExitingEvent<KitchenMaidEventEncounter>(
                [new GoldReward(50, Owner), new RelicReward(Owner)],
                shouldResumeAfterCombat: false);
        }
        return Task.CompletedTask;
    }

    private async Task OnStealSupplies()
    {
        if (Owner != null)
        {
            await MistyEventHelper.HealPartyOrPlayerAsync(Owner, 0.20m, 15);
            await CardPileCmd.AddCurseToDeck<Doubt>(Owner);
        }
        SetEventFinished(PageDescription("SUPPLIES"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

/// <summary>
/// 3. 神秘坛子：投入药水换遗物 / 投入 65 金币换遗物 / 移除 1 张牌换 55 金币 / 离开。
/// </summary>
[RegisterActEvent(typeof(MistyGardenAct))]
public sealed class MistyMysteryJarEvent : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => ChronoArkAssetHelper.Event(nameof(MistyMysteryJarEvent), "whispering_hollow");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>();
        if (Owner != null && Owner.Potions.Any())
        {
            options.Add(new EventOption(this, OnOfferPotion, InitialOptionKey("POTION")));
        }

        if (Owner != null && Owner.Gold >= 65)
        {
            options.Add(new EventOption(this, OnOfferGold, InitialOptionKey("GOLD")));
        }

        options.Add(new EventOption(this, OnOfferCard, InitialOptionKey("CARD")));
        options.Add(new EventOption(this, OnLeave, InitialOptionKey("LEAVE")));
        return options;
    }

    private async Task OnOfferPotion()
    {
        if (Owner != null)
        {
            var potion = Owner.Potions.FirstOrDefault();
            if (potion != null)
            {
                await PotionCmd.Discard(potion);
                var relic = RelicFactory.PullNextRelicFromFront(Owner, Rng);
                await RelicCmd.Obtain(relic.ToMutable(), Owner);
            }
        }
        SetEventFinished(PageDescription("POTION"));
    }

    private async Task OnOfferGold()
    {
        if (Owner != null && Owner.Gold >= 65)
        {
            await PlayerCmd.LoseGold(65, Owner, GoldLossType.Spent);
            var relic = RelicFactory.PullNextRelicFromFront(Owner, Rng);
            await RelicCmd.Obtain(relic.ToMutable(), Owner);
        }
        SetEventFinished(PageDescription("GOLD"));
    }

    private async Task OnOfferCard()
    {
        if (Owner != null)
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1);
            var selected = await CardSelectCmd.FromDeckForRemoval(Owner, prefs);
            foreach (var card in selected)
            {
                await CardPileCmd.RemoveFromDeck(card);
            }
            await PlayerCmd.GainGold(55, Owner);
        }
        SetEventFinished(PageDescription("CARD"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

/// <summary>
/// 4. 血液银行：抽取血液换 110 金币 / 大额献血换 1 件稀有遗物 / 离开。
/// </summary>
[RegisterActEvent(typeof(MistyGardenAct))]
public sealed class MistyBloodBankEvent : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => ChronoArkAssetHelper.Event(nameof(MistyBloodBankEvent), "wellspring");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, OnDonateGold, InitialOptionKey("DONATE_GOLD")),
        new EventOption(this, OnDonateRelic, InitialOptionKey("DONATE_RELIC")),
        new EventOption(this, OnLeave, InitialOptionKey("LEAVE"))
    ];

    private async Task OnDonateGold()
    {
        if (Owner != null)
        {
            await MistyEventHelper.DamagePartyOrPlayerAsync(Owner, 0.20m, 12);
            await PlayerCmd.GainGold(110, Owner);
        }
        SetEventFinished(PageDescription("DONATE_GOLD"));
    }

    private async Task OnDonateRelic()
    {
        if (Owner != null)
        {
            await MistyEventHelper.DamagePartyOrPlayerAsync(Owner, 0.35m, 22);
            var relic = RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Rare);
            await RelicCmd.Obtain(relic.ToMutable(), Owner);
        }
        SetEventFinished(PageDescription("DONATE_RELIC"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

/// <summary>
/// 5. 许愿泉水：投 50 金币随机升 2 牌 / 投 50 金币得 1 遗物 / 饮用泉水复活并回复 50% 生命 / 离开。
/// </summary>
[RegisterActEvent(typeof(MistyGardenAct))]
public sealed class MistyWishingFountainEvent : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => ChronoArkAssetHelper.Event(nameof(MistyWishingFountainEvent), "sapphire_seed");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>();
        if (Owner != null && Owner.Gold >= 50)
        {
            options.Add(new EventOption(this, OnWishPower, InitialOptionKey("WISH_POWER")));
            options.Add(new EventOption(this, OnWishWealth, InitialOptionKey("WISH_WEALTH")));
        }

        options.Add(new EventOption(this, OnDrink, InitialOptionKey("DRINK")));
        options.Add(new EventOption(this, OnLeave, InitialOptionKey("LEAVE")));
        return options;
    }

    private async Task OnWishPower()
    {
        if (Owner != null && Owner.Gold >= 50)
        {
            await PlayerCmd.LoseGold(50, Owner, GoldLossType.Spent);
            var upgradable = Owner.Deck.Cards.Where(c => c.IsUpgradable).ToList();
            var rng = Owner.RunState.Rng.Niche;
            for (var i = 0; i < 2 && upgradable.Count > 0; i++)
            {
                var picked = rng.NextItem(upgradable);
                if (picked != null)
                {
                    CardCmd.Upgrade(picked);
                    upgradable.Remove(picked);
                }
            }
        }
        SetEventFinished(PageDescription("WISH_POWER"));
    }

    private async Task OnWishWealth()
    {
        if (Owner != null && Owner.Gold >= 50)
        {
            await PlayerCmd.LoseGold(50, Owner, GoldLossType.Spent);
            var relic = RelicFactory.PullNextRelicFromFront(Owner, Rng);
            await RelicCmd.Obtain(relic.ToMutable(), Owner);
        }
        SetEventFinished(PageDescription("WISH_WEALTH"));
    }

    private async Task OnDrink()
    {
        if (Owner != null)
        {
            if (ChronoArkPartyService.GetNecklace(Owner) != null)
            {
                ChronoArkPartyService.ReviveAllDead(Owner, 0.50m, alsoHealAliveMissing: true);
            }
            else
            {
                await CreatureCmd.Heal(Owner.Creature, (int)Math.Ceiling(Owner.Creature.MaxHp * 0.35m));
            }
        }
        SetEventFinished(PageDescription("DRINK"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

/// <summary>
/// 6. 简陋的铁匠铺：花 45 金币自选升级 2 张牌 / 为 1 张攻击牌附魔「锋利」 / 免费升级 1 张牌 / 离开。
/// </summary>
[RegisterActEvent(typeof(MistyGardenAct))]
public sealed class MistySimpleBlacksmithEvent : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => ChronoArkAssetHelper.Event(nameof(MistySimpleBlacksmithEvent), "wood_carvings");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>();
        if (Owner != null && Owner.Gold >= 45)
        {
            options.Add(new EventOption(this, OnForgeTwo, InitialOptionKey("FORGE_TWO")));
        }

        options.Add(new EventOption(this, OnEnchantSharp, InitialOptionKey("ENCHANT")));
        options.Add(new EventOption(this, OnFreePolish, InitialOptionKey("POLISH")));
        options.Add(new EventOption(this, OnLeave, InitialOptionKey("LEAVE")));
        return options;
    }

    private async Task OnForgeTwo()
    {
        if (Owner != null && Owner.Gold >= 45)
        {
            await PlayerCmd.LoseGold(45, Owner, GoldLossType.Spent);
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1, 2);
            var selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
            foreach (var card in selected)
            {
                CardCmd.Upgrade(card);
            }
        }
        SetEventFinished(PageDescription("FORGE_TWO"));
    }

    private async Task OnEnchantSharp()
    {
        if (Owner != null)
        {
            var sharp = ModelDb.Enchantment<Sharp>();
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1);
            var selected = await CardSelectCmd.FromDeckForEnchantment(
                Owner,
                sharp,
                2,
                c => c != null && c.Type == CardType.Attack,
                prefs);
            foreach (var card in selected)
            {
                CardCmd.Enchant<Sharp>(card, 2m);
            }
        }
        SetEventFinished(PageDescription("ENCHANT"));
    }

    private async Task OnFreePolish()
    {
        if (Owner != null)
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1);
            var selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
            foreach (var card in selected)
            {
                CardCmd.Upgrade(card);
            }
        }
        SetEventFinished(PageDescription("POLISH"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

/// <summary>
/// 7. 魔女的保险箱：强行撬锁（60% 稀有遗物 + 75 金币，40% 触发警报进战执事+女仆人偶仍得奖励）/ 拿外侧 45 金币 / 离开。
/// </summary>
[RegisterActEvent(typeof(MistyGardenAct))]
public sealed class MistyWitchSafeEvent : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => ChronoArkAssetHelper.Event(nameof(MistyWitchSafeEvent), "tablet_of_truth");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, OnPickLock, InitialOptionKey("PICK_LOCK")),
        new EventOption(this, OnTakeLooseGold, InitialOptionKey("LOOSE_GOLD")),
        new EventOption(this, OnLeave, InitialOptionKey("LEAVE"))
    ];

    private async Task OnPickLock()
    {
        if (Owner == null)
        {
            SetEventFinished(PageDescription("PICK_SUCCESS"));
            return;
        }

        var roll = Owner.RunState.Rng.Niche.NextDouble();
        if (roll < 0.60)
        {
            var relic = RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Rare);
            await RelicCmd.Obtain(relic.ToMutable(), Owner);
            await PlayerCmd.GainGold(75, Owner);
            SetEventFinished(PageDescription("PICK_SUCCESS"));
        }
        else
        {
            EnterCombatWithoutExitingEvent<MistyButlerMaidNormalEncounter>(
                [new GoldReward(75, Owner), new RelicReward(RelicRarity.Rare, Owner)],
                shouldResumeAfterCombat: false);
        }
    }

    private async Task OnTakeLooseGold()
    {
        if (Owner != null)
        {
            await PlayerCmd.GainGold(45, Owner);
        }
        SetEventFinished(PageDescription("LOOSE_GOLD"));
    }

    private Task OnLeave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}
