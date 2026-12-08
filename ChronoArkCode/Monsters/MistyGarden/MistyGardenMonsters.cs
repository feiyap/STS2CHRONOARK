using ChronoArk.Assets;
using ChronoArk.Cards.MistyGarden;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Monsters.MistyGarden;

public abstract class MistyMonsterBase : ModMonsterTemplate
{
    protected virtual string VanillaVisualsSlug => "twig_slime_s";
    protected virtual float TargetVisualHeight => 320f;
    public override MonsterAssetProfile AssetProfile => ContentAssetProfiles.Monster(VanillaVisualsSlug);
    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Slime;

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        ChronoArkAssetHelper.CreateMonsterVisuals(GetType().Name, TargetVisualHeight);
}

/// <summary>草刺猬：无荆棘被动，每回合使用「飞身撞击」。</summary>
[RegisterMonster]
public sealed class GrassHedgehogMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 195f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 18, 16);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 21, 19);
    private static int TackleDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var tackle = new MoveState("FLYING_TACKLE", FlyingTackleMove, new SingleAttackIntent(TackleDamage));
        tackle.FollowUpState = tackle;
        return new MonsterMoveStateMachine([tackle], tackle);
    }

    private async Task FlyingTackleMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(TackleDamage).FromMonster(this)
            .WithAttackerAnim("Attack", 0.15f)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);
    }
}

/// <summary>三叠草刺猬：被动「三叠草刺猬」（2 层，减伤 50%，受 2 次伤害后解除）；每回合「飞身撞击」。</summary>
[RegisterMonster]
public sealed class TripleHedgehogMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 255f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 42, 38);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 46, 42);
    private static int TackleDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<TripleHedgehogPower>(new ThrowingPlayerChoiceContext(), Creature, 2m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var tackle = new MoveState("FLYING_TACKLE", FlyingTackleMove, new SingleAttackIntent(TackleDamage));
        tackle.FollowUpState = tackle;
        return new MonsterMoveStateMachine([tackle], tackle);
    }

    private async Task FlyingTackleMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(TackleDamage).FromMonster(this)
            .WithAttackerAnim("Attack", 0.15f)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);
    }
}

/// <summary>魔法石像：交替「黑暗火花」（伤害+虚弱）与「邪恶光环」（全体友方获得力量）。</summary>
[RegisterMonster]
public sealed class MageStatueMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 275f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 23, 21);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 27, 25);
    private static int SparkDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);
    private static int AuraStrength => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 3, 2);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spark = new MoveState("DARK_SPARK", DarkSparkMove, new SingleAttackIntent(SparkDamage), new DebuffIntent());
        var aura = new MoveState("EVIL_AURA", EvilAuraMove, new BuffIntent());
        spark.FollowUpState = aura;
        aura.FollowUpState = spark;
        return new MonsterMoveStateMachine([spark, aura], spark);
    }

    private async Task DarkSparkMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(SparkDamage).FromMonster(this)
            .WithAttackerAnim("Attack", 0.15f)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(null);
        await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }

    private async Task EvilAuraMove(IReadOnlyList<Creature> targets)
    {
        var allies = CombatState.GetTeammatesOf(Creature).Where(c => c.IsAlive).ToList();
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), allies, AuraStrength, Creature, null);
    }
}

/// <summary>士兵石像：被动「嘲讽」；循环「剑盾猛击」与「枪刺」。</summary>
[RegisterMonster]
public sealed class SoldierStatueMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 345f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 44, 40);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 48, 44);
    private static int BashDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 10, 8);
    private static int BashBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 8, 6);
    private static int ThrustDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 13, 11);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<TauntPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bash = new MoveState("SHIELD_BASH", ShieldBashMove, new SingleAttackIntent(BashDamage), new DefendIntent());
        var thrust = new MoveState("SPEAR_THRUST", SpearThrustMove, new SingleAttackIntent(ThrustDamage));
        bash.FollowUpState = thrust;
        thrust.FollowUpState = bash;
        return new MonsterMoveStateMachine([bash, thrust], bash);
    }

    private async Task ShieldBashMove(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.GainBlock(Creature, BashBlock, ValueProp.Move, null);
        await DamageCmd.Attack(BashDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
    }

    private async Task SpearThrustMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(ThrustDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }
}

/// <summary>女仆人偶：交替「惊悚的刀法」与「精巧的刀法（出血）」。</summary>
[RegisterMonster]
public sealed class MaidDollMonster : MistyMonsterBase
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 38, 34);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 42, 38);
    private static int EerieDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 11, 9);
    private static int FineDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 7, 6);
    private static int BleedStacks => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 3, 2);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var eerie = new MoveState("EERIE_KNIFEWORK", EerieKnifeworkMove, new SingleAttackIntent(EerieDamage));
        var fine = new MoveState("FINE_KNIFEWORK", FineKnifeworkMove, new SingleAttackIntent(FineDamage), new DebuffIntent());
        eerie.FollowUpState = fine;
        fine.FollowUpState = eerie;
        return new MonsterMoveStateMachine([eerie, fine], eerie);
    }

    private async Task EerieKnifeworkMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(EerieDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }

    private async Task FineKnifeworkMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(FineDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
        await PowerCmd.Apply<BleedPower>(new ThrowingPlayerChoiceContext(), targets, BleedStacks, Creature, null);
    }
}

