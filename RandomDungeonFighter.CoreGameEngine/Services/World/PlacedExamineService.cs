using System;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.World;

/// <summary>
/// Provides read-only examination of <see cref="PlacedObject"/> instances and manages
/// first-interaction hydration of deferred-content containers.
/// </summary>
public sealed class PlacedExamineService
{
    private readonly IDefinitionStore _defs;
    private readonly DeferredContentGeneratorRegistry _registry;

    public PlacedExamineService(IDefinitionStore defs, DeferredContentGeneratorRegistry registry)
    {
        _defs = defs ?? throw new ArgumentNullException(nameof(defs));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    /// <summary>
    /// Returns a read-only detail view of the placed object.
    /// Shows name, weight, and material — no modifications to the object.
    /// </summary>
    public PlacedObjectDetail Examine(PlacedObject obj)
    {
        if (obj is null)
            throw new ArgumentNullException(nameof(obj));

        var materialName = string.Empty;
        if (_defs.TryGetMaterial(obj.MaterialId, out var mat))
            materialName = mat.DisplayName;

        return new PlacedObjectDetail
        {
            FullName = obj.DisplayName,
            Weight = obj.Mass,
            MaterialName = materialName,
            IsScrap = obj.IsScrap,
            PhysicalLifecycleState = obj.PhysicalLifecycleState
        };
    }

    /// <summary>
    /// Hydrates a deferred container on first interaction.
    /// After this call, <see cref="PlacedObject.IsDeferredContent"/> is <see langword="false"/>
    /// and generated contents persist normally.
    /// </summary>
    /// <param name="obj">The container to hydrate.</param>
    /// <param name="containerTypeKey">
    /// Key identifying which generator to use (e.g. "DungeonChest").
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Thrown if no generator is registered for <paramref name="containerTypeKey"/>.
    /// </exception>
    public void HydrateDeferred(PlacedObject obj, string containerTypeKey)
    {
        if (obj is null)
            throw new ArgumentNullException(nameof(obj));

        if (!obj.IsDeferredContent)
            return;

        _registry.Hydrate(obj, containerTypeKey);
    }
}
