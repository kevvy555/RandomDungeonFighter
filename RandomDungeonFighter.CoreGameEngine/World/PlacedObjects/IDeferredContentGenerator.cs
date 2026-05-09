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
/// Generates context-appropriate contents for a deferred container on first interaction.
/// Implementations register with <see cref="DeferredContentGeneratorRegistry"/> at startup.
/// </summary>
public interface IDeferredContentGenerator
{
    /// <summary>
    /// Generates and assigns contents to the given container <see cref="PlacedObject"/>.
    /// After this call, <see cref="PlacedObject.IsDeferredContent"/> must be set to
    /// <see langword="false"/> and the generated contents must persist normally.
    /// </summary>
    /// <param name="container">The deferred container to hydrate.</param>
    void GenerateContents(PlacedObject container);
}
