namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Native equivalent of the legacy processing diagnostic label.
/// Legacy table background mutation was disabled; these modes are informational only.</summary>
public sealed class ProcessingDebugState
{
    private static readonly string[] Names = ["Main", "Inventory", "Queue", "Selected", "Controls", "Output", "Resources"];
    private int _active = 127;
    public string Description => "DEBUG: " + string.Join(", ", Names.Where((_, index) => (_active & (1 << index)) != 0));

    public bool Apply(int functionKey)
    {
        if (functionKey is >= 1 and <= 7) _active ^= 1 << (functionKey - 1);
        else if (functionKey == 8) _active = _active == 127 ? 0 : 127;
        else if (functionKey != 9) return false;
        return true;
    }
}
