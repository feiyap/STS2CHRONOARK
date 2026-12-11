using ChronoArk.Cards.Basic;
using ChronoArk.Cards.Hein;
using ChronoArk.Monsters.Investigators;
using ChronoArk.Patches;
using ChronoArk.Powers;
using ChronoArk.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;

namespace ChronoArk.Investigators;

/// <summary>
/// 调查团核心业务服务：
/// 负责调查员招募（自动按职业发 3 张基础牌）、战斗内原生 Pet 实体生成与状态同步、
/// 按嘲讽权重选敌转移、体力极限/濒死结算、以及篝火/先古/项链复活。
/// </summary>
public static class ChronoArkPartyService
{
    public static LucyNecklaceRelicBase? GetNecklace(Player? player) =>
        player?.Relics.OfType<LucyNecklaceRelicBase>().FirstOrDefault();

    public static ChronoArkPartySaveData? GetPartyData(Player? player) =>
        GetNecklace(player)?.PartyData;

    public static IReadOnlyList<InvestigatorRuntimeState> GetAliveMembers(Player? player) =>
        GetPartyData(player)?.Members.Where(m => !m.IsDead).ToList() ?? [];

    public static IReadOnlyList<InvestigatorRuntimeState> GetDeadMembers(Player? player) =>
        GetPartyData(player)?.Members.Where(m => m.IsDead).ToList() ?? [];

    public static int GetAliveCount(Player? player) => GetAliveMembers(player).Count;

    public static int GetTotalCount(Player? player) => GetPartyData(player)?.Members.Count ?? 0;

    public static bool HasInvestigator(Player? player, string investigatorId) =>
        GetPartyData(player)?.Members.Any(m => string.Equals(m.Id, investigatorId, StringComparison.OrdinalIgnoreCase)) ?? false;

    public static bool HasRecruited(Player? player, string investigatorId) =>
        HasInvestigator(player, investigatorId);

    public static InvestigatorRuntimeState? GetMember(Player? player, string investigatorId) =>
        GetPartyData(player)?.Members.FirstOrDefault(m => string.Equals(m.Id, investigatorId, StringComparison.OrdinalIgnoreCase));

    public static InvestigatorRuntimeState? GetMemberState(Player? player, string investigatorId) =>
        GetMember(player, investigatorId);

