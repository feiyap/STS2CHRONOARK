using ChronoArk.Cards.MistyGarden;
using ChronoArk.Enchantments;
using ChronoArk.Investigators;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>嘲讽：存活时，攻击牌无法指定其他非嘲讽敌人。</summary>
[RegisterPower]
public sealed class TauntPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(TauntPower), "metallicize");
}

/// <summary>三叠草刺猬：受到的伤害减少 50%，每受到 1 次伤害减少 1 层（受 2 次伤害后解除）。</summary>
[RegisterPower]
public sealed class TripleHedgehogPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(TripleHedgehogPower), "plated_armor");

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (target != Owner || Amount <= 0)
            return 1m;

        return 0.5m;
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || result.TotalDamage <= 0 || Amount <= 0)
            return;

        await PowerCmd.Decrement(this);
    }
}

/// <summary>一杯热茶：下次受到攻击伤害时，将本次造成伤害的 50% 转化为治疗攻击者，触发后解除。</summary>
[RegisterPower]
public sealed class HotTeaPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(HotTeaPower), "regeneration");

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || result.TotalDamage <= 0 || dealer == null || dealer.IsDead)
            return;

        var healAmount = Math.Max(1, (int)Math.Ceiling(result.TotalDamage * 0.5m));
        Flash();

        if (dealer.Player != null && ChronoArkPartyService.GetNecklace(dealer.Player) != null)
        {
            await ChronoArkPartyService.HealLowestInvestigatorAsync(choiceContext, dealer.Player, healAmount);
        }
        else
        {
            await CreatureCmd.Heal(dealer, healAmount);
        }

        if (Owner.IsAlive && Owner.HasPower<HotTeaPower>())
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>嘎吱响的木关节（木匠人偶被动）：每当玩家从手中打出牌时增加 1 层，每层使其受到的伤害增加 25%。</summary>
[RegisterPower]
public sealed class CreakingJointsPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(CreakingJointsPower), "vulnerable");

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (target != Owner || Amount <= 0)
            return 1m;

        return 1m + 0.25m * Amount;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!cardPlay.IsLastInSeries || cardPlay.Card.Owner?.Creature.Side == Owner.Side)
            return;

        await PowerCmd.Apply<CreakingJointsPower>(choiceContext, Owner, 1m, Owner, null);
    }
}

/// <summary>绝对防御（呼吸的铠甲被动）：每回合首次受到的攻击伤害固定降为 1 点并消耗 1 层。</summary>
[RegisterPower]
public sealed class AbsoluteDefensePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(AbsoluteDefensePower), "intangible");

    public override decimal ModifyDamageCap(
        Creature? target,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (target != Owner || Amount <= 0 || !props.IsPoweredAttack())
            return decimal.MaxValue;

        return 1m;
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || Amount <= 0 || !props.IsPoweredAttack())
            return;

        Flash();
        await PowerCmd.Decrement(this);
    }
}

/// <summary>出血：痛苦减益，回合开始受到等同于层数的伤害，随后层数 -1。</summary>
[RegisterPower]
public sealed class BleedPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(BleedPower), "poison");

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != Owner.Side || Amount <= 0 || Owner.IsDead)
            return;

        Flash();
        await CreatureCmd.Damage(
            choiceContext,
            Owner,
            Amount,
            ValueProp.Unblockable | ValueProp.Unpowered,
            null,
            null);

        await PowerCmd.Decrement(this);
    }
}

/// <summary>残暴的痛苦（魔女诅咒）：每层每回合开始造成 3 点无视格挡伤害（上限 10 层）。</summary>
[RegisterPower]
public sealed class CruelPainPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(CruelPainPower), "poison");

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (power == this && Amount > 10)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, 10 - Amount, Owner, null);
        }
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != Owner.Side || Amount <= 0 || Owner.IsDead)
            return;

        Flash();
        await CreatureCmd.Damage(
            choiceContext,
            Owner,
            Amount * 3,
            ValueProp.Unblockable | ValueProp.Unpowered,
            null,
            null);
    }
}

/// <summary>腐烂的食物（厨房女仆）：攻击伤害 -35%，治疗效果 -50%，受到治疗后立即解除。</summary>
[RegisterPower]
public sealed class RottenFoodPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(RottenFoodPower), "weak");

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack())
            return 1m;

        return 0.65m;
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Owner && delta > 0m)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>粉碎强化（石魔增益）：每层使「粉碎」伤害提升 25%（上限 5 层）。</summary>
[RegisterPower]
public sealed class CrushingBoostPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(CrushingBoostPower), "strength");

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (power == this && Amount > 5)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, 5 - Amount, Owner, null);
        }
    }
}

/// <summary>石魔被动「模块」：回合开始为手牌附加「粉碎模块」与「强化模块」，回合结束检测是否残留粉碎模块。</summary>
[RegisterPower]
public sealed class GolemModulePower : ModPowerTemplate
{
    private readonly HashSet<CardModel> _crushingCards = [];
    private readonly HashSet<CardModel> _enhanceCards = [];
    private readonly HashSet<CardModel> _tempEnchantedCards = [];

