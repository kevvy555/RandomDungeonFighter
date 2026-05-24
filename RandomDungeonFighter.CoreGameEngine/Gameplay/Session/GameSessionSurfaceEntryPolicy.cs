using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Surface dungeon entry resolution for <see cref="GameSessionController"/>.
/// </summary>
public static class GameSessionSurfaceEntryPolicy
{
    public readonly record struct SurfaceEntryPosition(
        double Theta,
        double Phi,
        long AbsX,
        long AbsY,
        long AbsZ,
        int DungeonIndex);

    public readonly record struct SurfaceEntryCycleResult(
        int EntryIndex,
        double SphereTheta,
        double SpherePhi,
        double UnwrappedPhi,
        double UnwrappedTheta,
        double WorldX,
        double WorldY,
        double WorldZ,
        SegmentAddress Segment);

    /// <summary>
    /// Wraps surface entry index when cycling Q/E. Returns -1 when there are no entries.
    /// </summary>
    public static int AdvanceEntryIndex(int currentIndex, int direction, int entryCount)
    {
        if (entryCount <= 0)
            return -1;
        if (currentIndex < 0)
            return 0;
        return ((currentIndex + direction) % entryCount + entryCount) % entryCount;
    }

    /// <summary>
    /// Maps a stored entry tuple to a typed position.
    /// </summary>
    public static SurfaceEntryPosition ToPosition(
        (double Theta, double Phi, long AbsX, long AbsY, long AbsZ, int DungeonIndex) entry)
        => new(entry.Theta, entry.Phi, entry.AbsX, entry.AbsY, entry.AbsZ, entry.DungeonIndex);

    /// <summary>
    /// Teleport target after selecting a surface entry: spherical angles, unwrapped grid coords, world position.
    /// </summary>
    public static SurfaceEntryCycleResult BuildCycleResult(
        int entryIndex,
        SurfaceEntryPosition entry,
        SphereRegionShape sphere,
        double currentSpherePhi,
        double currentSphereTheta,
        double unwrappedPhi,
        double unwrappedTheta)
    {
        var targetPhi = entry.Phi;
        if (targetPhi < 0)
            targetPhi += 2 * Math.PI;

        var (newUnwrappedPhi, newUnwrappedTheta) = GameSessionSurfaceMovementPolicy.UnwrapSphericalDelta(
            currentSphereTheta, currentSpherePhi, unwrappedPhi, unwrappedTheta,
            entry.Theta, targetPhi);

        var (worldX, worldY, worldZ) = GameSessionSurfaceMovementPolicy.WorldPositionOnSphere(
            sphere, entry.Theta, targetPhi);

        return new SurfaceEntryCycleResult(
            EntryIndex: entryIndex,
            SphereTheta: entry.Theta,
            SpherePhi: targetPhi,
            UnwrappedPhi: newUnwrappedPhi,
            UnwrappedTheta: newUnwrappedTheta,
            WorldX: worldX,
            WorldY: worldY,
            WorldZ: worldZ,
            Segment: GameSessionSurfaceMovementPolicy.SegmentFromWorldPosition(worldX, worldY, worldZ));
    }

    /// <summary>
    /// Returns the index into <see cref="CelestialBodyState.SurfaceEntryPositions"/> of the
    /// entry closest to the given spherical surface position. Falls back to 0 when the list is empty.
    /// </summary>
    public static int FindNearestSurfaceEntryIndex(
        CelestialBodyState digState,
        SphereRegionShape sphere,
        int segmentSizeTiles,
        double sphereTheta,
        double spherePhi)
    {
        var entries = digState.SurfaceEntryPositions;
        if (entries.Count == 0)
            return 0;

        var tileUnit = 1.0 / segmentSizeTiles;

        var px = sphere.CenterX + sphere.Radius * Math.Sin(sphereTheta) * Math.Cos(spherePhi);
        var py = sphere.CenterY + sphere.Radius * Math.Sin(sphereTheta) * Math.Sin(spherePhi);
        var pz = sphere.CenterZ + sphere.Radius * Math.Cos(sphereTheta);

        var bestIdx = 0;
        var bestDist = double.MaxValue;
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var dx = e.AbsX * tileUnit - px;
            var dy = e.AbsY * tileUnit - py;
            var dz = e.AbsZ * tileUnit - pz;
            var d = dx * dx + dy * dy + dz * dz;
            if (d < bestDist)
            {
                bestDist = d;
                bestIdx = i;
            }
        }

        return bestIdx;
    }

    /// <summary>
    /// Resolves which dungeon a surface entry tile belongs to by converting the
    /// screen tile to sphere grid coordinates and matching against surface entry positions.
    /// Returns the dungeon index, or -1 if no entry matches.
    /// </summary>
    public static int ResolveSurfaceEntryDungeonIndex(
        bool surfaceMode,
        SphereRegionShape? sphere,
        CelestialBodyState? digState,
        int segmentSizeTiles,
        double unwrappedPhi,
        double unwrappedTheta,
        int screenTileX,
        int screenTileY)
    {
        if (!surfaceMode || sphere is null || digState is null)
            return -1;

        var tileUnit = 1.0 / segmentSizeTiles;
        var R = sphere.Radius;
        var centerInt = segmentSizeTiles / 2;
        var angStep = tileUnit / R;

        var playerGridPhi = (long)Math.Floor(unwrappedPhi / angStep);
        var playerGridTheta = (long)Math.Floor(unwrappedTheta / angStep);
        var gridPhi = playerGridPhi + (screenTileX - centerInt);
        var gridTheta = playerGridTheta + (screenTileY - centerInt);

        if (!digState.IsSurfaceEntry(gridPhi, gridTheta))
            return -1;

        var tilePhi = (gridPhi + 0.5) * angStep;
        var tileTheta = (gridTheta + 0.5) * angStep;
        var sinTT = Math.Sin(tileTheta);
        double sx = sinTT * Math.Cos(tilePhi);
        double sy = sinTT * Math.Sin(tilePhi);
        double sz = Math.Cos(tileTheta);

        var surfX = sphere.CenterX + R * sx;
        var surfY = sphere.CenterY + R * sy;
        var surfZ = sphere.CenterZ + R * sz;
        var worldX = surfX - sx * tileUnit;
        var worldY = surfY - sy * tileUnit;
        var worldZ = surfZ - sz * tileUnit;

        var segX = (long)Math.Floor(worldX);
        var segY = (long)Math.Floor(worldY);
        var absX = segX * segmentSizeTiles + (int)((worldX - segX) * segmentSizeTiles);
        var absY = segY * segmentSizeTiles + (int)((worldY - segY) * segmentSizeTiles);
        var absZ = (long)Math.Round(worldZ * segmentSizeTiles);

        var entries = digState.SurfaceEntryPositions;
        var bestDist = long.MaxValue;
        var bestIdx = -1;
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var dx = e.AbsX - absX;
            var dy = e.AbsY - absY;
            var dz = e.AbsZ - absZ;
            var d = dx * dx + dy * dy + dz * dz;
            if (d < bestDist)
            {
                bestDist = d;
                bestIdx = i;
            }
        }

        if (bestIdx >= 0 && bestDist <= 9)
            return entries[bestIdx].DungeonIndex;

        return -1;
    }
}
