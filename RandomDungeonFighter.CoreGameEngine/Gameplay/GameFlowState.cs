using System;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed record GameFlowState(GameFlowScreen Screen, Guid? CharacterId = null, GameFlowScreen? ReturnScreen = null);
