using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Entities;

/// <summary>
/// Minimal concrete <see cref="WorldEntity"/> used as a placeholder player in
/// <see cref="Spatial.SegmentWorld"/> when no real character is available
/// (e.g. for off-screen segments, space/rock content providers).
/// Contains only identity and position — no combat, inventory, or creature features.
/// </summary>
public sealed class PlaceholderEntity : WorldEntity
{
    public PlaceholderEntity(EntityId id, float x, float y)
    {
        Id = id;
        X = x;
        Y = y;
    }

    public PlaceholderEntity(EntityId id, SpatialCoordinate position)
    {
        Id = id;
        Position = position;
    }
}
