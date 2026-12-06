using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ChronoArk.Cards.Johan;

/// <summary>
/// 10 海市蜃楼：2/1费 能力 稀有，保留。下个回合结束前，使所有「保留」的手牌获得重放 1。
/// </summary>
[RegisterCard(typeof(ChronoArkCardPool))]
public sealed class JohanMirage()
    : JohanCardBase(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 持续本回合 + 下回合（共 2 回合结束时归零），施加在约翰 Pet 身上。
        var caster = CardOwnerService.GetEffectiveCasterCreature(this) ?? Owner.Creature;
        await PowerCmd.Apply<MiragePower>(choiceContext, caster, 2m, caster, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
