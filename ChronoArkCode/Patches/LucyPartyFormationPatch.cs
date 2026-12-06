using ChronoArk.Characters;
using ChronoArk.Investigators;
using ChronoArk.Monsters.Investigators;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Patching.Models;

namespace ChronoArk.Patches;

/// <summary>
/// 露西调查团战场编队站位补丁：
/// 当玩家为露西时，将露西置于最左侧，并将全部调查员 Pet 依次排列在露西右侧（护卫在露西身前），
/// 避免默认宠物布局挤成一团或掉出屏幕左侧。
/// </summary>
public sealed class LucyPartyFormationPatch : IPatchMethod
{
    private const float FirstSlotOffsetX = 132f;
    private const float SlotSpacingX = 128f;

    public static string PatchId => "chrono_ark_lucy_party_formation";
    public static string Description => "Arrange Lucy's investigator pets cleanly to the right of Lucy on the combat stage";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NCombatRoom), "PositionPlayersAndPets"),
        new(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))
    ];

    public static void Postfix(NCombatRoom __instance)
    {
        ArrangeLucyParty(__instance);
    }

    internal static void ArrangeLucyParty(NCombatRoom? room)
    {
        if (room == null || !GodotObject.IsInstanceValid(room))
            return;

        var creatures = room.CreatureNodes?.ToList();
        if (creatures == null || creatures.Count == 0)
            return;

        var lucyNode = creatures.FirstOrDefault(c =>
            GodotObject.IsInstanceValid(c) &&
            c.Entity?.Player?.Character is LucyCharacter);

        if (lucyNode?.Entity?.Player is not { } lucyPlayer)
            return;

        var partyOrder = ChronoArkPartyService.GetPartyData(lucyPlayer)?.Members
            .Select((m, idx) => (m.Id, idx))
            .ToDictionary(x => x.Id, x => x.idx, StringComparer.OrdinalIgnoreCase)
            ?? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        var petNodes = creatures
            .Where(c =>
                GodotObject.IsInstanceValid(c) &&
                c.Entity?.PetOwner == lucyPlayer &&
                c.Entity.Monster is InvestigatorPetMonsterBase)
            .OrderBy(c =>
            {
                var id = ((InvestigatorPetMonsterBase)c.Entity.Monster!).InvestigatorId;
                return partyOrder.TryGetValue(id, out var order) ? order : 99;
            })
            .ToList();

        if (petNodes.Count == 0)
            return;

        var basePos = lucyNode.Position;
        var parent = lucyNode.GetParent();

        for (var i = 0; i < petNodes.Count; i++)
        {
            var pet = petNodes[i];
            var staggerY = (i % 2 == 0) ? 8f : -12f;
            pet.Position = new Vector2(basePos.X + FirstSlotOffsetX + i * SlotSpacingX, basePos.Y + staggerY);
            if (pet.Visuals != null && GodotObject.IsInstanceValid(pet.Visuals))
            {
                pet.Visuals.Modulate = Colors.White;
            }
        }

        // Godot 2D 中子节点索引越大渲染越靠前：
        // 倒序将最后一名调查员排在露西之后、第 1 名调查员排在最前，确保第 1 位调查员始终渲染在第 2/3/4 位之前。
        if (parent != null)
        {
            var baseIndex = lucyNode.GetIndex();
            for (var i = petNodes.Count - 1; i >= 0; i--)
            {
                var pet = petNodes[i];
                if (pet.GetParent() == parent)
                {
                    var offsetFromBack = petNodes.Count - 1 - i;
                    var targetIndex = Math.Min(parent.GetChildCount() - 1, baseIndex + 1 + offsetFromBack);
                    parent.MoveChild(pet, targetIndex);
                }
            }
        }
    }
}
