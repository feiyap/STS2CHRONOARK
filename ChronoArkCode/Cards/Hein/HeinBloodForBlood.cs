using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Hein;

/// <summary>
/// 13 血债血偿：2费 攻击 稀有，保留。
/// 造成 7/10 点伤害；每当海因失去生命时，该牌伤害永久增加等量值，上限为海因最大生命的 2 倍。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class HeinBloodForBlood()
    : HeinCardBase(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    [SavedProperty]
    public int PermanentBonusDamage { get; set; }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, ValueProp.Move)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, .. base.CanonicalKeywords];

    public void AddPermanentLostHpBonus(int lostAmount, int maxBonusCap)
    {
        if (lostAmount <= 0 || maxBonusCap <= 0)
            return;

        PermanentBonusDamage = Math.Min(maxBonusCap, PermanentBonusDamage + lostAmount);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue + PermanentBonusDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
    }
}
