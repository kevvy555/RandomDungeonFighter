namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// A position within a single segment, expressed in tile-space floats.
/// </summary>
public readonly record struct LocalPosition(float X, float Y, float Z)
{
    public static readonly LocalPosition Zero = new(0f, 0f, 0f);

    public override string ToString() => $"({X:F2}, {Y:F2}, {Z:F2})";
}
