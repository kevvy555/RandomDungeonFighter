using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using System;
using System.Collections.Generic;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Shared definition of the six celestial bodies in the solar system.
/// Used by both <see cref="GameStartPipeline"/> and preview generation
/// so positions, names, and seed GUIDs stay in sync.
/// </summary>
public static class CelestialBodyDefinitions
{
    private const int RadiusMixSalt = 0x3A7F1B2C;

    public sealed record BodyTemplate(
        string DefaultName,
        double CenterX,
        double CenterY,
        double CenterZ,
        Guid SeedId);

    private static readonly BodyTemplate[] SecondaryBodies =
    [
        new("Nearby Moon",     10.5,   0.5,   0.5, new Guid("00000000-0000-0000-0000-000000000001")),
        new("Gas Giant",        0.5,  14.5,   0.5, new Guid("00000000-0000-0000-0000-000000000002")),
        new("Ice World",       -8.5,  -5.5,   8.5, new Guid("00000000-0000-0000-0000-000000000003")),
        new("Mining Asteroid",  5.5,   3.5,  -6.5, new Guid("00000000-0000-0000-0000-000000000004")),
        new("Distant Star",    22.5,   0.5,  16.5, new Guid("00000000-0000-0000-0000-000000000005")),
    ];

    /// <summary>
    /// Builds the full list of bodies: the primary body (centred on origin, using the
    /// config's <see cref="SessionConfig.CelestialBodyName"/>) followed by the five
    /// secondary bodies at fixed positions.
    /// Each body gets a <see cref="SphereRegionShape"/> with a radius chosen by a
    /// seeded RNG so the same seed always produces the same layout.
    /// </summary>
    public static List<(string Name, SphereRegionShape Shape, Guid SeedId)> BuildShapes(
        int masterSeed, string primaryName, int minRadius, int maxRadius)
    {
        var rng = new Random(masterSeed ^ RadiusMixSalt);
        int PickRadius() => minRadius >= maxRadius ? minRadius : rng.Next(minRadius, maxRadius + 1);

        var result = new List<(string, SphereRegionShape, Guid)>(6)
        {
            (primaryName, new SphereRegionShape(0.5, 0.5, 0.5, PickRadius()), Guid.Empty)
        };

        foreach (var body in SecondaryBodies)
        {
            result.Add((
                body.DefaultName,
                new SphereRegionShape(body.CenterX, body.CenterY, body.CenterZ, PickRadius()),
                body.SeedId));
        }

        return result;
    }
}
