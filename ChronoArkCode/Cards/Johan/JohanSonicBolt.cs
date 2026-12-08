using ChronoArk.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 4 音速投掷：1费 攻击 普通。造成 10/14 点伤害；若手中有「近身射击」，随机生成 3 张附带消耗和保留的无色攻击牌加入手牌。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanSonicBolt()
    : JohanCardBase(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool IgnoresTaunt => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10, ValueProp.Move),
        new CardsVar(3)
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner?.PlayerCombatState?.Hand?.Cards.Any(c => c is JohanCloseRangeShot) == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var hasCloseRange = Owner.PlayerCombatState?.Hand?.Cards.Any(c => c is JohanCloseRangeShot) == true;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (!hasCloseRange || CombatState == null)
            return;

        var colorlessAttacks = ModelDb.CardPool<ColorlessCardPool>()
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Type == CardType.Attack && c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
            .ToList();

        if (colorlessAttacks.Count == 0)
            return;

        var count = DynamicVars.Cards.IntValue;
        var rng = Owner.RunState.Rng.CombatCardGeneration;
        for (var i = 0; i < count; i++)
        {
            var picked = rng.NextItem(colorlessAttacks);
            if (picked == null)
                break;

            var generated = CombatState.CreateCard(picked, Owner);
            generated.AddKeyword(CardKeyword.Exhaust);
            generated.AddKeyword(CardKeyword.Retain);
            await CardPileCmd.AddGeneratedCardToCombat(generated, PileType.Hand, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}
