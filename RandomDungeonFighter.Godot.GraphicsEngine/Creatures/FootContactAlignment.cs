namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Visual-only height correction to the existing collision support envelope.</summary>
public static class FootContactAlignment
{
    public static float Offset(IEnumerable<float> plantedFootBottoms, float restExtent)
    {
        if (!float.IsFinite(restExtent) || restExtent <= 0) return 0;
        var lowest = plantedFootBottoms.Where(float.IsFinite).DefaultIfEmpty(float.NaN).Min();
        if (!float.IsFinite(lowest)) return 0;
        return Math.Clamp(-restExtent / 2 - lowest, -restExtent / 2, restExtent / 2);
    }
}
