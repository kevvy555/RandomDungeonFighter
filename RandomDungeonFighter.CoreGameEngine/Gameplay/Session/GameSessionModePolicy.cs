using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Surface/underground mode transitions and entry/exit geometry for <see cref="GameSessionController"/>.
/// </summary>
public static class GameSessionModePolicy
{
    /// <summary>Computed inward entry point one tile below the surface.</summary>
    public readonly record struct InwardEntryPoint(
        SegmentAddress SegAddr,
        int CenterTileX,
        int CenterTileY,
        long AbsZ,
        long AbsXCenter,
        long AbsYCenter,
        double DirZ);

    /// <summary>Recovered spherical coordinates after exiting underground.</summary>
    public readonly record struct SurfaceAngleRecovery(
        double SphereTheta,
        double SpherePhi,
        double UnwrappedPhi,
        double UnwrappedTheta);

    /// <summary>
    /// Returns true if at least one dug tile exists in the 3x3 neighbourhood around the entry.
    /// </summary>
    public static bool HasDugTileNearEntry(CelestialBodyState digState, long absXCenter, long absYCenter, long absZ)
    {
        for (var dy = -1; dy <= 1; dy++)
        for (var dx = -1; dx <= 1; dx++)
        {
            if (digState.IsDug(absXCenter + dx, absYCenter + dy, absZ))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Depth sign: +1 when Z increases toward centre, -1 for north-pole style entry.
    /// </summary>
    public static int ComputeDigEntryDepthSign(double dirZ)
        => dirZ < -0.1 ? -1 : 1;

    /// <summary>
    /// Computes the 3D entry point one tile inward from the selected surface entry.
    /// </summary>
    public static InwardEntryPoint? ComputeInwardEntryPoint(
        SphereRegionShape sphere,
        CelestialBodyState digState,
        int segmentSizeTiles,
        int currentSurfaceEntryIndex,
        double sphereTheta,
        double spherePhi)
    {
        var size = segmentSizeTiles;
        var tileUnit = 1.0 / size;

        var entries = digState.SurfaceEntryPositions;
        double surfaceX, surfaceY, surfaceZ;
        if (entries is { Count: > 0 } &&
            currentSurfaceEntryIndex >= 0 && currentSurfaceEntryIndex < entries.Count)
        {
            var e = entries[currentSurfaceEntryIndex];
            surfaceX = e.AbsX * tileUnit;
            surfaceY = e.AbsY * tileUnit;
            surfaceZ = e.AbsZ * tileUnit;
        }
        else
        {
            surfaceX = sphere.CenterX + sphere.Radius * Math.Sin(sphereTheta) * Math.Cos(spherePhi);
            surfaceY = sphere.CenterY + sphere.Radius * Math.Sin(sphereTheta) * Math.Sin(spherePhi);
            surfaceZ = sphere.CenterZ + sphere.Radius * Math.Cos(sphereTheta);
        }

        var dirX = sphere.CenterX - surfaceX;
        var dirY = sphere.CenterY - surfaceY;
        var dirZ = sphere.CenterZ - surfaceZ;
        var dirLen = Math.Sqrt(dirX * dirX + dirY * dirY + dirZ * dirZ);
        if (dirLen < 1e-10)
            return null;

        dirX /= dirLen;
        dirY /= dirLen;
        dirZ /= dirLen;

        var worldX = surfaceX + dirX * tileUnit;
        var worldY = surfaceY + dirY * tileUnit;
        var zSliceZ = surfaceZ + dirZ * tileUnit;

        var segAddr = new SegmentAddress(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(zSliceZ));

        var centerTileX = (int)((worldX - segAddr.SegX) * size);
        var centerTileY = (int)((worldY - segAddr.SegY) * size);
        var absZ = (long)Math.Round(zSliceZ * size);
        var absXCenter = segAddr.SegX * size + centerTileX;
        var absYCenter = segAddr.SegY * size + centerTileY;

        return new InwardEntryPoint(segAddr, centerTileX, centerTileY, absZ, absXCenter, absYCenter, dirZ);
    }

    /// <summary>
    /// Recovers surface spherical angles from an underground world position.
    /// </summary>
    public static SurfaceAngleRecovery RecoverSurfaceAnglesFromWorldPosition(
        SphereRegionShape sphere,
        SegmentAddress playerSeg,
        float playerX,
        float playerY,
        double zSliceZ,
        int segmentSizeTiles,
        double digEntryTheta,
        double digEntryPhi,
        double digEntryUnwrappedPhi,
        double digEntryUnwrappedTheta)
    {
        var tileUnit = 1.0 / segmentSizeTiles;
        var worldX = playerSeg.SegX + playerX * tileUnit;
        var worldY = playerSeg.SegY + playerY * tileUnit;
        var worldZ = zSliceZ;

        var dx = worldX - sphere.CenterX;
        var dy = worldY - sphere.CenterY;
        var dz = worldZ - sphere.CenterZ;
        var r = Math.Sqrt(dx * dx + dy * dy + dz * dz);

        if (r < 1e-10)
        {
            return new SurfaceAngleRecovery(
                digEntryTheta, digEntryPhi, digEntryUnwrappedPhi, digEntryUnwrappedTheta);
        }

        var newTheta = Math.Acos(Math.Clamp(dz / r, -1.0, 1.0));
        var newPhi = Math.Atan2(dy, dx);
        if (newPhi < 0)
            newPhi += 2 * Math.PI;

        var exitDeltaPhi = newPhi - digEntryPhi;
        if (exitDeltaPhi > Math.PI) exitDeltaPhi -= 2 * Math.PI;
        if (exitDeltaPhi < -Math.PI) exitDeltaPhi += 2 * Math.PI;

        return new SurfaceAngleRecovery(
            newTheta,
            newPhi,
            digEntryUnwrappedPhi + exitDeltaPhi,
            digEntryUnwrappedTheta + (newTheta - digEntryTheta));
    }

    /// <summary>
    /// World position on the sphere surface from spherical coordinates.
    /// </summary>
    public static (double WorldX, double WorldY, double WorldZ, SegmentAddress SegAddr) ComputeSurfaceWorldPosition(
        SphereRegionShape sphere,
        double sphereTheta,
        double spherePhi)
    {
        var surfaceWorldX = sphere.CenterX + sphere.Radius * Math.Sin(sphereTheta) * Math.Cos(spherePhi);
        var surfaceWorldY = sphere.CenterY + sphere.Radius * Math.Sin(sphereTheta) * Math.Sin(spherePhi);
        var surfaceWorldZ = sphere.CenterZ + sphere.Radius * Math.Cos(sphereTheta);
        var newSegAddr = new SegmentAddress(
            (long)Math.Floor(surfaceWorldX),
            (long)Math.Floor(surfaceWorldY),
            (long)Math.Floor(surfaceWorldZ));
        return (surfaceWorldX, surfaceWorldY, surfaceWorldZ, newSegAddr);
    }

    /// <summary>
    /// Chooses dungeon spawn tile: entrance junction, stairs at Z, or entry centre.
    /// </summary>
    public static (SegmentAddress SpawnSeg, int TileX, int TileY, double ZSlice) ResolveDungeonSpawnPosition(
        CelestialBodyState digState,
        int segmentSizeTiles,
        int currentSurfaceEntryIndex,
        SegmentAddress entrySeg,
        long absZ,
        long absXCenter,
        long absYCenter,
        int centerTileX,
        int centerTileY,
        double entryZSlice)
    {
        var size = segmentSizeTiles;
        var entries = digState.SurfaceEntryPositions;
        if (currentSurfaceEntryIndex >= 0 && currentSurfaceEntryIndex < entries.Count)
        {
            var dungeonIndex = entries[currentSurfaceEntryIndex].DungeonIndex;
            var entrance = digState.GetDungeonEntrance(dungeonIndex);
            if (entrance is { } ej)
            {
                var ejSeg = new SegmentAddress(
                    (long)Math.Floor((double)ej.X / size),
                    (long)Math.Floor((double)ej.Y / size),
                    (long)Math.Floor((double)ej.Z / size));
                var tileX = (int)(ej.X - ejSeg.SegX * size);
                var tileY = (int)(ej.Y - ejSeg.SegY * size);
                var zSlice = ej.Z / (double)size;
                return (ejSeg, tileX, tileY, zSlice);
            }
        }

        var stairs = digState.FindFirstStairsAtZ(absZ);
        if (stairs is { } st)
        {
            var stSeg = new SegmentAddress(
                (long)Math.Floor((double)st.X / size),
                (long)Math.Floor((double)st.Y / size),
                entrySeg.SegZ);
            var tileX = (int)(st.X - stSeg.SegX * size);
            var tileY = (int)(st.Y - stSeg.SegY * size);
            return (stSeg, tileX, tileY, entryZSlice);
        }

        return (entrySeg, centerTileX, centerTileY, entryZSlice);
    }

    /// <summary>
    /// Resolves surface entry absolute XY for the selected dungeon entry index.
    /// </summary>
    public static (long AbsX, long AbsY) ResolveDungeonEntryCoords(
        CelestialBodyState digState,
        int currentSurfaceEntryIndex,
        long fallbackX,
        long fallbackY)
    {
        var entries = digState.SurfaceEntryPositions;

        if (currentSurfaceEntryIndex >= 0 && currentSurfaceEntryIndex < entries.Count)
        {
            var e = entries[currentSurfaceEntryIndex];
            return (e.AbsX, e.AbsY);
        }

        if (entries.Count > 0)
        {
            var bestIdx = 0;
            var bestDist = long.MaxValue;
            for (var i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var dx = e.AbsX - fallbackX;
                var dy = e.AbsY - fallbackY;
                var d = dx * dx + dy * dy;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }

            return (entries[bestIdx].AbsX, entries[bestIdx].AbsY);
        }

        return (fallbackX, fallbackY);
    }

    /// <summary>
    /// Whether walking toward the probe tile should trigger a void boundary surface exit.
    /// </summary>
    public static bool ShouldVoidBoundaryExit(
        bool undergroundMode,
        bool probeInsideSphere,
        CelestialBodyState? digState,
        SegmentAddress seg,
        int probeTileX,
        int probeTileY,
        double zSliceZ,
        int segmentSizeTiles)
    {
        if (!undergroundMode || probeInsideSphere || digState is null)
            return false;

        var absZ = (long)Math.Round(zSliceZ * segmentSizeTiles);
        var probeAbsX = seg.SegX * segmentSizeTiles + probeTileX;
        var probeAbsY = seg.SegY * segmentSizeTiles + probeTileY;
        return !digState.IsDug(probeAbsX, probeAbsY, absZ);
    }
}
