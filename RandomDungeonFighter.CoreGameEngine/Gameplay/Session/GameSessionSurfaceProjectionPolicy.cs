using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Hemisphere surface density-map projection for rolling-ball surface mode.
/// </summary>
public static class GameSessionSurfaceProjectionPolicy
{
    public const byte TileTypeRock = 0;
    public const byte TileTypeGrass = 1;
    public const byte TileTypeSnow = 2;
    public const double SnowCapLatitudeDegrees = 60.0;

    public readonly record struct ProjectionContext(
        int MapSize,
        double TileSize,
        double MaxDistSq,
        double AngStep,
        int CenterInt,
        double CenterTile,
        long PlayerGridPhi,
        long PlayerGridTheta,
        float FracPhi,
        float FracTheta,
        double PlayerNx,
        double PlayerNy,
        double PlayerNz,
        double EastX,
        double EastY,
        double NorthX,
        double NorthY,
        double NorthZ,
        double SphereTheta,
        double SpherePhi,
        double SphereRadius);

    public readonly record struct ProjectedTile(
        float Density,
        byte TileType,
        float LatDegrees,
        float LonDegrees,
        bool DugOverlay,
        bool EntryOverlay);

    public static ProjectionContext CreateContext(
        SphereRegionShape sphere,
        int mapSize,
        double unwrappedPhi,
        double unwrappedTheta,
        double sphereTheta,
        double spherePhi)
    {
        var tileSize = 1.0 / mapSize;
        var maxDist = sphere.Radius * Math.PI / 2.0;
        var maxDistSq = maxDist * maxDist;
        var angStep = tileSize / sphere.Radius;
        var playerGridPhi = (long)Math.Floor(unwrappedPhi / angStep);
        var playerGridTheta = (long)Math.Floor(unwrappedTheta / angStep);
        var (fracPhi, fracTheta) = GameSessionMovementPolicy.ComputeSurfaceFractionalOffsets(
            unwrappedPhi, unwrappedTheta, angStep);

        var (pnx, pny, pnz, ex, ey, northX, northY, northZ) =
            GameSessionSurfaceMovementPolicy.ComputeUnitSphereBasis(sphereTheta, spherePhi);

        return new ProjectionContext(
            mapSize,
            tileSize,
            maxDistSq,
            angStep,
            mapSize / 2,
            mapSize / 2.0,
            playerGridPhi,
            playerGridTheta,
            fracPhi,
            fracTheta,
            pnx, pny, pnz,
            ex, ey,
            northX, northY, northZ,
            sphereTheta,
            spherePhi,
            sphere.Radius);
    }

    public static ProjectedTile ProjectTile(
        ProjectionContext ctx,
        int tileX,
        int tileY,
        CelestialBodyState? digState)
    {
        var offsetX = (tileX + 0.5 - ctx.CenterTile) * ctx.TileSize;
        var offsetY = (tileY + 0.5 - ctx.CenterTile) * ctx.TileSize;
        var distSq = offsetX * offsetX + offsetY * offsetY;

        if (distSq > ctx.MaxDistSq)
            return new ProjectedTile(1f, TileTypeRock, 0f, 0f, false, false);

        var gridPhi = ctx.PlayerGridPhi + (tileX - ctx.CenterInt);
        var gridTheta = ctx.PlayerGridTheta + (tileY - ctx.CenterInt);
        var tileType = GameSessionMovementPolicy.HashTileGrid(gridPhi, gridTheta);

        var gridThetaAngle = (gridTheta + 0.5) * ctx.AngStep;
        var gridLat = 90.0 - gridThetaAngle * (180.0 / Math.PI);
        if (Math.Abs(gridLat) > SnowCapLatitudeDegrees)
            tileType = TileTypeSnow;

        float latDeg;
        float lonDeg;
        if (distSq < 1e-20)
        {
            latDeg = (float)(90.0 - ctx.SphereTheta * (180.0 / Math.PI));
            lonDeg = (float)(ctx.SpherePhi * (180.0 / Math.PI));
        }
        else
        {
            var dist = Math.Sqrt(distSq);
            var alpha = dist / ctx.SphereRadius;

            var dirE = offsetX / dist;
            var dirN = -offsetY / dist;
            var tdx = dirE * ctx.EastX + dirN * ctx.NorthX;
            var tdy = dirE * ctx.EastY + dirN * ctx.NorthY;
            var tdz = dirN * ctx.NorthZ;

            var cosA = Math.Cos(alpha);
            var sinA = Math.Sin(alpha);
            var sx = ctx.PlayerNx * cosA + tdx * sinA;
            var sy = ctx.PlayerNy * cosA + tdy * sinA;
            var sz = ctx.PlayerNz * cosA + tdz * sinA;

            var thetaTile = Math.Acos(Math.Clamp(sz, -1.0, 1.0));
            var phiTile = Math.Atan2(sy, sx);
            latDeg = (float)(90.0 - thetaTile * (180.0 / Math.PI));
            lonDeg = (float)(phiTile * (180.0 / Math.PI));
        }

        var dug = false;
        var entry = false;
        if (digState is not null)
        {
            if (digState.SurfaceGridCount > 0 && digState.IsSurfaceDug(gridPhi, gridTheta))
                dug = true;
            if (digState.SurfaceEntryPositions.Count > 0 && digState.IsSurfaceEntry(gridPhi, gridTheta))
                entry = true;
        }

        return new ProjectedTile(-1f, tileType, latDeg, lonDeg, dug, entry);
    }
}
