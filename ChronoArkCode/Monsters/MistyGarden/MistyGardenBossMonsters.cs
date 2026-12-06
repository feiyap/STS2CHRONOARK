using ChronoArk.Cards.MistyGarden;
using ChronoArk.Powers;
using ChronoArk.Relics.MistyGarden;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Monsters.MistyGarden;

/// <summary>
/// Boss 1：呼吸的铠甲（活体盔甲）。
/// 每回合开始获得 1 层「绝对防御」（首次受到的攻击伤害降为 1 点）。
/// </summary>
[RegisterMonster]
public sealed class LivingArmorMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 410f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 242, 225);
    public override int MaxInitialHp => MinInitialHp;

    private static int ShieldBashDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 15, 13);
    private static int ShieldBashBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 15, 12);
    private static int BladePierceDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 21, 18);
    private static int ReformBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 20, 16);
    private static int FlurryDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<AbsoluteDefensePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    public override async Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Creature.IsAlive && !Creature.HasPower<AbsoluteDefensePower>())
        {
            await PowerCmd.Apply<AbsoluteDefensePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shieldBash = new MoveState("SHIELD_BASH", ShieldBashMove, new SingleAttackIntent(ShieldBashDamage), new DefendIntent(), new DebuffIntent());
        var bladePierce = new MoveState("BLADE_PIERCE", BladePierceMove, new SingleAttackIntent(BladePierceDamage), new DebuffIntent());
        var reform = new MoveState("REFORM_ARMOR", ReformArmorMove, new DefendIntent(), new BuffIntent());
        var flurry = new MoveState("PIERCING_FLURRY", PiercingFlurryMove, new MultiAttackIntent(FlurryDamage, 3));

        shieldBash.FollowUpState = bladePierce;
        bladePierce.FollowUpState = reform;
        reform.FollowUpState = flurry;
        flurry.FollowUpState = shieldBash;

        return new MonsterMoveStateMachine([shieldBash, bladePierce, reform, flurry], shieldBash);
    }

    private async Task ShieldBashMove(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.GainBlock(Creature, ShieldBashBlock, ValueProp.Move, null);
        await DamageCmd.Attack(ShieldBashDamage).FromMonster(this).WithHitFx("vfx/vfx_heavy_blunt").Execute(null);
        await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }

    private async Task BladePierceMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(BladePierceDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
        await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }

    private async Task ReformArmorMove(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.GainBlock(Creature, ReformBlock, ValueProp.Move, null);
        var ctx = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<StrengthPower>(ctx, Creature, 2m, Creature, null);
        await PowerCmd.Apply<AbsoluteDefensePower>(ctx, Creature, 1m, Creature, null);
    }

    private async Task PiercingFlurryMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(FlurryDamage).WithHitCount(3).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }
}

/// <summary>
/// Boss 2：魔女。
/// 被动「魔女的诅咒」每回合按 痛苦诅咒 → 痛苦诅咒 → 弱化诅咒 循环往玩家手牌塞诅咒牌；
/// 主动技能「移动的人偶」「人偶强化」「诅咒释放」。
/// </summary>
[RegisterMonster]
public sealed class WitchMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 400f;
    private int _curseCycleIndex;

    protected override string VanillaVisualsSlug => "leaf_slime_m";
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 202, 185);
    public override int MaxInitialHp => MinInitialHp;

    private static int EnhanceAttackDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 11, 9);
    private static int CurseReleaseDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 17, 14);

    public override async Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player || !Creature.IsAlive)
            return;

        var step = _curseCycleIndex % 3;
        _curseCycleIndex++;

        foreach (var player in combatState.Players.Where(p => p.Creature.IsAlive))
        {
            CardModel curse = step < 2
                ? combatState.CreateCard<WitchPainCurseCard>(player)
                : combatState.CreateCard<WitchWeakenCurseCard>(player);
            await CardPileCmd.AddGeneratedCardToCombat(curse, PileType.Hand, player);
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var summon = new MoveState("MOVING_DOLLS", MovingDollsMove, new SummonIntent());
        var enhance = new MoveState("ENHANCE_DOLLS", EnhanceDollsMove, new BuffIntent(), new SingleAttackIntent(EnhanceAttackDamage));
        var release = new MoveState("CURSE_RELEASE", CurseReleaseMove, new SingleAttackIntent(CurseReleaseDamage), new DebuffIntent());

        var branch = new ConditionalBranchState("DOLL_CHECK");
        branch.AddState(summon, () => !HasAliveDolls());
        branch.AddState(enhance, HasAliveDolls);

        summon.FollowUpState = enhance;
        enhance.FollowUpState = release;
        release.FollowUpState = branch;

        return new MonsterMoveStateMachine([summon, enhance, release, branch], summon);
    }

    private bool HasAliveDolls()
    {
        return CombatState.GetTeammatesOf(Creature).Any(c => c != Creature && c.IsAlive);
    }

    private async Task MovingDollsMove(IReadOnlyList<Creature> targets)
    {
        var ctx = new ThrowingPlayerChoiceContext();
        var butler = await CreatureCmd.Add<ButlerDollMonster>(CombatState);
        await CreatureCmd.SetMaxAndCurrentHp(butler, 28m);
        await PowerCmd.Apply<MinionPower>(ctx, butler, 1m, Creature, null);

        var maid = await CreatureCmd.Add<MaidDollMonster>(CombatState);
        await CreatureCmd.SetMaxAndCurrentHp(maid, 24m);
        await PowerCmd.Apply<MinionPower>(ctx, maid, 1m, Creature, null);
    }

    private async Task EnhanceDollsMove(IReadOnlyList<Creature> targets)
    {
        var ctx = new ThrowingPlayerChoiceContext();
        var dolls = CombatState.GetTeammatesOf(Creature).Where(c => c != Creature && c.IsAlive).ToList();
        if (dolls.Count > 0)
        {
            await PowerCmd.Apply<StrengthPower>(ctx, dolls, 3m, Creature, null);
            await PowerCmd.Apply<VulnerablePower>(ctx, dolls, 2m, Creature, null);
        }

        await DamageCmd.Attack(EnhanceAttackDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }

    private async Task CurseReleaseMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(CurseReleaseDamage).FromMonster(this).WithHitFx("vfx/vfx_heavy_blunt").Execute(null);
        await PowerCmd.Apply<CruelPainPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }
}

