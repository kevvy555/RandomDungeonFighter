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
/// A named, typed, bounded group of segment coordinates (v4 req 4.1–4.6).
/// Regions are arbitrarily nestable and form the universal grouping model.
/// </summary>
public sealed class Region
{
    /// <summary>Unique identity for this region.</summary>
    public Guid Id { get; }

    /// <summary>Human-readable name (e.g. "Milky Way", "Iron Dungeon").</summary>
    public string Name { get; set; }

    /// <summary>Classification of this region (Galaxy, Dungeon, Forest, etc.).</summary>
    public RegionType Type { get; }

    /// <summary>Segment-coordinate bounding box this region claims.</summary>
    public RegionBounds Bounds { get; set; }

    /// <summary>
    /// The geometric shape of this region, used for segment overlap tests and tile masking.
    /// Defaults to an AABB matching <see cref="Bounds"/> when no explicit shape is provided.
    /// </summary>
    public IRegionShape Shape { get; }

    /// <summary>Deterministic seed derived from the parent region's seed.</summary>
    public int DerivedSeed { get; }

    /// <summary>Parent region. Null for the top-level universe region.</summary>
    public Region? Parent { get; }

    /// <summary>Child regions nested inside this one.</summary>
    public List<Region> Children { get; } = [];

    /// <summary>Arbitrary metadata (properties, sub-classification, etc.).</summary>
    public Dictionary<string, object> Metadata { get; } = [];

    public Region(
        Guid id,
        string name,
        RegionType type,
        RegionBounds bounds,
        int derivedSeed,
        Region? parent = null,
        IRegionShape? shape = null)
    {
        Id = id;
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Type = type ?? throw new ArgumentNullException(nameof(type));
        Bounds = bounds;
        Shape = shape ?? new AabbRegionShape(bounds);
        DerivedSeed = derivedSeed;
        Parent = parent;

        parent?.Children.Add(this);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the given address falls within this region's shape.
    /// Delegates to <see cref="Shape"/>.<see cref="IRegionShape.Overlaps"/> for the actual test.
    /// </summary>
    public bool Contains(SegmentAddress address) => Shape.Overlaps(address);

    public override string ToString() => $"{Type.Name}: {Name}";
}
