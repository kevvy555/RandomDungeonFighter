using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

/// <summary>
/// Snapshot of player spatial context for a single frame of combat or rendering.
/// Shared by combat resolution, feedback, and monster-AI partials of <see cref="DungeonGameScene"/>.
/// </summary>
internal readonly struct PlayerContext
{
    /// <summary>Absolute world X coordinate of the player.</summary>
    public readonly float PlayerAbsX;
    /// <summary>Absolute world Y coordinate of the player.</summary>
    public readonly float PlayerAbsY;
    /// <summary>Absolute world Z coordinate of the player.</summary>
    public readonly long PlayerAbsZ;
    /// <summary>Dungeon depth level index (0 for arena).</summary>
    public readonly int DepthLevel;
    /// <summary>Dungeon index used for blood splatter (0 for arena).</summary>
    public readonly int DungeonIndex;
    /// <summary>
    /// Segment tile offset on X — subtracted from world X to get local tile X.
    /// Zero in arena mode (single-segment, no offset).
    /// </summary>
    public readonly double SegOffsetX;
    /// <summary>Segment tile offset on Y.</summary>
    public readonly double SegOffsetY;
    /// <summary>Voxel geometry for collision and line-of-sight (arena uses flat geometry).</summary>
    public readonly CoreGameEngine.World.Generation.VoxelGeometryState? Geometry;
    /// <summary>Door manager (null in arena).</summary>
    public readonly CoreGameEngine.Doors.DoorManager? Doors;
    /// <summary>Current dig state (null in arena).</summary>
    public readonly CoreGameEngine.World.Regions.CelestialBodyState? DigState;

    public PlayerContext(
        float playerAbsX, float playerAbsY, long playerAbsZ,
        int depthLevel, int dungeonIndex,
        double segOffsetX, double segOffsetY,
        CoreGameEngine.World.Generation.VoxelGeometryState? geometry,
        CoreGameEngine.Doors.DoorManager? doors,
        CoreGameEngine.World.Regions.CelestialBodyState? digState)
    {
        PlayerAbsX = playerAbsX;
        PlayerAbsY = playerAbsY;
        PlayerAbsZ = playerAbsZ;
        DepthLevel = depthLevel;
        DungeonIndex = dungeonIndex;
        SegOffsetX = segOffsetX;
        SegOffsetY = segOffsetY;
        Geometry = geometry;
        Doors = doors;
        DigState = digState;
    }

    /// <summary>
    /// Converts an absolute world position to screen pixel coordinates.
    /// Works for both dungeon (non-zero segment offset) and arena (offset = 0).
    /// </summary>
    public (float ScreenX, float ScreenY) WorldToScreen(
        double worldX, double worldY, float tileSize, Vector2 cameraPx)
    {
        var sx = (float)((worldX - SegOffsetX) * tileSize - cameraPx.X);
        var sy = (float)((worldY - SegOffsetY) * tileSize - cameraPx.Y - tileSize * 0.5f);
        return (sx, sy);
    }
}
