using ChronoArk.Assets;
using MegaCrit.Sts2.Core.Entities.Cards;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Enchantments;

/// <summary>
/// 附魔「星辉 X」：
/// 当此牌位于抽牌堆或弃牌堆中时，被海拉/赛琳娜检视读取耗能时额外计入 +Amount（不改变抽入手牌后的实际打出耗能）。
/// 可叠加，持续本场战斗。
/// </summary>
[RegisterEnchantment]
public sealed class StarlightEnchantment : ModEnchantmentTemplate
{
    public override bool IsStackable => true;
    public override bool ShowAmount => true;

    public override EnchantmentAssetProfile AssetProfile =>
        ChronoArkAssetHelper.Enchantment(nameof(StarlightEnchantment), "sharp");

    public override bool CanEnchantCardType(CardType cardType) =>
        cardType is CardType.Attack or CardType.Skill or CardType.Power;
}

/// <summary>
/// 附魔「月之祝福」：
/// 使卡牌在本场战斗内耗能 +2，并获得额外释放 1 次（每层额外 +1 次重放）。
/// </summary>
[RegisterEnchantment]
public sealed class LunarBlessingEnchantment : ModEnchantmentTemplate
{
    public override bool IsStackable => true;
    public override bool ShowAmount => true;

    public override EnchantmentAssetProfile AssetProfile =>
        ChronoArkAssetHelper.Enchantment(nameof(LunarBlessingEnchantment), "sharp");

    public override bool CanEnchantCardType(CardType cardType) =>
        cardType is CardType.Attack or CardType.Skill or CardType.Power;

    protected override void OnEnchant()
    {
        Card.EnergyCost.AddThisCombat(2);
    }

    public override int EnchantPlayCount(int originalPlayCount) => originalPlayCount + Amount;
}
