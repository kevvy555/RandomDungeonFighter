using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Regions;

/// <summary>
/// Axis-aligned bounding box in segment coordinates.
/// Used as a spatial utility and as the default bounding box for regions.
/// Regions may use an <see cref="IRegionShape"/> for finer-grained overlap and tile masking.
/// </summary>
public readonly record struct RegionBounds(SegmentAddress Min, SegmentAddress Max)
{
    /// <summary>
    /// Returns <see langword="true"/> if the given segment address is inside (inclusive) this bounding box.
    /// </summary>
    public bool Contains(SegmentAddress address) =>
        address.SegX >= Min.SegX && address.SegX <= Max.SegX &&
        address.SegY >= Min.SegY && address.SegY <= Max.SegY &&
        address.SegZ >= Min.SegZ && address.SegZ <= Max.SegZ;

    /// <summary>
    /// Returns the smallest bounding box that contains both <paramref name="a"/> and <paramref name="b"/>.
    /// </summary>
    public static RegionBounds Union(RegionBounds a, RegionBounds b) => new(
        new SegmentAddress(
            Math.Min(a.Min.SegX, b.Min.SegX),
            Math.Min(a.Min.SegY, b.Min.SegY),
            Math.Min(a.Min.SegZ, b.Min.SegZ)),
        new SegmentAddress(
            Math.Max(a.Max.SegX, b.Max.SegX),
            Math.Max(a.Max.SegY, b.Max.SegY),
            Math.Max(a.Max.SegZ, b.Max.SegZ)));

    public override string ToString() => $"[{Min} .. {Max}]";
}
