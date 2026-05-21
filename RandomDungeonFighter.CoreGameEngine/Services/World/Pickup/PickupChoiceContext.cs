using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// State passed to <see cref="IPickupChoiceProvider"/> implementations.
/// </summary>
public sealed class PickupChoiceContext
{
    public required Character? Character { get; init; }
    public required CharacterService CharacterService { get; init; }
    public required WorldItemPickupService ItemPickup { get; init; }
    public MonsterService? MonsterService { get; init; }
    public int CorpseListIndex { get; init; } = -1;

    /// <summary>Player position in the current segment-local tile space (for corpse loot range).</summary>
    public float PlayerLocalX { get; init; }

    public float PlayerLocalY { get; init; }

    public long PlayerSegmentX { get; init; }

    public long PlayerSegmentY { get; init; }

    public int SegmentSizeTiles { get; init; } = 64;
}
