using System;
using System.Collections.Generic;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

/// <summary>
/// Registry mapping container type keys to <see cref="IDeferredContentGenerator"/> implementations.
/// All generators must be registered eagerly at application startup (fail-fast pattern).
/// Throws <see cref="InvalidOperationException"/> if a required generator is missing when
/// content hydration is requested.
/// </summary>
public sealed class DeferredContentGeneratorRegistry
{
    private readonly Dictionary<string, IDeferredContentGenerator> _generators = new(StringComparer.OrdinalIgnoreCase);
    private bool _sealed;

    /// <summary>
    /// Registers a generator for the given container type key.
    /// Must be called before <see cref="Seal"/> is called.
    /// </summary>
    /// <param name="containerTypeKey">
    /// Unique string key identifying the container type (e.g. "DungeonChest", "ShopCabinet").
    /// </param>
    /// <param name="generator">The generator to register.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the registry has already been sealed or if the key is already registered.
    /// </exception>
    public void Register(string containerTypeKey, IDeferredContentGenerator generator)
    {
        if (_sealed)
            throw new InvalidOperationException(
                "Cannot register generators after the registry has been sealed.");

        if (string.IsNullOrWhiteSpace(containerTypeKey))
            throw new ArgumentException("Container type key must not be empty.", nameof(containerTypeKey));

        if (generator is null)
            throw new ArgumentNullException(nameof(generator));

        if (_generators.ContainsKey(containerTypeKey))
            throw new InvalidOperationException(
                $"A generator for container type '{containerTypeKey}' is already registered.");

        _generators[containerTypeKey] = generator;
    }

    /// <summary>
    /// Seals the registry after all generators have been registered at startup.
    /// No further registrations are permitted after this call.
    /// </summary>
    public void Seal() => _sealed = true;

    /// <summary>
    /// Returns true if a generator is registered for the given key.
    /// </summary>
    public bool HasGenerator(string containerTypeKey) =>
        !string.IsNullOrWhiteSpace(containerTypeKey) && _generators.ContainsKey(containerTypeKey);

    /// <summary>
    /// Resolves the generator for <paramref name="containerTypeKey"/> and hydrates the container.
    /// Sets <see cref="PlacedObject.IsDeferredContent"/> to <see langword="false"/> after generation.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if no generator is registered for the given key.
    /// </exception>
    public void Hydrate(PlacedObject container, string containerTypeKey)
    {
        if (container is null)
            throw new ArgumentNullException(nameof(container));

        if (!_generators.TryGetValue(containerTypeKey ?? string.Empty, out var generator))
            throw new InvalidOperationException(
                $"No deferred content generator registered for container type '{containerTypeKey}'. " +
                $"Register a generator at startup before attempting content hydration.");

        generator.GenerateContents(container);
        container.IsDeferredContent = false;
    }
}
