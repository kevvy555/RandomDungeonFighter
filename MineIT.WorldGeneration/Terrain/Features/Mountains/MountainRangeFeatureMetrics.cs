namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public static class MountainRangeFeatureMetrics
{
  private const double PlanetCircumferenceLengthFraction = 0.40d;
  private const double PlanetCircumferenceWidthFraction = 0.20d;
  private const double MetersPerKilometer = 1_000d;

  public static double ComputeSpineLengthMeters(IReadOnlyList<SurfaceFeaturePoint> spinePoints)
  {
    if (spinePoints.Count < 2)
      return 0d;

    var length = 0d;
    for (var i = 1; i < spinePoints.Count; i++)
    {
      var dx = spinePoints[i].XMeters - spinePoints[i - 1].XMeters;
      var dz = spinePoints[i].ZMeters - spinePoints[i - 1].ZMeters;
      length += Math.Sqrt((dx * dx) + (dz * dz));
    }

    return length;
  }

  public static MountainRangeTier ClassifyTier(
    double spineLengthMeters,
    double coreWidthMeters,
    double maxHeightMeters)
  {
    var lengthKm = spineLengthMeters / MetersPerKilometer;
    var widthKm = coreWidthMeters / MetersPerKilometer;

    MountainRangeTier best = MountainRangeTier.MountainCluster;
    var bestDistance = double.MaxValue;
    foreach (var tier in Enum.GetValues<MountainRangeTier>())
    {
      var spec = MountainRangeTierGeometry.GetSpec(tier);
      var distance = TierDistance(lengthKm, widthKm, maxHeightMeters, spec);
      if (distance < bestDistance)
      {
        bestDistance = distance;
        best = tier;
      }
    }

    return best;
  }

  public static double ClampLengthToPlanet(double lengthMeters, double planetRadiusMeters) =>
    Math.Min(lengthMeters, ComputePlanetMaxLengthMeters(planetRadiusMeters));

  public static double ClampWidthToPlanet(double widthMeters, double planetRadiusMeters) =>
    Math.Min(widthMeters, ComputePlanetMaxWidthMeters(planetRadiusMeters));

  public static double ComputePlanetMaxLengthMeters(double planetRadiusMeters) =>
    (2d * Math.PI * planetRadiusMeters) * PlanetCircumferenceLengthFraction;

  public static double ComputePlanetMaxWidthMeters(double planetRadiusMeters) =>
    (2d * Math.PI * planetRadiusMeters) * PlanetCircumferenceWidthFraction;

  private static double TierDistance(
    double lengthKm,
    double widthKm,
    double heightMeters,
    MountainRangeTierGeometry.TierSpec spec)
  {
    var lengthMid = (spec.LengthMinKm + spec.LengthMaxKm) * 0.5d;
    var widthMid = (spec.WidthMinKm + spec.WidthMaxKm) * 0.5d;
    var heightMid = (spec.HeightMinMeters + spec.HeightMaxMeters) * 0.5d;
    var lengthSpan = Math.Max(spec.LengthMaxKm - spec.LengthMinKm, 1d);
    var widthSpan = Math.Max(spec.WidthMaxKm - spec.WidthMinKm, 1d);
    var heightSpan = Math.Max(spec.HeightMaxMeters - spec.HeightMinMeters, 1d);
    var lengthDelta = (lengthKm - lengthMid) / lengthSpan;
    var widthDelta = (widthKm - widthMid) / widthSpan;
    var heightDelta = (heightMeters - heightMid) / heightSpan;
    return (lengthDelta * lengthDelta) + (widthDelta * widthDelta) + (heightDelta * heightDelta);
  }
}