/// <summary>
/// Boss 3：石魔。
/// 被动「模块」每回合为手牌附着「粉碎模块 / 强化模块」；若回合结束仍有粉碎模块留在手牌，则下回合释放「粉碎」并叠加「粉碎强化」。
/// </summary>
[RegisterMonster]
public sealed class GolemMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 450f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 265, 245);
    public override int MaxInitialHp => MinInitialHp;

    private static int CrushBaseDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 24, 20);
    private static int QuakeDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 17, 14);
    private static int CleaveDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 20, 17);
    private static int CleaveBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 15, 12);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<GolemModulePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var crush = new MoveState("CRUSH", CrushMove, new SingleAttackIntent(CrushBaseDamage), new BuffIntent());
        var quake = new MoveState("EARTHQUAKE", EarthquakeMove, new SingleAttackIntent(QuakeDamage), new DebuffIntent());
        var cleave = new MoveState("CLEAVE", CleaveMove, new SingleAttackIntent(CleaveDamage), new DefendIntent());

        var normalBranch = new RandomBranchState("NORMAL_RAND");
        normalBranch.AddBranch(quake, MoveRepeatType.CannotRepeat);
        normalBranch.AddBranch(cleave, MoveRepeatType.CannotRepeat);

        var checkBranch = new ConditionalBranchState("MODULE_CHECK");
        checkBranch.AddState(crush, ShouldCrush);
        checkBranch.AddState(normalBranch, () => !ShouldCrush());

        crush.FollowUpState = checkBranch;
        quake.FollowUpState = checkBranch;
        cleave.FollowUpState = checkBranch;

        return new MonsterMoveStateMachine([crush, quake, cleave, normalBranch, checkBranch], checkBranch);
    }

    private bool ShouldCrush()
    {
        return Creature.Powers.OfType<GolemModulePower>().FirstOrDefault()?.CrushingTriggeredForNextTurn == true;
    }

    private async Task CrushMove(IReadOnlyList<Creature> targets)
    {
        Creature.Powers.OfType<GolemModulePower>().FirstOrDefault()?.ConsumeCrushingFlag();
        var boost = Creature.GetPowerAmount<CrushingBoostPower>();
        var scaledDamage = (int)Math.Round(CrushBaseDamage * (1m + 0.25m * boost), MidpointRounding.AwayFromZero);

        await DamageCmd.Attack(scaledDamage).FromMonster(this).WithHitFx("vfx/vfx_heavy_blunt").Execute(null);
        await PowerCmd.Apply<CrushingBoostPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private async Task EarthquakeMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(QuakeDamage).FromMonster(this).WithHitFx("vfx/vfx_rock_shatter").Execute(null);
        await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }

    private async Task CleaveMove(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.GainBlock(Creature, CleaveBlock, ValueProp.Move, null);
        await DamageCmd.Attack(CleaveDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }
}

