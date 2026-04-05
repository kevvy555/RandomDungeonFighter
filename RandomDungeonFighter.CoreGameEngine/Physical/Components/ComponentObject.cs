using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Abstract base for any discrete physical component that is part of a larger composite object.
/// Carries identity, definition, material, durability, instability, and a 3D transform.
/// </summary>
public abstract class ComponentObject : PhysicalBase
{
    /// <summary>Unique runtime identity of this component instance.</summary>
    public EntityId ComponentId { get; init; }

    /// <summary>Reference to the definition that describes this component's shape and capabilities.</summary>
    public DefinitionId DefinitionId { get; init; }

    /// <summary>Current structural integrity. 0 = destroyed, 1 = pristine.</summary>
    public DurabilityState Durability { get; set; } = new(1.0);

    /// <summary>Magical or structural instability accumulation.</summary>
    public InstabilityState Instability { get; set; } = new(0);

    /// <summary>Position and orientation relative to the parent composite's local origin.</summary>
    public Transform3D Transform { get; set; } = Transform3D.Identity;

    protected ComponentObject(EntityId componentId, DefinitionId definitionId)
    {
        ComponentId = componentId;
        DefinitionId = definitionId;
    }
}
