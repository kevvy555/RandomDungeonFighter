using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Captures the runtime mode and position state of a <see cref="GameSessionController"/>
/// so that it can be restored after a scene transition (e.g. returning from save or crafting).
/// </summary>
public sealed class ControllerSnapshot
{
    // Mode flags
    public bool SurfaceMode { get; init; }
    public bool SurfaceModeChecked { get; init; }
    public bool UndergroundMode { get; init; }
    public bool SpaceMode { get; init; }

    // Z-slice (underground depth)
    public double ZSliceZ { get; init; }

    // Surface spherical coordinates
    public double SphereTheta { get; init; }
    public double SpherePhi { get; init; }
    public double SurfaceAltitude { get; init; }
    public float SurfaceCollisionRadius { get; init; }
    public double UnwrappedPhi { get; init; }
    public double UnwrappedTheta { get; init; }

    // Dig entry state (for underground ↔ surface transitions)
    public double DigEntryTheta { get; init; }
    public double DigEntryPhi { get; init; }
    public long DigEntrySegX { get; init; }
    public long DigEntrySegY { get; init; }
    public int DigEntryCenterTileX { get; init; }
    public int DigEntryCenterTileY { get; init; }
    public double DigEntryZSlice { get; init; }
    public int DigEntryDepthSign { get; init; }
    public int LastDigInwardTiles { get; init; }
    public double DigEntryUnwrappedPhi { get; init; }
    public double DigEntryUnwrappedTheta { get; init; }
    public float SurfaceFracPhi { get; init; }
    public float SurfaceFracTheta { get; init; }

    // Space mode coordinates
    public double SpaceX { get; init; }
    public double SpaceY { get; init; }
    public double SpaceZ { get; init; }
    public double SpaceVX { get; init; }
    public double SpaceVY { get; init; }
    public double SpaceVZ { get; init; }

    // Player local tile position (X, Y on SegmentWorld.Player)
    public float PlayerX { get; init; }
    public float PlayerY { get; init; }
}
