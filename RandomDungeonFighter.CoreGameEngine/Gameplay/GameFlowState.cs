using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed record GameFlowState(GameFlowScreen Screen, EntityId? CharacterId = null, GameFlowScreen? ReturnScreen = null);