    public bool CrushingTriggeredForNextTurn { get; private set; }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(GolemModulePower), "metallicize");

    public void ConsumeCrushingFlag()
    {
        CrushingTriggeredForNextTurn = false;
    }

    public override Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player)
            return Task.CompletedTask;

        ClearTemporaryModules();

        var player = combatState.Players.FirstOrDefault(p => p.Creature.IsAlive);
        var hand = player?.PlayerCombatState?.Hand?.Cards.ToList();
        if (player == null || hand == null || hand.Count < 2)
            return Task.CompletedTask;

        var rng = player.RunState.Rng.CombatCardSelection;
        for (var i = hand.Count - 1; i > 0; i--)
        {
            var j = rng.NextInt(0, i + 1);
            (hand[i], hand[j]) = (hand[j], hand[i]);
        }

        var crushingCount = hand.Count >= 3 ? 2 : 1;
        for (var i = 0; i < crushingCount && i < hand.Count; i++)
        {
            var card = hand[i];
            _crushingCards.Add(card);
            if (card.Enchantment == null)
            {
                CardCmd.Enchant<CrushingModuleEnchantment>(card, 1m);
                _tempEnchantedCards.Add(card);
            }
        }

        if (crushingCount < hand.Count)
        {
            var enhanceCard = hand[crushingCount];
            _enhanceCards.Add(enhanceCard);
            if (enhanceCard.Enchantment == null)
            {
                CardCmd.Enchant<EnhanceModuleEnchantment>(enhanceCard, 1m);
                _tempEnchantedCards.Add(enhanceCard);
            }
        }

        Flash();
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        _crushingCards.Remove(card);

        if (_enhanceCards.Remove(card) && card.Owner != null && card.CombatState != null)
        {
            var pool = card.Owner.Character.CardPool
                .GetUnlockedCards(card.Owner.UnlockState, card.Owner.RunState.CardMultiplayerConstraint)
                .Where(c => c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
                .ToList();

            if (pool.Count > 0)
            {
                var rng = card.Owner.RunState.Rng.CombatCardGeneration;
                var choices = new List<CardModel>();
                for (var i = 0; i < 3; i++)
                {
                    var picked = rng.NextItem(pool);
                    if (picked != null)
                    {
                        var copy = card.CombatState.CreateCard(picked, card.Owner);
                        copy.EnergyCost.AddThisCombat(-1);
                        choices.Add(copy);
                    }
                }

                if (choices.Count > 0)
                {
                    var selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, choices, card.Owner, canSkip: true);
                    if (selected != null)
                    {
                        await CardPileCmd.AddGeneratedCardToCombat(selected, PileType.Hand, card.Owner);
                    }
                }
            }
        }
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player)
            return Task.CompletedTask;

        // 检查回合结束时是否仍有带「粉碎模块」的牌留在手牌中。
        var remainedInHand = _crushingCards.Any(c => c.Pile?.Type == PileType.Hand);
        if (remainedInHand)
        {
            CrushingTriggeredForNextTurn = true;
            Flash();
        }

        ClearTemporaryModules();
        return Task.CompletedTask;
    }

    private void ClearTemporaryModules()
    {
        foreach (var card in _tempEnchantedCards)
        {
            if (card.Enchantment is CrushingModuleEnchantment or EnhanceModuleEnchantment)
            {
                CardCmd.ClearEnchantment(card);
            }
        }

        _tempEnchantedCards.Clear();
        _crushingCards.Clear();
        _enhanceCards.Clear();
    }
}

/// <summary>舞动的草叶（多尔希爵士）：每打出 1 张牌受到 Amount 点反伤；受「保护舞动的草叶」保护时免疫并抽牌回能。</summary>
[RegisterPower]
public sealed class DancingGrassPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(DancingGrassPower), "thorns");

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature != Owner || !cardPlay.IsLastInSeries || Amount <= 0)
            return;

        if (cardPlay.Card is ProtectDancingGrassCard)
            return;

        var shield = Owner.Powers.OfType<ProtectDancingGrassPower>().FirstOrDefault();
        if (shield != null && shield.Amount > 0)
        {
            shield.Flash();
            await PowerCmd.Decrement(shield);
            if (Owner.Player != null)
            {
                await CardPileCmd.Draw(choiceContext, 1m, Owner.Player);
                await PlayerCmd.GainEnergy(1m, Owner.Player);
            }
            return;
        }

        Flash();
        var dealer = Owner.CombatState?.HittableEnemies.FirstOrDefault(e => e.IsAlive);
        await CreatureCmd.Damage(
            choiceContext,
            Owner,
            Amount,
            ValueProp.Unblockable | ValueProp.Unpowered,
            dealer,
            null,
            null);
    }
}

/// <summary>保护舞动的草叶：本回合免疫「舞动的草叶」反伤，并在剩余次数内触发抽 1 牌 + 回 1 能量。</summary>
[RegisterPower]
public sealed class ProtectDancingGrassPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(ProtectDancingGrassPower), "blur");

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != Owner.Side)
            return;

        await PowerCmd.Remove(this);
    }
}
