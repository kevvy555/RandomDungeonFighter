namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>A valid spawn cannot currently fit; generation may retry when the obstruction clears.</summary>
public sealed class PhysicalSpawnPlacementException() : InvalidOperationException("No clear physical boss spawn position.") { }