/// <summary>
/// 隐藏关底 Boss（由「埋剑圣地」拔剑替换）：多尔希爵士。
/// 机制：奥义-草叶斩 + 舞动的草叶 + 每 2 回合起发「保护舞动的草叶」；
/// 击败后将玩家持有的「森林之剑」升级为「真正的森林之剑」。
/// </summary>
[RegisterMonster]
public sealed class SirDorchiMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 265f;
    private int _playerTurnsElapsed;

    protected override string VanillaVisualsSlug => "leaf_slime_m";
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 210, 190);
    public override int MaxInitialHp => MinInitialHp;

    private static int GrassSlashDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 14, 12);
    private static int GrassReflectDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 5, 4);
    private static int JusticeThrustDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 14, 12);
    private static int ChargeDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 21, 18);

    public override async Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player || !Creature.IsAlive)
            return;

        _playerTurnsElapsed++;
        if (_playerTurnsElapsed >= 2 && _playerTurnsElapsed % 2 == 0)
        {
            foreach (var player in combatState.Players.Where(p => p.Creature.IsAlive))
            {
                var card = combatState.CreateCard<ProtectDancingGrassCard>(player);
                await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
            }
        }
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

        // 战胜多尔希爵士后，将「森林之剑」升级为「真正的森林之剑」。
        foreach (var player in CombatState.Players)
        {
            var forestSword = player.Relics.OfType<ForestSwordRelic>().FirstOrDefault();
            if (forestSword != null)
            {
                await RelicCmd.Replace(forestSword, ModelDb.Relic<TrueForestSwordRelic>().ToMutable());
            }
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var grassSlash = new MoveState("GRASS_BLADE_ARTS", GrassBladeArtsMove, new SingleAttackIntent(GrassSlashDamage), new DebuffIntent());
        var justice = new MoveState("JUSTICE_THRUST", JusticeThrustMove, new SingleAttackIntent(JusticeThrustDamage), new DebuffIntent());
        var charge = new MoveState("CHARGE", ChargeMove, new SingleAttackIntent(ChargeDamage), new DebuffIntent());

        grassSlash.FollowUpState = justice;
        justice.FollowUpState = charge;
        charge.FollowUpState = justice;

        return new MonsterMoveStateMachine([grassSlash, justice, charge], grassSlash);
    }

    private async Task GrassBladeArtsMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(GrassSlashDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
        await PowerCmd.Apply<DancingGrassPower>(new ThrowingPlayerChoiceContext(), targets, GrassReflectDamage, Creature, null);
    }

    private async Task JusticeThrustMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(JusticeThrustDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
        await PowerCmd.Apply<BleedPower>(new ThrowingPlayerChoiceContext(), targets, 3m, Creature, null);
    }

    private async Task ChargeMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(ChargeDamage).FromMonster(this).WithHitFx("vfx/vfx_heavy_blunt").Execute(null);
        await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }
}

/// <summary>
/// 事件精英战斗（「侍女的宿舍」）：厨房女仆。
/// 严格按原作交替释放「腐烂的食物」与「抽打（高伤 + 随机丢弃 2 张手牌）」。
/// </summary>
[RegisterMonster]
public sealed class KitchenMaidMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 370f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 84, 76);
    public override int MaxInitialHp => MinInitialHp;

    private static int RottenFoodDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 10, 8);
    private static int WhipDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 19, 16);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rotten = new MoveState("ROTTEN_FOOD", RottenFoodMove, new SingleAttackIntent(RottenFoodDamage), new DebuffIntent());
        var whip = new MoveState("WHIP_LASH", WhipLashMove, new SingleAttackIntent(WhipDamage), new DebuffIntent());

        rotten.FollowUpState = whip;
        whip.FollowUpState = rotten;

        return new MonsterMoveStateMachine([rotten, whip], rotten);
    }

    private async Task RottenFoodMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(RottenFoodDamage).FromMonster(this).WithHitFx("vfx/vfx_slime_impact").Execute(null);
        await PowerCmd.Apply<RottenFoodPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }

    private async Task WhipLashMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(WhipDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
        var ctx = new ThrowingPlayerChoiceContext();
        foreach (var target in targets)
        {
            var player = target.Player;
            var hand = player?.PlayerCombatState?.Hand?.Cards.ToList();
            if (player == null || hand == null || hand.Count == 0)
                continue;

            var rng = player.RunState.Rng.CombatCardSelection;
            for (var i = hand.Count - 1; i > 0; i--)
            {
                var j = rng.NextInt(0, i + 1);
                (hand[i], hand[j]) = (hand[j], hand[i]);
            }

            var toDiscard = hand.Take(2).ToList();
            if (toDiscard.Count > 0)
            {
                await CardCmd.Discard(ctx, toDiscard);
            }
        }
    }
}
