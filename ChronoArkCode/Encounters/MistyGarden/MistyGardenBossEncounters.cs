using ChronoArk.Acts;
using ChronoArk.Monsters.MistyGarden;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Encounters.MistyGarden;

/// <summary>Boss 1：呼吸的铠甲（活体盔甲）。</summary>
[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class LivingArmorBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<CeremonialBeastBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<LivingArmorMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<LivingArmorMonster>().ToMutable(), null)];
}

/// <summary>Boss 2：魔女。</summary>
[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class WitchBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<VantomBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<WitchMonster>(), ModelDb.Monster<ButlerDollMonster>(), ModelDb.Monster<MaidDollMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<WitchMonster>().ToMutable(), null)];
}

/// <summary>Boss 3：石魔。</summary>
[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class GolemBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<TheKinBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<GolemMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<GolemMonster>().ToMutable(), null)];
}

/// <summary>隐藏关底 Boss：多尔希爵士（仅由「埋剑圣地」拔剑替换关底 Boss 触发，不进入常规随机池）。</summary>
[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class SirDorchiBossEncounter : ChronoArkBossEncounterPlaceholderBase
{
    public override bool IsValidForAct(ActModel act) => false;
    protected override EncounterModel FallbackVanillaBossEncounter => ModelDb.Encounter<CeremonialBeastBoss>();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<SirDorchiMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<SirDorchiMonster>().ToMutable(), null)];
}

/// <summary>事件精英战斗：厨房女仆（仅由「侍女的宿舍」事件触发，不进入普通遭遇池）。</summary>
[RegisterActEncounter(typeof(MistyGardenAct))]
public sealed class KitchenMaidEventEncounter : ModEncounterTemplate
{
    public override bool IsValidForAct(ActModel act) => false;
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<KitchenMaidMonster>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<KitchenMaidMonster>().ToMutable(), null)];
}
