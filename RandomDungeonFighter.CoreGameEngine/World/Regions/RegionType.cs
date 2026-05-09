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
/// An extensible, named type classification for regions (v4 req 5.1–5.5).
/// The spatial engine stores and resolves region types but does not interpret them.
/// </summary>
public sealed class RegionType : IEquatable<RegionType>
{
    public string Name { get; }

    public RegionType(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Region type name must not be empty.", nameof(name));
        Name = name;
    }

    // --- Predefined cosmic types (v4 req 5.1) ---
    public static readonly RegionType Galaxy = new("Galaxy");
    public static readonly RegionType SolarSystem = new("SolarSystem");
    public static readonly RegionType CelestialBody = new("CelestialBody");

    // --- Predefined terrain types (v4 req 5.2) ---
    public static readonly RegionType Dungeon = new("Dungeon");
    public static readonly RegionType Forest = new("Forest");
    public static readonly RegionType Beach = new("Beach");
    public static readonly RegionType City = new("City");
    public static readonly RegionType Sea = new("Sea");
    public static readonly RegionType Mountain = new("Mountain");
    public static readonly RegionType Cave = new("Cave");
    public static readonly RegionType Kingdom = new("Kingdom");

    public bool Equals(RegionType? other) => other is not null && Name == other.Name;
    public override bool Equals(object? obj) => Equals(obj as RegionType);
    public override int GetHashCode() => Name.GetHashCode(StringComparison.Ordinal);
    public override string ToString() => Name;

    public static bool operator ==(RegionType? left, RegionType? right) => Equals(left, right);
    public static bool operator !=(RegionType? left, RegionType? right) => !Equals(left, right);
}
