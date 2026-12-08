using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;

namespace ChronoArk.Monsters.Investigators;

/// <summary>
/// 调查员原生战场 Pet 基类（对标奥斯提）：
/// 在战斗中以真实友方 <see cref="Creature" /> 站立在露西身旁，自带原版血条、格挡盾牌与能力图标栏，
/// 支持指向性技能（「基础治疗」「基础格挡」）直接选中，并同步持久化体力极限与濒死状态。
/// </summary>
public abstract class InvestigatorPetMonsterBase : ModMonsterTemplate
{
    private (Creature PartnerPet, int TransferDamage)? _pendingSharedLifeTransfer;

    public abstract string InvestigatorId { get; }
    protected abstract string SpineScenePath { get; }
    protected virtual string? InitialSpineSkin => null;

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: SpineScenePath);
    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(SpineScenePath);

    protected override CreatureAnimator? SetupCustomCreatureAnimator(MegaSprite controller)
    {
        if (!string.IsNullOrWhiteSpace(InitialSpineSkin))
        {
            try
            {
                var skeleton = controller.GetSkeleton();
                if (skeleton != null)
                {
                    skeleton.SetSkinByName(InitialSpineSkin);
                    skeleton.SetSlotsToSetupPose();
                }
            }
            catch (Exception ex)
            {
                Entry.Logger.Warn($"初始化调查员 Pet {InvestigatorId} 皮肤失败: {ex.Message}");
            }
        }

        return ModAnimStateMachines.Standard(
            controller,
            idleName: "standing",
            deadName: "standing",
            hitName: "standing",
            attackName: "standing",
            castName: "standing",
            relaxedName: "standing");
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var nothing = new MoveState("INVESTIGATOR_IDLE", static _ => Task.CompletedTask);
        nothing.FollowUpState = nothing;
        return new MonsterMoveStateMachine([nothing], nothing);
    }

    /// <summary>
    /// 首次致死伤害拦停在 1 HP 进入「濒死状态」；已处于濒死状态时放行致死伤害触发阵亡。
    /// </summary>
    public override decimal ModifyHpLostAfterOsty(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Creature || amount <= 0m)
            return amount;

        var owner = Creature.PetOwner;
        if (owner == null)
            return amount;

        var state = ChronoArkPartyService.GetMemberState(owner, InvestigatorId);
        if (state == null || state.IsDead)
            return amount;

        // 已经处于濒死状态时：若存在「共享生命」姐妹且对方存活且未濒死，改为由姐妹将伤害减半并转为非攻击伤害代承！
        if (state.IsDeathsDoor)
        {
            var def = InvestigatorRegistry.GetById(InvestigatorId);
            if (!string.IsNullOrWhiteSpace(def?.PartnerInvestigatorId))
            {
                var partnerState = ChronoArkPartyService.GetMemberState(owner, def.PartnerInvestigatorId);
                var partnerPet = ChronoArkPartyService.GetPetCreature(owner, def.PartnerInvestigatorId);
                if (partnerState != null && !partnerState.IsDead && !partnerState.IsDeathsDoor
                    && partnerPet != null && partnerPet.IsAlive)
                {
                    var transferDmg = Math.Max(1, (int)Math.Floor(amount * 0.5m));
                    _pendingSharedLifeTransfer = (partnerPet, transferDmg);
                    return 0m;
                }
            }

            return Math.Max(amount, Creature.CurrentHp);
        }

        // 尚未濒死时，若本次伤害会降至 <= 0，则保底留在 1 HP（后续在 AfterDamageReceived 中正式标记濒死）。
        if (amount >= Creature.CurrentHp)
            return Math.Max(0m, Creature.CurrentHp - 1);

        return amount;
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Creature)
            return;

        var owner = Creature.PetOwner;
        if (owner == null)
            return;

        // 优先结算「共享生命」濒死代承伤害（以非攻击效果伤害落在姐妹 Pet 上，不降低体力极限）。
        if (_pendingSharedLifeTransfer is { } shared)
        {
            _pendingSharedLifeTransfer = null;
            owner.Relics.OfType<ChronoArk.Relics.Twins.TwinsSharedLifeRelic>().FirstOrDefault()?.Flash();
            if (shared.PartnerPet.IsAlive && shared.TransferDamage > 0)
            {
                await CreatureCmd.Damage(
                    choiceContext,
                    shared.PartnerPet,
                    shared.TransferDamage,
                    ValueProp.Unblockable | ValueProp.Unpowered,
                    null,
                    null);
            }
            return;
        }

        if (result.WasFullyBlocked)
            return;

        // 当非濒死调查员受到致死穿透伤害并被 ModifyHpLostAfterOsty 保底拦截在 1 HP 时，
        // result.UnblockedDamage 会被截断为 CurrentHp - 1（1 HP 时甚至为 0），需回退取穿透格挡后的 IntendedHpLoss 触发濒死判定。
        var state = ChronoArkPartyService.GetMemberState(owner, InvestigatorId);
        var penetratedDamage = result.UnblockedDamage;
        if (state != null
            && !state.IsDead
            && !state.IsDeathsDoor
            && result.IntendedHpLoss >= state.CurrentHp
            && result.UnblockedDamage == Math.Max(0, state.CurrentHp - 1))
        {
            penetratedDamage = result.IntendedHpLoss;
        }

        if (penetratedDamage <= 0)
            return;

        // 仅攻击伤害（携带 ValueProp.Move）会降低体力极限；出血、中毒、灼烧、反伤等效果伤害不降低体力极限。
        var isAttackDamage = props.HasFlag(ValueProp.Move);
        await ChronoArkPartyService.OnInvestigatorPetDamagedAsync(
            choiceContext,
            owner,
            Creature,
            InvestigatorId,
            penetratedDamage,
            isAttackDamage);
    }

    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel? source,
        bool wasRemovalPrevented,
        float deathAnimLength)
    {
        if (creature != Creature)
            return;

        var owner = Creature.PetOwner;
        if (owner == null)
            return;

        await ChronoArkPartyService.OnInvestigatorPetDiedAsync(choiceContext, owner, InvestigatorId);
    }
}

