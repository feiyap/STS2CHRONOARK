using ChronoArk.Cards.Basic;
using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.UI;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Relics;

/// <summary>
/// 「露西的项链 / 露西的项链+」公共基类：
/// - 持久化保存整支调查团的血量、体力极限、濒死/阵亡状态与嘲讽权重；
/// - 拦截敌方对露西的未格挡攻击伤害并按嘲讽权重转移给存活调查员，全员阵亡时直接战败；
/// - 进入篝火时复活全体阵亡队员并恢复 10% 生命；
/// - 进入先古之民时复活全体阵亡队员并恢复 100%/80% 生命（按进阶），并触发队员招募（涅奥 2 名 / 其余先古 1 名，随机最多 4 选 1）；
/// - 非战斗或战后可右键点击遗物打开复活界面。
/// </summary>
public abstract class LucyNecklaceRelicBase : ModRelicTemplate
{
    private ChronoArkPartySaveData? _partyData;

    public abstract bool AllowLucyAsInvestigator { get; }

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        new HoverTip(
            new LocString("relics", "CHRONO_ARK_NECKLACE_TIP_PARTY.title"),
            new LocString("relics", "CHRONO_ARK_NECKLACE_TIP_PARTY.description")),
        new HoverTip(
            new LocString("relics", "CHRONO_ARK_NECKLACE_TIP_PAIN_GAUGE.title"),
            new LocString("relics", "CHRONO_ARK_NECKLACE_TIP_PAIN_GAUGE.description")),
        new HoverTip(
            new LocString("relics", "CHRONO_ARK_NECKLACE_TIP_REVIVE.title"),
            new LocString("relics", "CHRONO_ARK_NECKLACE_TIP_REVIVE.description"))
    ];

    [SavedProperty]
    public string SerializedPartyState
    {
        get => PartyData.Serialize();
        set => _partyData = ChronoArkPartySaveData.Deserialize(value);
    }

    [SavedProperty]
    public bool StarterDrawGranted { get; set; }

    public ChronoArkPartySaveData PartyData => _partyData ??= new ChronoArkPartySaveData();

    public void SyncSerializedState()
    {
        // 读取触发最新状态一致，无需额外 IO（STS2 存档会序列化 SerializedPartyState）。
        _ = SerializedPartyState;
    }

    public override Task AfterObtained()
    {
        // 露西初始技能改由涅奥完成选人后弹出「选择露西技能」界面选取发放。
        return Task.CompletedTask;
    }

    public override async Task BeforeCombatStart()
    {
        if (Owner != null)
        {
            // 兜底：若因跳层/调试未经过涅奥选人而尚未发放初始技能，进战前自动补发默认选中的露西技能。
            if (!StarterDrawGranted)
            {
                await ChronoArkPartyService.GrantLucyStarterDrawAsync(Owner, ChronoArkDlcHelper.GetEffectiveStarterDraw());
            }

            ChronoArkCombatTracker.For(Owner).ResetForCombat();
            ChronoArkPartyService.ClearEnemyAttackTargets();
            await ChronoArkPartyService.SpawnCombatPetsAsync(Owner);
        }
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (Owner != null)
        {
            ChronoArkPartyService.ClearEnemyAttackTargets();
            await ChronoArkPartyService.RestoreAllAliveToPainGaugeAsync(Owner);
        }
    }

    public override async Task AfterCombatVictoryEarly(CombatRoom room)
    {
        // 幂等兜底：若任一战斗流程绕过了 AfterCombatEnd，确保胜利存档前仍将存活调查员的剩余体力极限全部回复为血量。
        if (Owner != null)
        {
            await ChronoArkPartyService.RestoreAllAliveToPainGaugeAsync(Owner);
        }
    }

    public override Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (Owner != null && side == CombatSide.Player)
        {
            ChronoArkPartyService.ClearEnemyAttackTargets();
            var tracker = ChronoArkCombatTracker.For(Owner);
            tracker.OnTurnStarted();
            tracker.RefreshHandSuitsIfHoldingShowdown(Owner);
        }

        return Task.CompletedTask;
    }

    public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (Owner != null && card.Owner == Owner)
        {
            ChronoArkCombatTracker.For(Owner).RefreshHandSuitsIfHoldingShowdown(Owner);
        }

        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner != null && cardPlay.Card.Owner == Owner)
        {
            ChronoArkCombatTracker.For(Owner).RecordCardPlayed(Owner, cardPlay.Card);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (Owner == null || power.Owner != Owner.Creature || amount == 0m)
            return;

        await ChronoArkPartyService.SyncLucyPowerDeltaToPetsAsync(choiceContext, Owner, power, amount);
    }

    /// <summary>
    /// 敌方攻击露西时，按存活调查员的嘲讽权重将攻击直接转移至随机调查员 Pet（优先消耗该调查员的格挡，再扣其血条）。
    /// </summary>
    public override Creature? ModifyPreBlockDamageTarget(
        Creature originalTarget,
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer)
    {
        if (Owner == null || originalTarget != Owner.Creature || amount <= 0m)
            return target;

        if (dealer == null || dealer.Side == originalTarget.Side)
            return target;

        var chosenPet = ChronoArkPartyService.PickAlivePetByTauntWeight(Owner, Owner.RunState.Rng.CombatTargets);
        if (chosenPet != null)
        {
            ChronoArkPartyService.RecordEnemyAttackTarget(dealer, chosenPet);
            Flash();
            return chosenPet;
        }

        return target;
    }

    /// <summary>
    /// 若已招募调查员全部阵亡，敌方攻击穿透至露西时直接致死判定战败。
    /// </summary>
    public override decimal ModifyHpLostBeforeOsty(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (Owner == null || target != Owner.Creature || amount <= 0m)
            return amount;

        if (dealer == null || dealer.Side == target.Side)
            return amount;

        if (PartyData.Members.Count > 0 && PartyData.Members.All(m => m.IsDead))
        {
            Flash();
            return Math.Max(amount, Owner.Creature.CurrentHp);
        }

        return amount;
    }

    public override Task AfterRoomEntered(AbstractRoom room)
    {
        if (Owner == null)
            return Task.CompletedTask;

        if (room is RestSiteRoom)
        {
            // 进入篝火时全体死亡队员立即复活并恢复 10% 血量。
            ChronoArkPartyService.ReviveAllDead(Owner, 0.10m, alsoHealAliveMissing: false);
            Flash();
            return Task.CompletedTask;
        }

        if (room is EventRoom { CanonicalEvent: AncientEventModel ancient })
        {
            // 进入先古之民时全体死亡队员立即复活并恢复 100%/80% 血量（依据 WearyTraveler 进阶）。
            var ratio = RunManager.Instance.HasAscension(AscensionLevel.WearyTraveler) ? 0.80m : 1.00m;
            ChronoArkPartyService.ReviveAllDead(Owner, ratio, alsoHealAliveMissing: true);

            var actIndex = Owner.RunState.CurrentActIndex;
            var isNeow = ancient is Neow;

            // 仅在涅奥（第 1 幕开局选 2 名 + 选露西技能）及第 2、3 幕先古之民（4 选 1）触发招募；第 4 幕及以上不再招募。
            if (!isNeow && actIndex is not (1 or 2))
                return Task.CompletedTask;

            var floorKey = $"{actIndex}:{Owner.RunState.TotalFloor}:{ancient.Id.Entry}";
            if (!PartyData.RecruitedAtFloors.Contains(floorKey))
            {
                PartyData.RecruitedAtFloors.Add(floorKey);
                SyncSerializedState();

                var alreadyIds = PartyData.Members.Select(m => m.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var pool = InvestigatorRegistry.GetRecruitableCandidates(AllowLucyAsInvestigator, alreadyIds, isNeow: isNeow).ToList();
                if (pool.Count > 0)
                {
                    if (isNeow)
                    {
                        InvestigatorSelectionOverlay.ShowNeowPartySelect(Owner, pool, 2);
                    }
                    else
                    {
                        var rng = Owner.RunState.Rng.Niche;
                        for (var i = pool.Count - 1; i > 0; i--)
                        {
                            var j = rng.NextInt(0, i + 1);
                            (pool[i], pool[j]) = (pool[j], pool[i]);
                        }

                        var candidates = pool.Take(4).ToList();
                        InvestigatorSelectionOverlay.ShowAncientDossierRecruit(Owner, candidates);
                    }

                    Flash();
                }
            }
        }

        return Task.CompletedTask;
    }
}

[RegisterRelic(typeof(ChronoArkRelicPool))]
[RegisterCharacterStarterRelic(typeof(LucyCharacter))]
public sealed class LucyNecklaceRelic : LucyNecklaceRelicBase
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override bool AllowLucyAsInvestigator => false;
    public override RelicAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Relic(nameof(LucyNecklaceRelic), "ring_of_the_snake");
}

[RegisterRelic(typeof(ChronoArkRelicPool))]
public sealed class LucyNecklacePlusRelic : LucyNecklaceRelicBase
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    public override bool AllowLucyAsInvestigator => true;
    public override RelicAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Relic(nameof(LucyNecklacePlusRelic), "burning_blood");
}
