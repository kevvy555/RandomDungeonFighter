using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Movement context, not a rendering mode or independent world.</summary>
public enum PhysicalMovementContext
{
    LegacyPlanar,
    Surface,
    Underground,
    Space
}

/// <summary>Read-only transition adapter until the continuous 3D movement controller is implemented.</summary>
public readonly record struct PhysicalPlayerView(SpatialCoordinate Position, PhysicalMovementContext Context,
    float FacingAngle, (double X, double Y, double Z) SpaceVelocityTilesPerSecond, Guid? BodyId = null);