/// <summary>执事人偶：被动「嘲讽」；循环「执事礼仪」与「餐刀突刺」。</summary>
[RegisterMonster]
public sealed class ButlerDollMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 335f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 44, 40);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 48, 44);
    private static int EtiquetteBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 10, 8);
    private static int KnifeDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<TauntPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var etiquette = new MoveState("BUTLER_ETIQUETTE", EtiquetteMove, new DefendIntent(), new BuffIntent());
        var stab = new MoveState("KNIFE_THRUST", KnifeThrustMove, new SingleAttackIntent(KnifeDamage));
        etiquette.FollowUpState = stab;
        stab.FollowUpState = etiquette;
        return new MonsterMoveStateMachine([etiquette, stab], etiquette);
    }

    private async Task EtiquetteMove(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.GainBlock(Creature, EtiquetteBlock, ValueProp.Move, null);
        var allies = CombatState.GetTeammatesOf(Creature).Where(c => c.IsAlive).ToList();
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), allies, 1m, Creature, null);
    }

    private async Task KnifeThrustMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(KnifeDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }
}

/// <summary>见习女仆：无被动，每回合固定使用「打扫院子」造成 5/6 点伤害并向玩家抽牌堆加入 1 张「抖落灰尘」。</summary>
[RegisterMonster]
public sealed class ApprenticeMaidMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 280f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 21, 19);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 24, 22);
    private static int SweepDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var sweep = new MoveState("CLEAN_YARD", CleanYardMove, new SingleAttackIntent(SweepDamage), new StatusIntent(1));
        sweep.FollowUpState = sweep;
        return new MonsterMoveStateMachine([sweep], sweep);
    }

    private async Task CleanYardMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(SweepDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await CardPileCmd.AddToCombatAndPreview<ShakeOffDustCard>(targets, PileType.Draw, 1, null, CardPilePosition.Random);
    }
}

/// <summary>着魔的餐桌（弱小遭遇怪物）：交替「餐桌礼仪」与「喝茶时间（治疗友军 + 自身获得一杯热茶）」。</summary>
[RegisterMonster]
public sealed class PossessedTableMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 245f;
    public bool StartWithTea { get; set; }

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 19, 17);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 22, 20);
    private static int MannersDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);
    private static int TeaHeal => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 5, 4);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var manners = new MoveState("TABLE_MANNERS", TableMannersMove, new SingleAttackIntent(MannersDamage));
        var tea = new MoveState("TEA_TIME", TeaTimeMove, new BuffIntent());
        manners.FollowUpState = tea;
        tea.FollowUpState = manners;
        return new MonsterMoveStateMachine([manners, tea], StartWithTea ? tea : manners);
    }

    private async Task TableMannersMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(MannersDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
    }

    private async Task TeaTimeMove(IReadOnlyList<Creature> targets)
    {
        var lowestAlly = CombatState.GetTeammatesOf(Creature)
            .Where(c => c.IsAlive)
            .OrderBy(c => c.CurrentHp)
            .FirstOrDefault();
        if (lowestAlly != null)
        {
            await CreatureCmd.Heal(lowestAlly, TeaHeal);
        }

        await PowerCmd.Apply<HotTeaPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }
}

/// <summary>木匠人偶：被动「嘲讽」+「嘎吱响的木关节」；随机释放「敲锤子」与「拉锯子」。</summary>
[RegisterMonster]
public sealed class CarpenterDollMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 405f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 102, 94);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 110, 100);
    private static int HammerDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 13, 11);
    private static int SawDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 9, 7);
    private static int SawBleed => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 4, 3);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var ctx = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<TauntPower>(ctx, Creature, 1m, Creature, null);
        await PowerCmd.Apply<CreakingJointsPower>(ctx, Creature, 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hammer = new MoveState("HAMMER_STRIKE", HammerMove, new SingleAttackIntent(HammerDamage), new DebuffIntent());
        var saw = new MoveState("SAW_SLASH", SawMove, new SingleAttackIntent(SawDamage), new DebuffIntent());
        var branch = new RandomBranchState("RAND");
        branch.AddBranch(hammer, MoveRepeatType.CannotRepeat);
        branch.AddBranch(saw, MoveRepeatType.CannotRepeat);
        hammer.FollowUpState = branch;
        saw.FollowUpState = branch;
        return new MonsterMoveStateMachine([hammer, saw, branch], branch);
    }

    private async Task HammerMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(HammerDamage).FromMonster(this).WithHitFx("vfx/vfx_heavy_blunt").Execute(null);
        var ctx = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<FrailPower>(ctx, targets, 2m, Creature, null);
        await PowerCmd.Apply<WeakPower>(ctx, targets, 1m, Creature, null);
    }

    private async Task SawMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(SawDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
        await PowerCmd.Apply<BleedPower>(new ThrowingPlayerChoiceContext(), targets, SawBleed, Creature, null);
    }
}