/// <summary>海因（调查员战斗 Pet）。</summary>
[RegisterMonster]
public sealed class HeinPetMonster : InvestigatorPetMonsterBase
{
    public override string InvestigatorId => InvestigatorRegistry.HeinId;
    protected override string SpineScenePath => $"{Entry.ResPath}/scenes/spine/hein_actor.tscn";
    public override int MinInitialHp => 37;
    public override int MaxInitialHp => 37;
}

/// <summary>约翰（调查员战斗 Pet）。</summary>
[RegisterMonster]
public sealed class JohanPetMonster : InvestigatorPetMonsterBase
{
    public override string InvestigatorId => InvestigatorRegistry.JohanId;
    protected override string SpineScenePath => $"{Entry.ResPath}/scenes/spine/johan_actor.tscn";
    public override int MinInitialHp => 29;
    public override int MaxInitialHp => 29;
}

/// <summary>海拉（双子姐姐，调查员战斗 Pet）。</summary>
[RegisterMonster]
public sealed class HeliaPetMonster : InvestigatorPetMonsterBase
{
    public override string InvestigatorId => InvestigatorRegistry.HeliaId;
    protected override string SpineScenePath => $"{Entry.ResPath}/scenes/spine/helia_actor.tscn";
    protected override string InitialSpineSkin => "Normal";
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => 32;
}

/// <summary>赛琳娜（双子妹妹，调查员战斗 Pet）。</summary>
[RegisterMonster]
public sealed class SelenaPetMonster : InvestigatorPetMonsterBase
{
    public override string InvestigatorId => InvestigatorRegistry.SelenaId;
    protected override string SpineScenePath => $"{Entry.ResPath}/scenes/spine/selena_actor.tscn";
    protected override string InitialSpineSkin => "Normal";
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => 32;
}

/// <summary>露西（露西的项链+ 专属可入阵调查员 Pet）。</summary>
[RegisterMonster]
public sealed class LucySelfPetMonster : InvestigatorPetMonsterBase
{
    public override string InvestigatorId => InvestigatorRegistry.LucySelfId;
    protected override string SpineScenePath => $"{Entry.ResPath}/scenes/spine/lucy_self_actor.tscn";
    protected override string InitialSpineSkin => "skin_1";
    public override int MinInitialHp => 40;
    public override int MaxInitialHp => 40;
}
