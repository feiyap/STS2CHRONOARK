using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Enchantments;

/// <summary>石魔临时附魔「粉碎模块」：回合结束仍留在手牌时，触发石魔释放强力「粉碎」。</summary>
[RegisterEnchantment]
public sealed class CrushingModuleEnchantment : ModEnchantmentTemplate
{
    public override EnchantmentAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Enchantment(nameof(CrushingModuleEnchantment), "corrupted");
}

/// <summary>石魔临时附魔「强化模块」：打出时从 3 张随机专属牌中选择 1 张加入手牌，且本场战斗耗能 -1。</summary>
[RegisterEnchantment]
public sealed class EnhanceModuleEnchantment : ModEnchantmentTemplate
{
    public override EnchantmentAssetProfile AssetProfile => ChronoArk.Assets.ChronoArkAssetHelper.Enchantment(nameof(EnhanceModuleEnchantment), "sharp");
}
