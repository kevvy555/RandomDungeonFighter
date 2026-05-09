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
/// Read-only detail view of a <see cref="PlacedObject"/>, returned by
/// <see cref="RandomDungeonFighter.CoreGameEngine.Services.PlacedExamineService.Examine"/>.
/// Contains the minimum information shown in the player's examination UI.
/// </summary>
public sealed class PlacedObjectDetail
{
    /// <summary>Full display name of the object.</summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>Total weight in kilograms.</summary>
    public double Weight { get; init; }

    /// <summary>Human-readable material name (e.g. "Iron", "Oak Wood", "Flesh").</summary>
    public string MaterialName { get; init; } = string.Empty;

    /// <summary>Whether this object is a scrap remnant (shown with a red marker in the UI).</summary>
    public bool IsScrap { get; init; }

    /// <summary>Physical lifecycle condition of the object.</summary>
    public Items.Common.LifecycleState PhysicalLifecycleState { get; init; }
}
