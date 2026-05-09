using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Spatial;

/// <summary>
/// Lifecycle state of a segment (v4 req 6.3).
/// </summary>
public enum SegmentState
{
    /// <summary>Metadata and seed only. No terrain in memory.</summary>
    Stub,

    /// <summary>Terrain and tile data exist in memory.</summary>
    Generated,

    /// <summary>Currently simulated and rendered.</summary>
    Active,

    /// <summary>In memory but not simulated. May be evicted.</summary>
    Suspended
}
