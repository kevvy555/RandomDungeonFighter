using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;

/// <summary>
/// Contract for any game entity that has a stable identity and active/inactive lifecycle.
/// </summary>
public interface IIdentifiable
{
    /// <summary>Globally unique identifier for this entity.</summary>
    EntityId Id { get; }

    /// <summary>Display name for UI and logs.</summary>
    string Name { get; }

    /// <summary>Whether this entity is currently active in the game world.</summary>
    bool IsActive { get; }
}
