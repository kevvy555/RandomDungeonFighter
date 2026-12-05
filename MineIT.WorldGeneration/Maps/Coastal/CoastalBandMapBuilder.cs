using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Maps.Coastal;

public static class CoastalBandMapBuilder
{
  public static CoastalBandMap Build(PlanetDefinition planet, int samplesPerFace)
  {
    ArgumentNullException.ThrowIfNull(planet);
    _ = samplesPerFace;

    if (!planet.ResolvedFeatureFlags.EnableOceanOpenWater)
      return CoastalBandMap.Empty;

    if (!OpenOceanSupportEvaluator.SupportsOpenOcean(planet))
      return CoastalBandMap.Empty;

    var grid = MacroCoastalAdjacencyRasterBuilder.Build(
        planet,
        CoastalBandMapTuning.GridCellsPerFaceEdge,
        CoastalBandMapTuning.FaceUvExtent);

    return CoastalBandMap.FromGrid(grid);
  }

  internal static double MeasureOceanRealmFractionAtSampleSites(PlanetDefinition planet, int samplesPerFace)
  {
    ArgumentNullException.ThrowIfNull(planet);
    _ = samplesPerFace;

    if (!planet.ResolvedFeatureFlags.EnableOceanOpenWater
        || !OpenOceanSupportEvaluator.SupportsOpenOcean(planet))
      return 0d;

    var grid = planet.ResolvedCoastalBandMap.Grid;
    if (grid is null)
      return 0d;

    var oceanCount = grid.CountWhere(evaluation => evaluation.Realm == CoastalRealm.Ocean);
    var total = 6 * grid.CellsPerEdge * grid.CellsPerEdge;
    return total == 0 ? 0d : oceanCount / (double)total;
  }

  internal static double MeasureMacroSubmergedFraction(PlanetDefinition planet)
  {
    ArgumentNullException.ThrowIfNull(planet);

    var grid = planet.ResolvedCoastalBandMap.Grid;
    if (grid is null)
      return 0d;

    var submergedCount = grid.CountWhere(evaluation =>
        evaluation.Realm is CoastalRealm.Ocean
        || (evaluation.Realm == CoastalRealm.Coast && evaluation.Band == CoastalBand.IntertidalZone));
    var total = 6 * grid.CellsPerEdge * grid.CellsPerEdge;
    return total == 0 ? 0d : submergedCount / (double)total;
  }
}