    public static Creature? GetPetCreature(Player? player, string investigatorId)
    {
        var pets = player?.PlayerCombatState?.Pets;
        if (pets == null)
            return null;

        return pets.FirstOrDefault(p =>
            p.Monster is InvestigatorPetMonsterBase inv &&
            string.Equals(inv.InvestigatorId, investigatorId, StringComparison.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<Creature> GetAlivePetCreatures(Player? player)
    {
        var pets = player?.PlayerCombatState?.Pets;
        if (pets == null)
            return [];

        return pets.Where(p => p.IsAlive && p.Monster is InvestigatorPetMonsterBase).ToList();
    }

    /// <summary>
    /// 招募一名调查员入队：保存状态、发放专属被动遗物、专属露西抽，并按职业自动加入 3 张基础牌。
    /// </summary>
    public static async Task<bool> RecruitAsync(Player player, string investigatorId)
    {
        var necklace = GetNecklace(player);
        var def = InvestigatorRegistry.GetById(investigatorId);
        if (necklace == null || def == null)
            return false;

        if (necklace.PartyData.Members.Any(m => string.Equals(m.Id, def.Id, StringComparison.OrdinalIgnoreCase)))
            return false;

        necklace.PartyData.Members.Add(InvestigatorRuntimeState.CreateFrom(def));
        necklace.SyncSerializedState();

        // 1. 发放专属被动遗物
        if (def.PassiveRelicType != null)
        {
            var relicModel = ModelDb.GetById<RelicModel>(ModelDb.GetId(def.PassiveRelicType));
            if (player.Relics.All(r => r.Id != relicModel.Id))
            {
                await RelicCmd.Obtain(relicModel.ToMutable(), player);
            }
        }

        // 2. 发放专属露西抽（如有）
        if (def.ExclusiveLucyDrawCardType != null)
        {
            var canonical = ModelDb.GetById<CardModel>(ModelDb.GetId(def.ExclusiveLucyDrawCardType));
            var cardModel = player.RunState.CreateCard(canonical, player);
            await CardPileCmd.Add(cardModel, PileType.Deck);
        }

        // 3. 按调查员职业自动带入 3 张基础牌（输出：打2治1；治疗：打1治2；防御：打1治1格1），并绑定持有者为该调查员。
        foreach (var basicCardType in InvestigatorRegistry.GetRoleStarterCards(def.Role))
        {
            var canonical = ModelDb.GetById<CardModel>(ModelDb.GetId(basicCardType));
            var cardModel = player.RunState.CreateCard(canonical, player);
            CardOwnerService.BindOwner(cardModel, def.Id);
            await CardPileCmd.Add(cardModel, PileType.Deck);
        }

        return true;
    }

    /// <summary>
    /// 在涅奥完成选人并选择露西初始技能后，将所选初始露西抽（加速 / 咔嚓！ / 摊牌）加入牌组。
    /// </summary>
    public static async Task GrantLucyStarterDrawAsync(Player player, LucyStarterDrawKind kind)
    {
        var necklace = GetNecklace(player);
        if (necklace == null || necklace.StarterDrawGranted)
            return;

        necklace.StarterDrawGranted = true;
        CardModel starterDraw = kind switch
        {
            LucyStarterDrawKind.Snap => player.RunState.CreateCard<LucySnap>(player),
            LucyStarterDrawKind.Showdown => player.RunState.CreateCard<LucyShowdown>(player),
            _ => player.RunState.CreateCard<LucyAccelerate>(player)
        };
        await CardPileCmd.Add(starterDraw, PileType.Deck);
    }

    /// <summary>
    /// 战斗开始时为每名存活的已招募调查员生成原生战场 Pet 实体，同步血量、体力极限与濒死状态，并排布站位。
    /// </summary>
    public static async Task SpawnCombatPetsAsync(Player player)
    {
        var necklace = GetNecklace(player);
        var playerCreature = player.Creature;
        var combatState = playerCreature?.CombatState;
        if (necklace == null || playerCreature == null || combatState == null)
            return;

        var ctx = new ThrowingPlayerChoiceContext();

        foreach (var member in necklace.PartyData.Members)
        {
            if (member.IsDead)
                continue;

            if (GetPetCreature(player, member.Id) != null)
                continue;

            var def = InvestigatorRegistry.GetById(member.Id);
            if (def?.PetMonsterType == null)
                continue;

            var monsterModel = ModelDb.GetById<MonsterModel>(ModelDb.GetId(def.PetMonsterType)).ToMutable();
            var pet = combatState.CreateCreature(monsterModel, playerCreature.Side, null);
            await PlayerCmd.AddPet(pet, player);

            // 同步持久化的最大血量与当前血量（濒死状态保留 1 HP + DeathsDoorPower，确保仍可被治疗/格挡指定）。
            var displayHp = member.IsDeathsDoor ? 1 : Math.Clamp(member.CurrentHp, 1, member.MaxHp);
            pet.SetMaxHpInternal(member.MaxHp);
            pet.SetCurrentHpInternal(displayHp);

            await SyncPetPowersAsync(ctx, pet, member);
            await SyncLucyStatsToPetAsync(ctx, player, pet);
        }

        LucyPartyFormationPatch.ArrangeLucyParty(NCombatRoom.Instance);
    }

    private static bool _syncingLucyStats;

    /// <summary>
    /// 战斗内当露西获得/变动力量、敏捷、集中、活力等属性时，同步施加至所有存活调查员 Pet。
    /// </summary>
    public static async Task SyncLucyPowerDeltaToPetsAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        PowerModel power,
        decimal amount)
    {
        if (_syncingLucyStats || amount == 0m || power.Owner != player.Creature)
            return;

        // 力量/敏捷/集中双向同步（含临时力量等加减）；活力仅在获得（>0）时同步，避免露西消耗自身活力时误扣调查员。
        var isCoreStat = power is StrengthPower or DexterityPower or FocusPower;
        var isPositiveVigor = power is VigorPower && amount > 0m;
        if (!isCoreStat && !isPositiveVigor)
            return;

        var alivePets = GetAlivePetCreatures(player);
        if (alivePets.Count == 0)
            return;

        _syncingLucyStats = true;
        try
        {
            foreach (var pet in alivePets)
            {
                if (!pet.IsAlive)
                    continue;

                await ApplyMirroredStatPowerAsync(choiceContext, power, pet, amount, player.Creature);
            }
        }
        finally
        {
            _syncingLucyStats = false;
        }
    }

    /// <summary>
    /// 调查员 Pet 初次生成时，将露西身上已存在的力量/敏捷/集中/活力属性同步过去（覆盖遗物在召唤前触发的场景）。
    /// </summary>
    public static async Task SyncLucyStatsToPetAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        Creature pet)
    {
        if (_syncingLucyStats || !pet.IsAlive || player.Creature == null)
            return;

        _syncingLucyStats = true;
        try
        {
            foreach (var power in player.Creature.Powers.ToList())
            {
                if (power.Amount == 0)
                    continue;

                if (power is StrengthPower or DexterityPower or FocusPower || (power is VigorPower && power.Amount > 0))
                {
                    await ApplyMirroredStatPowerAsync(choiceContext, power, pet, power.Amount, player.Creature);
                }
            }
        }
        finally
        {
            _syncingLucyStats = false;
        }
    }

    private static async Task ApplyMirroredStatPowerAsync(
        PlayerChoiceContext choiceContext,
        PowerModel sourcePower,
        Creature pet,
        decimal delta,
        Creature applier)
    {
        switch (sourcePower)
        {
            case StrengthPower:
                await PowerCmd.Apply<StrengthPower>(choiceContext, pet, delta, applier, null, silent: true);
                break;
            case DexterityPower:
                await PowerCmd.Apply<DexterityPower>(choiceContext, pet, delta, applier, null, silent: true);
                break;
            case FocusPower:
                await PowerCmd.Apply<FocusPower>(choiceContext, pet, delta, applier, null, silent: true);
                break;
            case VigorPower when delta > 0m:
                await PowerCmd.Apply<VigorPower>(choiceContext, pet, delta, applier, null, silent: true);
                break;
        }
    }

    private static readonly Dictionary<Creature, Creature> LastAttackedPetByEnemy = [];

    /// <summary>记录某敌方单位本次攻击转移命中的调查员 Pet，用于后续同动作附带减益（如出血）同步命中同一名调查员。</summary>
    public static void RecordEnemyAttackTarget(Creature? enemy, Creature? pet)
    {
        if (enemy != null && pet != null)
        {
            LastAttackedPetByEnemy[enemy] = pet;
        }
    }

    public static void ClearEnemyAttackTargets() => LastAttackedPetByEnemy.Clear();

    /// <summary>解析敌方减益应转移至哪名存活调查员 Pet：优先取该敌人刚刚攻击的目标，否则按嘲讽权重抽取。</summary>
    public static Creature? ResolveEnemyDebuffTarget(Player player, Creature? enemy)
    {
        if (enemy != null
            && LastAttackedPetByEnemy.TryGetValue(enemy, out var recentPet)
            && recentPet.IsAlive
            && recentPet.PetOwner == player
            && recentPet.Monster is InvestigatorPetMonsterBase)
        {
            return recentPet;
        }

        return PickAlivePetByTauntWeight(player, player.RunState.Rng.CombatTargets);
    }

    /// <summary>
    /// 按嘲讽值权重随机挑选一名存活的战场调查员 Pet 作为敌方攻击的新目标。
    /// 若已招募调查员全部阵亡，返回 null（让伤害直接落在露西身上触发战败）。
    /// </summary>
    public static Creature? PickAlivePetByTauntWeight(Player player, Rng rng)
    {
        var necklace = GetNecklace(player);
        if (necklace == null)
            return null;

        var alivePets = new List<(Creature Pet, int Weight)>();
        foreach (var pet in GetAlivePetCreatures(player))
        {
            if (pet.Monster is not InvestigatorPetMonsterBase inv)
                continue;

            var state = GetMember(player, inv.InvestigatorId);
            if (state == null || state.IsDead)
                continue;

            alivePets.Add((pet, Math.Max(1, state.TauntWeight)));
        }

        if (alivePets.Count == 0)
            return null;

        var totalWeight = alivePets.Sum(x => x.Weight);
        var roll = rng.NextInt(0, totalWeight);
        foreach (var (pet, weight) in alivePets)
        {
            if (roll < weight)
                return pet;
            roll -= weight;
        }

        return alivePets[^1].Pet;
    }

    /// <summary>
    /// 当调查员 Pet 受到穿透格挡的伤害后，同步持久化血量、体力极限、濒死状态及海因掉血钩子。
    /// </summary>
    public static async Task OnInvestigatorPetDamagedAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        Creature pet,
        string investigatorId,
        int penetratedDamage,
        bool isAttackDamage = true)
    {
        var necklace = GetNecklace(player);
        var state = GetMember(player, investigatorId);
        if (necklace == null || state == null || state.IsDead || penetratedDamage <= 0)
            return;

        var lost = state.ApplyDamage(penetratedDamage, reducesPainGauge: isAttackDamage);
        necklace.SyncSerializedState();

        if (string.Equals(investigatorId, InvestigatorRegistry.HeinId, StringComparison.OrdinalIgnoreCase) && lost > 0)
        {
            await NotifyHeinHpLostAsync(choiceContext, player, lost);
        }

        if (pet.IsAlive && !state.IsDead)
        {
            var expectedHp = state.IsDeathsDoor ? 1 : Math.Clamp(state.CurrentHp, 1, state.MaxHp);
            pet.SetCurrentHpInternal(expectedHp);
            await SyncPetPowersAsync(choiceContext, pet, state);
        }
    }

