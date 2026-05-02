using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Height;

/// <summary>
/// Part-derived vertical extents in metres (creature-local Y, upward positive).
/// </summary>
public sealed class CreatureHeightProfile
{
    public CreatureHeightProfile(float bodyMinMetres, float bodyMaxMetres,
        IReadOnlyDictionary<EntityId, (float MinMetres, float MaxMetres)> partExtents)
    {
        BodyMinMetres = bodyMinMetres;
        BodyMaxMetres = bodyMaxMetres;
        PartVerticalExtents = partExtents;
    }

    public float BodyMinMetres { get; }
    public float BodyMaxMetres { get; }
    public IReadOnlyDictionary<EntityId, (float MinMetres, float MaxMetres)> PartVerticalExtents { get; }

    /// <summary>
    /// Builds extents from non-severed parts using transform Y and height (axis-aligned vertical bounds per part).
    /// </summary>
    public static CreatureHeightProfile FromParts(IEnumerable<BodyPartComponent> parts)
    {
        double minY = double.MaxValue;
        double maxY = double.MinValue;
        var dict = new Dictionary<EntityId, (float, float)>();

        foreach (var p in parts)
        {
            if (p.IsSevered)
                continue;
            var y = p.Transform.Y;
            var h = p.Height;
            var pmin = (float)(y - h * 0.5);
            var pmax = (float)(y + h * 0.5);
            dict[p.ComponentId] = (pmin, pmax);
            minY = Math.Min(minY, pmin);
            maxY = Math.Max(maxY, pmax);
        }

        if (minY == double.MaxValue)
            return new CreatureHeightProfile(0f, 1.7f, dict);

        return new CreatureHeightProfile((float)minY, (float)maxY, dict);
    }
}
