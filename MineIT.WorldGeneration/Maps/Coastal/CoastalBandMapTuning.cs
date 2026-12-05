namespace MineIT.WorldGeneration.Maps.Coastal;

/// <summary>
/// Coarse macro coastal raster settings used during planet-create bootstrap.
/// </summary>
public static class CoastalBandMapTuning
{
  /// <summary>Cells along each cube-face edge for the adjacency raster (6 × N² total cells).</summary>
  public const int GridCellsPerFaceEdge = 128;

  /// <summary>Cube-face UV extent. Use full [-1, 1] so face edges are covered on the globe.</summary>
  public const double FaceUvExtent = 1.0d;
}
