using MineIT.WorldGeneration.Coordinates.CubeSphere;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal static class CoastalBandGridIndexing
{
  internal static bool TryResolveCellIndex(
      CubeSphereFaceId face,
      double u,
      double v,
      int cellsPerEdge,
      double faceUvExtent,
      out int index)
  {
    index = -1;
    if (!TryResolveRowCol(u, v, cellsPerEdge, faceUvExtent, out var row, out var col))
      return false;

    index = ToIndex(face, row, col, cellsPerEdge);
    return true;
  }

  internal static bool TryResolveRowCol(
      double u,
      double v,
      int cellsPerEdge,
      double faceUvExtent,
      out int row,
      out int col)
  {
    row = 0;
    col = 0;
    if (cellsPerEdge < 1 || faceUvExtent <= 0d)
      return false;

    u = Math.Clamp(u, -faceUvExtent, faceUvExtent);
    v = Math.Clamp(v, -faceUvExtent, faceUvExtent);

    var span = faceUvExtent * 2d;
    col = (int)Math.Floor(((u + faceUvExtent) / span) * cellsPerEdge);
    row = (int)Math.Floor(((v + faceUvExtent) / span) * cellsPerEdge);
    col = Math.Clamp(col, 0, cellsPerEdge - 1);
    row = Math.Clamp(row, 0, cellsPerEdge - 1);
    return true;
  }

  internal static int ToIndex(CubeSphereFaceId face, int row, int col, int cellsPerEdge) =>
      (((int)face * cellsPerEdge) + row) * cellsPerEdge + col;

  internal static CubeSphereSurfaceAddress ResolveNeighborAddress(
      CubeSphereFaceId face,
      int row,
      int col,
      int deltaRow,
      int deltaCol,
      int cellsPerEdge,
      double faceUvExtent)
  {
    var span = faceUvExtent * 2d;
    var step = span / cellsPerEdge;
    var u = -faceUvExtent + (span * (col + 0.5d) / cellsPerEdge) + (deltaCol * step);
    var v = -faceUvExtent + (span * (row + 0.5d) / cellsPerEdge) + (deltaRow * step);
    var direction = CubeSphereProjection.ToUnitSphere(new CubeSphereSurfaceAddress(face, u, v, 0d));
    return CubeSphereProjection.FromUnitSphere(direction, 0d);
  }
}
