using RandomDungeonFighter.CoreGameEngine.Items.Common;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;

public sealed record GameFlowState(GameFlowScreen Screen, EntityId? CharacterId = null, GameFlowScreen? ReturnScreen = null);
