using System;

namespace RandomDungeonFighter.Core.Gameplay;

public sealed record GameFlowState(GameFlowScreen Screen, Guid? CharacterId = null, GameFlowScreen? ReturnScreen = null);
