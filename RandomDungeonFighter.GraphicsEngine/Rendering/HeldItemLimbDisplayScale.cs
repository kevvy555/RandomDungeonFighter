using System;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Computes held-item (weapon) scale for <see cref="CreatureLimbRenderer"/> so players and
/// monsters match the same on-hand weapon size.
/// </summary>
public static class HeldItemLimbDisplayScale
{
    /// <summary>
    /// Part-space span to torso-relative held-item scale conversion.
    /// The mapping is linear and intentionally unclamped so authored/generated
    /// dimensions drive final on-hand weapon size directly.
    /// </summary>
    private const float ReferenceWeaponSize = 100f;

    /// <summary>
    /// Relative weapon size vs creature torso width (same contract as <c>CharacterBodyRenderer</c>
    /// <c>weaponSize = bodySize * weaponScale</c>). Not a texture pixel multiplier.
    /// </summary>
    public static float FromPartScreenBounds(float minX, float minY, float maxX, float maxY)
    {
        if (minX >= maxX || minY >= maxY)
            return 1f;
        var boundsMax = MathF.Max(maxX - minX, maxY - minY);
        return boundsMax / ReferenceWeaponSize;
    }

    public static float Compute(IDefinitionStore? definitionStore, ItemInstance? item)
    {
        if (definitionStore is null || item is null || item.Parts.Count == 0)
            return 1f;

        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;
        foreach (var (_, part) in item.Parts)
        {
            if (!definitionStore.TryGetPart(part.DefinitionId, out var pDef))
                continue;
            var cx = (float)part.Transform.X;
            var cy = (float)part.Transform.Y;
            var pw = (float)(pDef.DefaultWidth * part.Transform.ScaleX);
            var ph = (float)(pDef.DefaultHeight * part.Transform.ScaleY);
            var radius = MathF.Sqrt(pw * pw + ph * ph) / 2f;
            minX = MathF.Min(minX, cx - radius);
            minY = MathF.Min(minY, cy - radius);
            maxX = MathF.Max(maxX, cx + radius);
            maxY = MathF.Max(maxY, cy + radius);
        }

        return FromPartScreenBounds(minX, minY, maxX, maxY);
    }
}
