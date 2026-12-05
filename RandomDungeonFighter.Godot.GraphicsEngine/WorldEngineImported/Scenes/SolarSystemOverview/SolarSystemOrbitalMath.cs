using MineIT.WorldGeneration.SolarSystem;
using global::Godot;

namespace MineIT.Godot.GraphicsEngine.Scenes.SolarSystemOverview;

public static class SolarSystemOrbitalMath
{
    public static Vector3 ComputeMapPositionSceneUnits(PlanetHeaderRecord planet, float kmPerSceneUnit)
    {
        var phase = planet.OrbitalPhaseRadians;
        var semiMajorKm = planet.OrbitDistanceAU * GraphicsEngineTuning.SolarSystemOverview.AuToKilometers;
        var eccentricity = planet.Eccentricity;
        var radiusKm = semiMajorKm * (1d - (eccentricity * eccentricity))
            / (1d + (eccentricity * Math.Cos(phase)));
        var mapAngleRadians = Mathf.DegToRad((float)planet.StaticMapAngleDegrees) + phase;
        var scale = 1f / kmPerSceneUnit;
        return new Vector3(
            (float)(radiusKm * Math.Cos(mapAngleRadians) * scale),
            0f,
            (float)(radiusKm * Math.Sin(mapAngleRadians) * scale));
    }

    public static double ComputeOuterExtentKm(IReadOnlyList<PlanetHeaderRecord> planets)
    {
        if (planets.Count == 0)
            return GraphicsEngineTuning.SolarSystemOverview.AuToKilometers;

        return planets.Max(planet => planet.OrbitDistanceAU * (1d + planet.Eccentricity))
            * GraphicsEngineTuning.SolarSystemOverview.AuToKilometers;
    }
}

internal static class SolarSystemBodyColors
{
    public static Color ResolvePlanetColor(string planetTypeHint) =>
        planetTypeHint switch
        {
            "PotentiallyHabitable" => new Color(0.29f, 0.62f, 0.50f, 1f),
            "Hot" => new Color(0.91f, 0.36f, 0.02f, 1f),
            "Icy" => new Color(0.66f, 0.84f, 0.91f, 1f),
            "Giant" => new Color(0.77f, 0.66f, 0.51f, 1f),
            "IceGiant" => new Color(0.43f, 0.71f, 1f, 1f),
            _ => new Color(0.55f, 0.45f, 0.33f, 1f),
        };

    public static Color StarColor => new(1f, 0.72f, 0.25f, 1f);

    public static Color OrbitLineColor =>
        new(0.31f, 0.70f, 1f, GraphicsEngineTuning.SolarSystemOverview.OrbitLineOpacity);
}
