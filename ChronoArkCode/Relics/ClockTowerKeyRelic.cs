using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.RelicPools;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Relics;

/// <summary>
/// 真结局分流密钥遗物：持有该遗物通关第 3 层时，第 4 层将分流进入「数据空间」。
/// </summary>
[RegisterRelic(typeof(EventRelicPool))]
public sealed class ClockTowerKeyRelic : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Relic(nameof(ClockTowerKeyRelic), "burning_blood");
}
