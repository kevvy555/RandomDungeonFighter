using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Segment-local click and world state for a single pickup attempt.
/// </summary>
public sealed class PickupTileContext
{
    public required float LocalClickX { get; init; }
    public required float LocalClickY { get; init; }
    public required int DepthLevel { get; init; }
    public required long SegX { get; init; }
    public required long SegY { get; init; }
    public required int SegSize { get; init; }
    public required CharacterService CharacterService { get; init; }
    public required WorldItemPickupService ItemPickup { get; init; }
    public MonsterService? MonsterService { get; init; }
    public CelestialBodyState? DigState { get; init; }
    public int DungeonIndex { get; init; }
    public PlacedLocationContext ActiveLocation { get; init; } = PlacedLocationContext.Dungeon;
    public float TileSize { get; init; } = 72f;
    public float CreatureSpriteScale { get; init; } = 1f;

    /// <summary>When set, only the pre-resolved click target is considered.</summary>
    public PickupEntityFilter? Filter { get; init; }

    public Character? Character => CharacterService.GetCurrentCharacter();

    public bool Contains(LocalTileBounds bounds) =>
        bounds.Contains(LocalClickX, LocalClickY);
}
