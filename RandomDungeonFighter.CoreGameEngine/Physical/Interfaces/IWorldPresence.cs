using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;

/// <summary>
/// Contract for any entity that has a position and visual presence in the game world.
/// </summary>
public interface IWorldPresence
{
    /// <summary>World position: segment address plus local offset.</summary>
    SpatialCoordinate Position { get; set; }

    /// <summary>Rotation in degrees.</summary>
    float Rotation { get; set; }

    /// <summary>Uniform visual scale factor.</summary>
    float Scale { get; set; }

    /// <summary>Whether this entity is currently visible in the world.</summary>
    bool IsVisible { get; set; }
}