/// <summary>法洛斯教团战士：「连续斩击」（二连斩）。</summary>
[RegisterMonster]
public sealed class PharosWarriorMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 325f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 34, 30);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 38, 34);
    private static int SlashDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 5, 4);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash = new MoveState("CONTINUOUS_SLASH", ContinuousSlashMove, new MultiAttackIntent(SlashDamage, 2));
        slash.FollowUpState = slash;
        return new MonsterMoveStateMachine([slash], slash);
    }

    private async Task ContinuousSlashMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(SlashDamage).WithHitCount(2).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }
}

/// <summary>法洛斯教团魔法师：「火浪滔天」。</summary>
[RegisterMonster]
public sealed class PharosMageMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 295f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 29, 26);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 33, 30);
    private static int FlameDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 10, 8);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wave = new MoveState("FLAME_WAVE", FlameWaveMove, new SingleAttackIntent(FlameDamage), new DebuffIntent());
        wave.FollowUpState = wave;
        return new MonsterMoveStateMachine([wave], wave);
    }

    private async Task FlameWaveMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(FlameDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await PowerCmd.Apply<BurnPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }
}

/// <summary>法洛斯教团坦克：被动「嘲讽」；迷雾庭院使用「巨斧」。</summary>
[RegisterMonster]
public sealed class PharosTankMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 355f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 46, 42);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 50, 46);
    private static int AxeDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<TauntPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var axe = new MoveState("GREAT_AXE", GreatAxeMove, new SingleAttackIntent(AxeDamage));
        axe.FollowUpState = axe;
        return new MonsterMoveStateMachine([axe], axe);
    }

    private async Task GreatAxeMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(AxeDamage).FromMonster(this).WithHitFx("vfx/vfx_heavy_blunt").Execute(null);
    }
}

/// <summary>法洛斯教团治疗师：循环「单体治疗」「群体治疗」「神圣干扰」。</summary>
[RegisterMonster]
public sealed class PharosHealerMonster : MistyMonsterBase
{
    protected override float TargetVisualHeight => 295f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 29, 26);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 32, 29);
    private static int SingleHeal => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 12, 10);
    private static int GroupHeal => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 8, 6);
    private static int DisruptDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var single = new MoveState("SINGLE_HEAL", SingleHealMove, new BuffIntent());
        var group = new MoveState("GROUP_HEAL", GroupHealMove, new BuffIntent());
        var disrupt = new MoveState("DISRUPT", DisruptMove, new SingleAttackIntent(DisruptDamage), new DebuffIntent());
        single.FollowUpState = group;
        group.FollowUpState = disrupt;
        disrupt.FollowUpState = single;
        return new MonsterMoveStateMachine([single, group, disrupt], single);
    }

    private async Task SingleHealMove(IReadOnlyList<Creature> targets)
    {
        var lowest = CombatState.GetTeammatesOf(Creature).Where(c => c.IsAlive).OrderBy(c => c.CurrentHp).FirstOrDefault();
        if (lowest != null)
            await CreatureCmd.Heal(lowest, SingleHeal);
    }

    private async Task GroupHealMove(IReadOnlyList<Creature> targets)
    {
        foreach (var ally in CombatState.GetTeammatesOf(Creature).Where(c => c.IsAlive))
        {
            await CreatureCmd.Heal(ally, GroupHeal);
        }
    }

    private async Task DisruptMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(DisruptDamage).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }
}

/// <summary>三头犬（迷雾庭院精英）：双头撕咬 → 地狱咆哮 → 三连扑咬。</summary>
[RegisterMonster]
public sealed class CerberusMonster : MistyMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override float TargetVisualHeight => 395f;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 112, 102);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 118, 108);
    private static int DoubleBiteDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 8, 7);
    private static int RoarDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);
    private static int TripleBiteDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 7, 6);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var doubleBite = new MoveState("DOUBLE_BITE", DoubleBiteMove, new MultiAttackIntent(DoubleBiteDamage, 2));
        var roar = new MoveState("HELL_ROAR", HellRoarMove, new SingleAttackIntent(RoarDamage), new DebuffIntent());
        var tripleBite = new MoveState("TRIPLE_BITE", TripleBiteMove, new MultiAttackIntent(TripleBiteDamage, 3));
        doubleBite.FollowUpState = roar;
        roar.FollowUpState = tripleBite;
        tripleBite.FollowUpState = doubleBite;
        return new MonsterMoveStateMachine([doubleBite, roar, tripleBite], doubleBite);
    }

    private async Task DoubleBiteMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(DoubleBiteDamage).WithHitCount(2).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }

    private async Task HellRoarMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(RoarDamage).FromMonster(this).WithHitFx("vfx/vfx_heavy_blunt").Execute(null);
        var ctx = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<BurnPower>(ctx, targets, 2m, Creature, null);
        await PowerCmd.Apply<VulnerablePower>(ctx, targets, 1m, Creature, null);
    }

    private async Task TripleBiteMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(TripleBiteDamage).WithHitCount(3).FromMonster(this).WithHitFx("vfx/vfx_attack_slash").Execute(null);
    }
}
