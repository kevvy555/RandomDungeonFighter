using RandomDungeonFighter.CoreGameEngine.Items.Common;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;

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