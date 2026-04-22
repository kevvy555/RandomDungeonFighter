using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;

/// <summary>
/// Contract for any object that can be held in a creature's hand or stored in a container.
/// Composes <see cref="IPhysical"/> (has mass/volume) and <see cref="IIdentifiable"/> (has identity).
/// </summary>
public interface IHoldable : IPhysical, IIdentifiable
{
    /// <summary>Stable identifier for this holdable object (delegates to <see cref="IIdentifiable.Id"/>).</summary>
    EntityId ObjectId { get; }

    /// <summary>Display name for UI (delegates to <see cref="IIdentifiable.Name"/>).</summary>
    string DisplayName { get; }

    /// <summary>Width dimension in metres.</summary>
    double Width { get; }

    /// <summary>Height dimension in metres.</summary>
    double Height { get; }

    /// <summary>Depth dimension in metres.</summary>
    double Depth { get; }
}
