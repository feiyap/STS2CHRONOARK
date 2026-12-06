using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Acts;

/// <summary>
/// 超时空方舟楼层公共基类：第一阶段复用指定原版楼层的背景/地图/音效/宝箱资源作为安全占位，
/// 后续可直接通过覆写 <see cref="AssetProfile" /> 与音频属性替换为自定义资源。
/// </summary>
public abstract class ChronoArkActBase : ModActTemplate
{
    protected abstract ActModel FallbackVanillaAct { get; }
    protected abstract string FallbackVanillaActFolderName { get; }

    public override ActAssetProfile AssetProfile =>
        ContentAssetProfiles.FromVanillaActId(FallbackVanillaActFolderName) with
        {
            ChestSpineResourcePath = FallbackVanillaAct.ChestSpineResourcePath
        };

    // 返回 -1 避免污染原版 ModelDb.ActsByIndex（防止 ActModel.GetDefaultList 因索引 3 无 IsDefault 章节而抛异常，
    // 且让 1~3 层随机/强制/仅原版模式及第 4 层分流完全由 ChronoArkActRegistration 与补丁精确控制）。
    public override int Index => -1;
    public override bool IsDefault => false;

    public override bool IsUnlocked(UnlockState unlockState) => true;

    public override IEnumerable<AncientEventModel> AllAncients => FallbackVanillaAct.AllAncients;

    public override string ChestOpenSfx => FallbackVanillaAct.ChestOpenSfx;
    public override string[] BgMusicOptions => FallbackVanillaAct.BgMusicOptions;
    public override string[] MusicBankPaths => FallbackVanillaAct.MusicBankPaths;
    public override string AmbientSfx => FallbackVanillaAct.AmbientSfx;
    public override string ChestSpineSkinNameNormal => FallbackVanillaAct.ChestSpineSkinNameNormal;
    public override string ChestSpineSkinNameStroke => FallbackVanillaAct.ChestSpineSkinNameStroke;

    public override IEnumerable<AncientEventModel> GetUnlockedAncients(UnlockState state)
    {
        return FallbackVanillaAct.GetUnlockedAncients(state);
    }

    protected override void ApplyActDiscoveryOrderModifications(UnlockState unlockState)
    {
    }

    public override MapPointTypeCounts GetMapPointTypes(Rng mapRng)
    {
        return FallbackVanillaAct.GetMapPointTypes(mapRng);
    }
}
