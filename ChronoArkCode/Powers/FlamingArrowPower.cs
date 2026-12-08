using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 烈焰箭：持续 2 回合；每层使「近身射击」附带给予 1 层灼烧。
/// </summary>
[RegisterPower]
public sealed class FlamingArrowPower : TimedStackPowerBase
{
    protected override int DefaultDurationTurns => 2;
    public override PowerType Type => PowerType.Buff;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(FlamingArrowPower), "accuracy");
}
