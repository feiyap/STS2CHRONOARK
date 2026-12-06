using Godot;
using STS2RitsuLib.Scaffolding.Content;

namespace ChronoArk.Characters;

public sealed class ChronoArkRelicPool : TypeListRelicPoolModel
{
    public override string EnergyColorName => "chrono_ark";
    public override Color LabOutlineColor => LucyCharacter.ThemeColor;
}
