using ChronoArk.Cards;
using ChronoArk.Investigators;
using ChronoArk.Monsters.Investigators;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 调查员专属指向可打出判定补丁：
/// 原版 <see cref="TargetType.AnyAlly" /> 仅检测多人联机队友数量，单人模式会误触发 <see cref="UnplayableReason.NoLivingAllies" />（「我没有队友」）。
/// 本补丁对 <see cref="IInvestigatorTargetCard" /> 清除该误判，改为检查场上是否存在存活友方调查员 Pet。
/// </summary>
public sealed class InvestigatorTargetCanPlayPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_investigator_target_can_play";
    public static string Description => "Allow IInvestigatorTargetCard to be played when at least one friendly investigator Pet is alive";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(
            typeof(CardModel),
            nameof(CardModel.CanPlay),
            [typeof(UnplayableReason).MakeByRefType(), typeof(AbstractModel).MakeByRefType()])
    ];

    public static void Postfix(CardModel __instance, ref UnplayableReason reason, ref bool __result)
    {
        if (__instance is not IInvestigatorTargetCard)
            return;

        // 移除多人联机「没有存活队友」的误判。
        reason &= ~UnplayableReason.NoLivingAllies;

        // 仅当存在至少 1 名存活友方调查员 Pet 时可打出。
        var hasAliveInvestigator = ChronoArkPartyService.GetAlivePetCreatures(__instance.Owner).Count > 0;
        if (!hasAliveInvestigator)
        {
            reason |= UnplayableReason.BlockedByCardLogic;
        }

        __result = reason == UnplayableReason.None;
    }
}

/// <summary>
/// 调查员专属指向目标管理器追踪补丁：
/// 记录当前 <see cref="NTargetManager" /> 正在瞄准的卡牌来源，供 <see cref="InvestigatorTargetAllowedCreaturePatch" /> 精准限定目标范围。
/// </summary>
public sealed class InvestigatorTargetManagerTrackPatch : IPatchMethod
{
    internal static CardModel? ActiveTargetingCard { get; private set; }

    public static string PatchId => "chrono_ark_investigator_target_track";
    public static string Description => "Track the active CardModel during NTargetManager single-creature targeting";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(
            typeof(NTargetManager),
            nameof(NTargetManager.StartTargeting),
            [typeof(TargetType), typeof(Control), typeof(TargetMode), typeof(Func<bool>), typeof(Func<Node, bool>)]),
        new(
            typeof(NTargetManager),
            nameof(NTargetManager.StartTargeting),
            [typeof(TargetType), typeof(Vector2), typeof(TargetMode), typeof(Func<bool>), typeof(Func<Node, bool>)]),
        new(typeof(NTargetManager), nameof(NTargetManager.FinishTargeting))
    ];

    public static void Prefix(object[] __args, System.Reflection.MethodBase __originalMethod)
    {
        if (__originalMethod.Name == nameof(NTargetManager.StartTargeting))
        {
            ActiveTargetingCard = __args.Length > 1 && __args[1] is NCard nCard
                ? nCard.Model
                : null;
        }
    }

    public static void Postfix(System.Reflection.MethodBase __originalMethod)
    {
        if (__originalMethod.Name == nameof(NTargetManager.FinishTargeting))
        {
            ActiveTargetingCard = null;
        }
    }
}

/// <summary>
/// 调查员专属指向目标过滤补丁：
/// 当正在瞄准 <see cref="IInvestigatorTargetCard" />（如「基础治疗」「基础格挡」）时，
/// 能且仅能指向当前玩家的存活调查员 Pet（屏蔽敌方单位与露西本体）。
/// </summary>
public sealed class InvestigatorTargetAllowedCreaturePatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_investigator_target_allowed_creature";
    public static string Description => "Restrict NTargetManager targeting of IInvestigatorTargetCard strictly to friendly alive investigator Pets";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NTargetManager), nameof(NTargetManager.AllowedToTargetCreature), [typeof(Creature)])
    ];

    public static bool Prefix(Creature creature, ref bool __result)
    {
        var card = InvestigatorTargetManagerTrackPatch.ActiveTargetingCard;
        if (card == null)
            return true;

        if (card is IInvestigatorTargetCard)
        {
            __result = creature != null
                && creature.IsAlive
                && creature.PetOwner == card.Owner
                && creature.Monster is InvestigatorPetMonsterBase;
            return false;
        }

        // 存在存活「嘲讽」敌人时，普通单体攻击牌直接禁止指向非嘲讽敌人（不出现选中框、不吸附瞄准箭头）。
        if (TauntTargetingPatch.IsBlockedByTaunt(card, creature))
        {
            __result = false;
            return false;
        }

        return true;
    }
}

