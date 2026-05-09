using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Generation;

/// <summary>
/// Deterministic seed derivation for the universe hierarchy (v4 req 10.1–10.4).
/// Every seed is reproducible from the master seed alone.
/// </summary>
public static class SeedDeriver
{
    /// <summary>
    /// Derives a child region seed from a parent seed and the region's unique identity.
    /// </summary>
    public static int DeriveRegionSeed(int parentSeed, Guid regionId)
    {
        unchecked
        {
            var hash = parentSeed * 397;
            hash ^= regionId.GetHashCode();
            return hash;
        }
    }

    /// <summary>
    /// Derives a segment seed from a region seed and the segment's address.
    /// Satisfies v4 req 10.3: any segment is independently reproducible from
    /// its address and the master seed chain, without generating siblings.
    /// </summary>
    public static int DeriveSegmentSeed(int regionSeed, SegmentAddress address)
    {
        unchecked
        {
            var hash = regionSeed * 397;
            hash ^= address.SegX.GetHashCode();
            hash = hash * 397;
            hash ^= address.SegY.GetHashCode();
            hash = hash * 397;
            hash ^= address.SegZ.GetHashCode();
            return hash;
        }
    }
}
