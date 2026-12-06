using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Powers;

/// <summary>
/// 血液逆流：每当海因失去生命时，回复等同于层数的生命值（由 <see cref="Investigators.ChronoArkPartyService" /> 触发）。
/// </summary>
[RegisterPower]
public sealed class BloodRefluxPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Power(nameof(BloodRefluxPower), "regeneration");
}
