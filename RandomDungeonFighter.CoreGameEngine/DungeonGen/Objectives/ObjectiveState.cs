namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;

/// <summary>
/// Tracks the progression state of a dungeon objective.
/// </summary>
public enum ObjectiveState
{
    /// <summary>Objective exists but the player has not entered the dungeon yet.</summary>
    NotStarted,

    /// <summary>The player has entered the dungeon and the objective is active.</summary>
    InProgress,

    /// <summary>The objective has been fulfilled (e.g. boss killed).</summary>
    Completed
}
