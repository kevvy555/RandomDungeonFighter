using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;

/// <summary>
/// Determines which spatial segments within a celestial body sphere are eligible
/// for dungeon generation. Segments are the unit cubes in segment-coordinate space.
/// </summary>
public sealed class SegmentAllocation
{
    public HashSet<SegmentAddress> AllocatedSegments { get; }

    private SegmentAllocation(HashSet<SegmentAddress> segments)
    {
        AllocatedSegments = segments;
    }

    /// <summary>
    /// Computes the set of allocated segments for dungeon generation within the sphere.
    /// </summary>
    public static SegmentAllocation Compute(
        SphereRegionShape sphere,
        SessionConfig config,
        int segSize,
        Random rng)
    {
        // Enumerate all segments that overlap the sphere
        var bbox = sphere.BoundingBox;
        var allOverlapping = new List<SegmentAddress>();

        for (var sz = bbox.Min.SegZ; sz <= bbox.Max.SegZ; sz++)
        for (var sy = bbox.Min.SegY; sy <= bbox.Max.SegY; sy++)
        for (var sx = bbox.Min.SegX; sx <= bbox.Max.SegX; sx++)
        {
            var addr = new SegmentAddress(sx, sy, sz);
            if (sphere.Overlaps(addr))
                allOverlapping.Add(addr);
        }

        if (config.AllSegments || allOverlapping.Count == 0)
            return new SegmentAllocation([.. allOverlapping]);

        // Random segment selection
        var targetCount = rng.Next(
            Math.Min(config.MinSegments, allOverlapping.Count),
            Math.Min(config.MaxSegments, allOverlapping.Count) + 1);
        targetCount = Math.Max(1, targetCount);

        // Fisher-Yates shuffle and take first N
        for (var i = allOverlapping.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (allOverlapping[i], allOverlapping[j]) = (allOverlapping[j], allOverlapping[i]);
        }

        var selected = new HashSet<SegmentAddress>();
        for (var i = 0; i < targetCount && i < allOverlapping.Count; i++)
            selected.Add(allOverlapping[i]);

        return new SegmentAllocation(selected);
    }

    /// <summary>Returns true if the given segment address is in the allocated set.</summary>
    public bool IsSegmentAllocated(SegmentAddress address) => AllocatedSegments.Contains(address);

    /// <summary>
    /// Returns true if an absolute tile position falls within an allocated segment.
    /// </summary>
    public bool IsTileInAllocatedSegment(long absX, long absY, long absZ, int segSize)
    {
        var segAddr = new SegmentAddress(
            (long)Math.Floor((double)absX / segSize),
            (long)Math.Floor((double)absY / segSize),
            (long)Math.Floor((double)absZ / segSize));
        return AllocatedSegments.Contains(segAddr);
    }
}