/// <summary>
/// 手柄模式调查员指向补丁：
/// 当手柄模式打出 <see cref="IInvestigatorTargetCard" /> 时，将可选目标列表重定向至存活友方调查员 Pet。
/// </summary>
public sealed class InvestigatorTargetControllerPatch : IPatchMethod
{
    public static string PatchId => "chrono_ark_investigator_target_controller";
    public static string Description => "Support controller single-creature targeting for IInvestigatorTargetCard";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NControllerCardPlay), nameof(NControllerCardPlay.SingleCreatureTargeting), [typeof(TargetType)])
    ];

    public static bool Prefix(NControllerCardPlay __instance, TargetType targetType, ref Task __result)
    {
        var card = __instance.Card;
        if (card is IInvestigatorTargetCard)
        {
            __result = SingleInvestigatorTargetingAsync(__instance, targetType);
            return false;
        }

        if (card != null
            && targetType == TargetType.AnyEnemy
            && card.Type == CardType.Attack
            && card is not IIgnoreTauntCard { IgnoresTaunt: true }
            && card.CombatState?.HittableEnemies.Any(e => e.IsAlive && e.HasPower<Powers.TauntPower>()) == true)
        {
            __result = SingleTauntEnemyTargetingAsync(__instance, targetType);
            return false;
        }

        return true;
    }

    private static async Task SingleTauntEnemyTargetingAsync(NControllerCardPlay play, TargetType targetType)
    {
        var card = play.Card;
        var combatRoom = NCombatRoom.Instance;
        if (card == null || combatRoom == null || play.CardNode == null)
        {
            play.CancelPlayCard();
            return;
        }

        var nodes = (card.CombatState?.HittableEnemies ?? [])
            .Where(c => c.IsAlive && !TauntTargetingPatch.IsBlockedByTaunt(card, c))
            .Select(c => combatRoom.GetCreatureNode(c))
            .OfType<NCreature>()
            .Where(n => n.IsVisible())
            .ToList();

        if (nodes.Count == 0)
        {
            play.CancelPlayCard();
            return;
        }

        var targetManager = NTargetManager.Instance;
        targetManager.Connect(NTargetManager.SignalName.CreatureHovered, play._onCreatureHoverCallable);
        targetManager.Connect(NTargetManager.SignalName.CreatureUnhovered, play._onCreatureUnhoverCallable);
        play._signalsConnected = true;

        try
        {
            targetManager.StartTargeting(
                targetType,
                play.CardNode,
                TargetMode.Controller,
                () => !GodotObject.IsInstanceValid(play) || NControllerManager.Instance?.IsUsingDirectionalNavigation != true,
                null);
            combatRoom.RestrictControllerNavigation(nodes.Select(n => n.Hitbox));
            nodes[0].Hitbox.GrabFocus();
            var selected = await targetManager.SelectionFinished() as NCreature;
            combatRoom.EnableControllerNavigation();

            if (GodotObject.IsInstanceValid(play))
            {
                if (selected != null)
                    play.TryPlayCard(selected.Entity);
                else
                    play.CancelPlayCard();
            }
        }
        finally
        {
            play.DisconnectTargetingSignals();
        }
    }

    private static async Task SingleInvestigatorTargetingAsync(NControllerCardPlay play, TargetType targetType)
    {
        var card = play.Card;
        if (card == null)
        {
            play.CancelPlayCard();
            return;
        }

        var pets = ChronoArkPartyService.GetAlivePetCreatures(card.Owner)
            .Where(c => c.IsHittable)
            .ToList();

        var combatRoom = NCombatRoom.Instance;
        var nodes = pets
            .Select(c => combatRoom?.GetCreatureNode(c))
            .OfType<NCreature>()
            .Where(n => n.IsVisible())
            .ToList();

        if (nodes.Count == 0 || combatRoom == null || play.CardNode == null)
        {
            play.CancelPlayCard();
            return;
        }

        var targetManager = NTargetManager.Instance;
        targetManager.Connect(NTargetManager.SignalName.CreatureHovered, play._onCreatureHoverCallable);
        targetManager.Connect(NTargetManager.SignalName.CreatureUnhovered, play._onCreatureUnhoverCallable);
        play._signalsConnected = true;

        try
        {
            targetManager.StartTargeting(
                targetType,
                play.CardNode,
                TargetMode.Controller,
                () => !GodotObject.IsInstanceValid(play) || NControllerManager.Instance?.IsUsingDirectionalNavigation != true,
                null);
            combatRoom.RestrictControllerNavigation(nodes.Select(n => n.Hitbox));

            var initial = nodes[0];
            if (combatRoom.LastTargetedCreature != null)
            {
                var matched = nodes.FirstOrDefault(n => n.Entity == combatRoom.LastTargetedCreature);
                if (matched != null)
                    initial = matched;
            }

            initial.Hitbox.GrabFocus();
            var selected = await targetManager.SelectionFinished() as NCreature;
            combatRoom.EnableControllerNavigation();

            if (GodotObject.IsInstanceValid(play))
            {
                if (selected != null)
                    play.TryPlayCard(selected.Entity);
                else
                    play.CancelPlayCard();
            }
        }
        finally
        {
            play.DisconnectTargetingSignals();
        }
    }
}
