using ChronoArk.Assets;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 体力极限（显示在调查员 Pet 脚下）：表示当前可全额恢复的生命上限；超出体力极限的治疗仅生效 33%。
/// </summary>
[RegisterPower]
public sealed class PainGaugePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArkAssetHelper.Power(nameof(PainGaugePower), "regeneration");
}

/// <summary>
/// 濒死状态（显示在调查员 Pet 脚下）：处于濒死时再次受到未格挡伤害将阵亡，只能通过露西的项链或篝火复活；受到治疗后解除濒死。
/// </summary>
[RegisterPower]
public sealed class DeathsDoorPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => ChronoArkAssetHelper.Power(nameof(DeathsDoorPower), "vulnerable");
}
