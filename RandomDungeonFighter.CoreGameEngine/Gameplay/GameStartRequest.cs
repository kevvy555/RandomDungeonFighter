using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>
/// Immutable data bag assembled by the UI scene from user-chosen settings.
/// Passed to <see cref="GameStartPipeline"/> as the single input for starting a new game.
/// </summary>
public sealed record GameStartRequest(
    EntityId CharacterId,
    int SessionSeed,
    SessionConfig Config,
    GameRunMode RunMode,
    int MinPlanetSize,
    int MaxPlanetSize);