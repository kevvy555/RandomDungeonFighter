namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Read-only physical locomotion state, separate from world context.</summary>
public enum PhysicalGroundState
{
    Unavailable,
    Grounded,
    Falling,
    Jumping,
    Climbing,
    SurfaceThrust,
    Space
}
