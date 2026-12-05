using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal static class MacroCoastalAdjacencyRasterBuilder
{
  public static CoastalBandGrid Build(
      PlanetDefinition planet,
      int cellsPerEdge,
      double faceUvExtent)
  {
    ArgumentNullException.ThrowIfNull(planet);
    ArgumentOutOfRangeException.ThrowIfLessThan(cellsPerEdge, 2);
    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(faceUvExtent, 0d);

    var mask = MacroOceanLandMaskBuilder.Build(planet, cellsPerEdge, faceUvExtent);
    var seaLevel = planet.Terrain.Profile.SeaLevelMeters;
    var totalCells = mask.IsOcean.Length;
    var evaluations = new CoastalMapEvaluation[totalCells];

    foreach (CubeSphereFaceId face in Enum.GetValues<CubeSphereFaceId>())
    {
      for (var row = 0; row < cellsPerEdge; row++)
      {
        for (var col = 0; col < cellsPerEdge; col++)
        {
          var index = CoastalBandGridIndexing.ToIndex(face, row, col, cellsPerEdge);
          var macroShelf = Terrain.Height.TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(
              planet,
              mask.CellCenterDirections[index]);
          evaluations[index] = ClassifyCell(
              macroShelf,
              seaLevel,
              mask.IsOcean[index],
              mask.TouchesOcean[index],
              mask.TouchesLand[index]);
        }
      }
    }

    return new CoastalBandGrid(cellsPerEdge, faceUvExtent, evaluations);
  }

  private static CoastalMapEvaluation ClassifyCell(
      double macroShelfHeightMeters,
      double seaLevelMeters,
      bool ocean,
      bool touchesOcean,
      bool touchesLand)
  {
    var request = new CoastalMapSampleRequest(
        HeightMeters: macroShelfHeightMeters,
        SeaLevelMeters: seaLevelMeters,
        MacroShelfHeightMeters: macroShelfHeightMeters,
        WaterDepthMeters: ocean ? Math.Max(0d, seaLevelMeters - macroShelfHeightMeters) : 0d,
        WaterBodyKind: default,
        EnableOceanOpenWater: true,
        InBasinDepression: false,
        OnBasinRim: false);

    if (ocean)
    {
      if (touchesLand)
      {
        return new CoastalMapEvaluation(
            CoastalRealm.Coast,
            CoastalBand.IntertidalZone,
            SeaBiome.NearshoreSea);
      }

      var band = CoastalBandClassifier.Classify(CoastalRealm.Ocean, request);
      return new CoastalMapEvaluation(
          CoastalRealm.Ocean,
          band,
          CoastalBandClassifier.MapSeaBiome(band));
    }

    if (touchesOcean)
    {
      return new CoastalMapEvaluation(
          CoastalRealm.Coast,
          CoastalBand.DryBeach,
          SeaBiome.None);
    }

    var inlandBand = CoastalBandClassifier.Classify(CoastalRealm.Inland, request);
    return new CoastalMapEvaluation(
        CoastalRealm.Inland,
        inlandBand,
        CoastalBandClassifier.MapSeaBiome(inlandBand));
  }

}
