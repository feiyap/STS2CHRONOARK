using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Monsters;

/// <summary>
/// 第一阶段通用占位怪物基类：使用原版视觉模型与简洁攻击状态机，保证五个楼层的战斗流程可直接跑通。
/// </summary>
public abstract class ChronoArkPlaceholderMonsterBase : ModMonsterTemplate
{
    protected virtual string VanillaVisualsSlug => "twig_slime_s";
    protected virtual int BaseHp => 24;
    protected virtual int BaseAttackDamage => 6;

    public override MonsterAssetProfile AssetProfile => ContentAssetProfiles.Monster(VanillaVisualsSlug);
    public override int MinInitialHp => BaseHp;
    public override int MaxInitialHp => BaseHp + 4;
    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Slime;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strikeState = new MoveState("STRIKE_MOVE", StrikeMove, new SingleAttackIntent(BaseAttackDamage));
        strikeState.FollowUpState = strikeState;
        return new MonsterMoveStateMachine([strikeState], strikeState);
    }

    private async Task StrikeMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(BaseAttackDamage)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.15f)
            .WithAttackerFx(null, AttackSfx)
            .WithHitFx("vfx/vfx_slime_impact")
            .Execute(null);
    }
}

[RegisterMonster]
public sealed class ChronoArkPlaceholderMonster : ChronoArkPlaceholderMonsterBase
{
    protected override int BaseHp => 22;
    protected override int BaseAttackDamage => 6;
}

[RegisterMonster]
public sealed class BloodyParkBossPlaceholder : ChronoArkPlaceholderMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override int BaseHp => 160;
    protected override int BaseAttackDamage => 15;
}

[RegisterMonster]
public sealed class WhiteGraveBossPlaceholder : ChronoArkPlaceholderMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override int BaseHp => 240;
    protected override int BaseAttackDamage => 18;
}

[RegisterMonster]
public sealed class ForgottenKingBossPlaceholder : ChronoArkPlaceholderMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override int BaseHp => 320;
    protected override int BaseAttackDamage => 22;
}

[RegisterMonster]
public sealed class SanctuaryGuardianBossPlaceholder : ChronoArkPlaceholderMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override int BaseHp => 280;
    protected override int BaseAttackDamage => 20;
}

[RegisterMonster]
public sealed class AzarBossPlaceholder : ChronoArkPlaceholderMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override int BaseHp => 260;
    protected override int BaseAttackDamage => 20;
}

[RegisterMonster]
public sealed class ProgramMasterBossPlaceholder : ChronoArkPlaceholderMonsterBase
{
    protected override string VanillaVisualsSlug => "leaf_slime_m";
    protected override int BaseHp => 320;
    protected override int BaseAttackDamage => 24;
}