    /// <summary>
    /// 当调查员 Pet 在濒死态承伤阵亡后，更新持久化死亡状态并在全员阵亡时直接判定露西战败。
    /// </summary>
    public static async Task OnInvestigatorPetDiedAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        string investigatorId)
    {
        var necklace = GetNecklace(player);
        var state = GetMember(player, investigatorId);
        if (necklace == null || state == null)
            return;

        state.CurrentHp = 0;
        state.PainGaugeHp = 0;
        state.IsDeathsDoor = false;
        state.IsDead = true;
        necklace.SyncSerializedState();

        if (necklace.PartyData.Members.Count > 0 && necklace.PartyData.Members.All(m => m.IsDead) && player.Creature.IsAlive)
        {
            await CreatureCmd.Kill(player.Creature);
        }
    }

    /// <summary>
    /// 治疗指定调查员 Pet 目标（供「基础治疗」等指向性治疗牌使用），严格遵守体力极限 100% / 超出 33% 恢复规则。
    /// </summary>
    public static async Task<int> HealInvestigatorTargetAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        Creature? target,
        int amount)
    {
        if (amount <= 0)
            return 0;

        if (target?.Monster is InvestigatorPetMonsterBase inv)
        {
            return await HealInvestigatorByIdAsync(choiceContext, player, inv.InvestigatorId, amount);
        }

        // 若目标不是调查员 Pet，尝试自动治疗当前最缺血的存活调查员，再回退露西。
        var lowest = GetAliveMembers(player)
            .OrderBy(m => (decimal)m.CurrentHp / Math.Max(1, m.MaxHp))
            .FirstOrDefault();

        if (lowest != null)
            return await HealInvestigatorByIdAsync(choiceContext, player, lowest.Id, amount);

        await CreatureCmd.Heal(player.Creature, amount);
        return amount;
    }

    /// <summary>
    /// 按调查员 ID 治疗（同时同步持久化状态、战场 Pet 血条与体力极限/濒死图标）。
    /// </summary>
    public static async Task<int> HealInvestigatorByIdAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        string investigatorId,
        int amount)
    {
        if (amount <= 0)
            return 0;

        var necklace = GetNecklace(player);
        var state = GetMember(player, investigatorId);
        if (necklace == null || state == null || state.IsDead)
            return 0;

        var healed = state.ApplyHeal(amount);
        necklace.SyncSerializedState();

        var pet = GetPetCreature(player, investigatorId);
        if (pet != null && pet.IsAlive)
        {
            var desiredHp = state.IsDeathsDoor ? 1 : Math.Clamp(state.CurrentHp, 1, state.MaxHp);
            var visualDelta = desiredHp - pet.CurrentHp;
            if (visualDelta > 0)
            {
                await CreatureCmd.Heal(pet, visualDelta);
            }
            else
            {
                pet.SetCurrentHpInternal(desiredHp);
            }

            await SyncPetPowersAsync(choiceContext, pet, state);
        }

        return healed;
    }

    /// <summary>
    /// 治疗当前生命比例最低的一名存活调查员（供「一杯热茶」等无指向性团队治疗使用）。
    /// </summary>
    public static async Task<int> HealLowestInvestigatorAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        int amount)
    {
        var lowest = GetAliveMembers(player)
            .OrderBy(m => (decimal)m.CurrentHp / Math.Max(1, m.MaxHp))
            .FirstOrDefault();

        if (lowest == null)
        {
            await CreatureCmd.Heal(player.Creature, amount);
            return amount;
        }

        return await HealInvestigatorByIdAsync(choiceContext, player, lowest.Id, amount);
    }

    /// <summary>
    /// 海因专属卡牌自残/扣血：优先直接作用于海因战场 Pet（走统一受击/濒死/阵亡管线），非战斗或无海因时安全回退。
    /// </summary>
    public static async Task<int> LoseHeinHpAsync(PlayerChoiceContext choiceContext, Player player, int amount)
    {
        if (amount <= 0)
            return 0;

        var necklace = GetNecklace(player);
        var hein = GetMember(player, InvestigatorRegistry.HeinId);
        if (necklace == null || hein == null)
        {
            await CreatureCmd.Damage(choiceContext, player.Creature, amount, ValueProp.Unblockable | ValueProp.Unpowered, player.Creature);
            await NotifyHeinHpLostAsync(choiceContext, player, amount);
            return amount;
        }

        if (hein.IsDead)
            return 0;

        var heinPet = GetPetCreature(player, InvestigatorRegistry.HeinId);
        if (heinPet != null && heinPet.IsAlive)
        {
            var prevHp = hein.CurrentHp;
            await CreatureCmd.Damage(choiceContext, heinPet, amount, ValueProp.Unblockable | ValueProp.Unpowered, heinPet);
            return Math.Max(0, prevHp - hein.CurrentHp);
        }

        var lost = hein.ApplyDamage(amount, reducesPainGauge: false);
        necklace.SyncSerializedState();
        if (lost > 0)
        {
            await NotifyHeinHpLostAsync(choiceContext, player, lost);
        }

        if (necklace.PartyData.Members.Count > 0 && necklace.PartyData.Members.All(m => m.IsDead))
        {
            await CreatureCmd.Kill(player.Creature);
        }

        return lost;
    }

    /// <summary>
    /// 治疗海因（遵循体力极限 100% + 超出部分 33% 规则；无海因则回退至露西主血条）。
    /// </summary>
    public static async Task<int> HealHeinAsync(Player player, int amount)
    {
        if (amount <= 0)
            return 0;

        if (GetNecklace(player) == null || GetMember(player, InvestigatorRegistry.HeinId) == null)
        {
            await CreatureCmd.Heal(player.Creature, amount);
            return amount;
        }

        return await HealInvestigatorByIdAsync(new ThrowingPlayerChoiceContext(), player, InvestigatorRegistry.HeinId, amount);
    }

    /// <summary>
    /// 获取海因当前/最大生命值（供海因卡牌计算百分比与条件阈值；无海因则回退至露西）。
    /// </summary>
    public static (int CurrentHp, int MaxHp) GetHeinHpSnapshot(Player? player)
    {
        var hein = GetMember(player, InvestigatorRegistry.HeinId);
        if (hein != null)
            return (hein.CurrentHp, hein.MaxHp);

        if (player?.Creature != null)
            return (player.Creature.CurrentHp, player.Creature.MaxHp);

        return (37, 37);
    }

    private static async Task NotifyHeinHpLostAsync(PlayerChoiceContext choiceContext, Player player, int lostAmount)
    {
        if (lostAmount <= 0)
            return;

        // 1. 血液逆流：每次失去生命时回复 1/2 点生命（优先读取海因 Pet 身上的能力，兼容挂在露西身上的旧状态）。
        var heinPet = GetPetCreature(player, InvestigatorRegistry.HeinId);
        var reflux = heinPet?.Powers.OfType<BloodRefluxPower>().FirstOrDefault()
            ?? player.Creature.Powers.OfType<BloodRefluxPower>().FirstOrDefault();
        if (reflux != null && reflux.Amount > 0)
        {
            await HealInvestigatorByIdAsync(choiceContext, player, InvestigatorRegistry.HeinId, reflux.Amount);
        }

        // 2. 血债血偿：牌组与战斗中所有「血债血偿」永久增加等量伤害，上限为海因最大生命的 2 倍。
        var (_, maxHp) = GetHeinHpSnapshot(player);
        var cap = maxHp * 2;

        var allCards = new HashSet<CardModel>();
        if (player.Deck != null)
        {
            foreach (var c in player.Deck.Cards)
                allCards.Add(c);
        }

        if (player.PlayerCombatState != null)
        {
            foreach (var pile in player.PlayerCombatState.AllPiles)
            {
                foreach (var c in pile.Cards)
                    allCards.Add(c);
            }
        }

        foreach (var card in allCards.OfType<HeinBloodForBlood>())
        {
            card.AddPermanentLostHpBonus(lostAmount, cap);
        }
    }

    public static async Task SyncPetPowersAsync(PlayerChoiceContext choiceContext, Creature pet, InvestigatorRuntimeState state)
    {
        if (!pet.IsAlive)
            return;

        // 体力极限直接绘制在血条上（InvestigatorHealthBarPainGaugePatch），不再占用能力图标栏。
        var existingPain = pet.GetPower<PainGaugePower>();
        if (existingPain != null)
        {
            await PowerCmd.Remove(existingPain);
        }

        // 仅在真正进入濒死状态时展示濒死图标。
        var existingDoor = pet.GetPower<DeathsDoorPower>();
        if (state.IsDeathsDoor)
        {
            if (existingDoor == null)
            {
                await PowerCmd.Apply<DeathsDoorPower>(choiceContext, pet, 1m, pet, null);
            }
        }
        else if (existingDoor != null)
        {
            await PowerCmd.Remove(existingDoor);
        }

        InvestigatorHealthBarPainGaugePatch.RefreshHealthBarForPet(pet);
    }

    /// <summary>
    /// 战斗结束后：将所有存活调查员的剩余体力极限恢复为血量，并立即同步战场 Pet 血条、清除濒死状态与绿色体力极限覆盖层。
    /// 注意：原版 <see cref="CreatureCmd.Heal" /> 在 <c>CombatManager.Instance.IsEnding</c> 时会直接跳过非玩家单位（Pet），
    /// 因此此处必须直接通过 <c>SetCurrentHpInternal</c> 与血条刷新同步战场表现。
    /// </summary>
    public static async Task RestoreAllAliveToPainGaugeAsync(Player player)
    {
        var necklace = GetNecklace(player);
        if (necklace == null || player.Creature?.IsAlive != true)
            return;

        var ctx = new ThrowingPlayerChoiceContext();
        var anyHealed = false;

        foreach (var member in necklace.PartyData.Members)
        {
            if (member.IsDead)
                continue;

            var healed = member.RestoreToPainGauge();
            if (healed > 0)
            {
                anyHealed = true;
            }

            // 优先从 PlayerCombatState.Pets 查找，若已清空则回退扫描 NCombatRoom.Instance.CreatureNodes，确保战场血条必刷新。
            var pet = GetPetCreature(player, member.Id)
                ?? NCombatRoom.Instance?.CreatureNodes?
                    .Select(n => n.Entity)
                    .FirstOrDefault(c =>
                        c != null
                        && c.PetOwner == player
                        && c.Monster is InvestigatorPetMonsterBase inv
                        && string.Equals(inv.InvestigatorId, member.Id, StringComparison.OrdinalIgnoreCase));

            if (pet != null && pet.IsAlive)
            {
                var desiredHp = member.IsDeathsDoor ? 1 : Math.Clamp(member.CurrentHp, 1, member.MaxHp);
                if (pet.CurrentHp != desiredHp)
                {
                    pet.SetCurrentHpInternal(desiredHp);
                }

                await SyncPetPowersAsync(ctx, pet, member);
                InvestigatorHealthBarPainGaugePatch.RefreshHealthBarForPet(pet);
            }
        }

        necklace.SyncSerializedState();

        if (anyHealed)
        {
            necklace.Flash();
            try
            {
                SfxCmd.Play("event:/sfx/heal");
            }
            catch
            {
                // 忽略极端场景下的音效回放异常
            }
        }
    }

    public const decimal RestSiteHealRatio = 0.25m;

    /// <summary>
    /// 判断指定玩家在篝火休息时是否应走「全员调查员 25% 恢复」逻辑（持有露西项链且已有调查员入队）。
    /// </summary>
    public static bool ShouldUsePartyRestSiteHeal(Player? player)
    {
        if (player == null)
            return false;

        var party = GetPartyData(player);
        return party != null && party.Members.Count > 0;
    }

    /// <summary>
    /// 计算单名调查员在篝火休息时的预计恢复量：
    /// 基础为该调查员最大体力的 25%，再经 <see cref="Hook.ModifyRestSiteHealAmount" /> 叠加皇家枕头等增疗遗物/修饰器效果。
    /// </summary>
    public static (int BaseAmount, int FinalAmount) ComputeRestSiteHealAmount(Player player, InvestigatorRuntimeState member)
    {
        var rawBase = member.MaxHp * RestSiteHealRatio;
        var baseInt = Math.Max(0, (int)Math.Floor(rawBase));
        var modified = Hook.ModifyRestSiteHealAmount(player.RunState, player.Creature, rawBase);
        var finalInt = Math.Max(0, (int)Math.Floor(modified));
        return (baseInt, finalInt);
    }

    /// <summary>
    /// 获取篝火休息界面逐名存活调查员的预计恢复明细。
    /// </summary>
    public static List<(InvestigatorRuntimeState State, string DisplayName, int BaseAmount, int FinalAmount)> GetRestSiteHealPreviewEntries(Player player)
    {
        var result = new List<(InvestigatorRuntimeState, string, int, int)>();
        foreach (var member in GetAliveMembers(player))
        {
            var def = InvestigatorRegistry.GetById(member.Id);
            var displayName = def?.DisplayName ?? member.Id;
            var (baseAmt, finalAmt) = ComputeRestSiteHealAmount(player, member);
            result.Add((member, displayName, baseAmt, finalAmt));
        }

        return result;
    }

    /// <summary>
    /// 篝火「休息」结算：按 25% 最大体力 + 增疗遗物加成，恢复所有存活调查员的体力。
    /// </summary>
    public static int RestSiteHealAll(Player player)
    {
        var necklace = GetNecklace(player);
        if (necklace == null)
            return 0;

        var totalHealed = 0;
        foreach (var member in necklace.PartyData.Members)
        {
            if (member.IsDead)
                continue;

            var (_, finalAmt) = ComputeRestSiteHealAmount(player, member);
            totalHealed += member.ApplyDirectHeal(finalAmt);
        }

        necklace.SyncSerializedState();
        necklace.Flash();

        try
        {
            SfxCmd.Play("event:/sfx/heal");
        }
        catch
        {
            // 忽略极端场景下音效回放异常
        }

        return totalHealed;
    }

    /// <summary>
    /// 篝火 / 先古之民：立即复活全体阵亡队员并恢复指定比例生命。
    /// </summary>
    public static void ReviveAllDead(Player player, decimal hpPercent, bool alsoHealAliveMissing = false)
    {
        var necklace = GetNecklace(player);
        if (necklace == null)
            return;

        foreach (var member in necklace.PartyData.Members)
        {
            if (member.IsDead)
            {
                member.ReviveWithPercent(hpPercent);
            }
            else if (alsoHealAliveMissing)
            {
                member.HealMissingPercent(hpPercent);
            }
        }

        necklace.SyncSerializedState();
    }

    /// <summary>
    /// 通过右键「露西的项链」复活单名已阵亡调查员（恢复 50% 最大生命并解除濒死/死亡）。
    /// </summary>
    public static bool ReviveSingleDead(Player player, string investigatorId, decimal hpPercent = 0.5m)
    {
        var necklace = GetNecklace(player);
        var member = GetMember(player, investigatorId);
        if (necklace == null || member == null || !member.IsDead)
            return false;

        member.ReviveWithPercent(hpPercent);

        // 共享生命：复活双子其中一人时，另一人若阵亡或受伤也同步复苏/回复！
        var def = InvestigatorRegistry.GetById(investigatorId);
        if (!string.IsNullOrWhiteSpace(def?.PartnerInvestigatorId))
        {
            var partner = GetMember(player, def.PartnerInvestigatorId);
            if (partner != null)
            {
                if (partner.IsDead)
                    partner.ReviveWithPercent(hpPercent);
                else
                    partner.HealMissingPercent(hpPercent);
            }
        }

        necklace.SyncSerializedState();
        return true;
    }
}
