using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;

/// <summary>
/// Tracks a single dungeon objective: its type, current state, target room,
/// target monster, and player-facing display text.
/// State transitions are guarded — completion can only fire once.
/// </summary>
public sealed class DungeonObjective
{
    /// <summary>The kind of objective (e.g. Kill Boss).</summary>
    public ObjectiveType Type { get; }

    /// <summary>Current progression state.</summary>
    public ObjectiveState State { get; private set; }

    /// <summary>The <see cref="DungeonGen.Models.PlacedRoom.Id"/> of the target room.</summary>
    public int TargetRoomId { get; }

    /// <summary>
    /// The <see cref="EntityId"/> of the boss monster that must be defeated.
    /// Set after the boss spawns (may be deferred until the boss room's level is entered).
    /// </summary>
    public EntityId? TargetMonsterId { get; set; }

    /// <summary>Player-facing objective description suitable for HUD display.</summary>
    public string DisplayText { get; set; }

    public DungeonObjective(ObjectiveType type, int targetRoomId, string displayText)
    {
        Type = type;
        State = ObjectiveState.NotStarted;
        TargetRoomId = targetRoomId;
        DisplayText = displayText;
    }

    /// <summary>
    /// Transitions from <see cref="ObjectiveState.NotStarted"/> to
    /// <see cref="ObjectiveState.InProgress"/>. No-op if already activated or completed.
    /// </summary>
    public void Activate()
    {
        if (State == ObjectiveState.NotStarted)
            State = ObjectiveState.InProgress;
    }

    /// <summary>
    /// Transitions from <see cref="ObjectiveState.InProgress"/> to
    /// <see cref="ObjectiveState.Completed"/>. Returns <c>true</c> if the transition
    /// occurred, <c>false</c> if the objective was already completed or not yet active.
    /// </summary>
    public bool Complete()
    {
        if (State != ObjectiveState.InProgress)
            return false;

        State = ObjectiveState.Completed;
        return true;
    }

    /// <summary>Restores objective progression from a save.</summary>
    public void RestoreSavedState(ObjectiveState state, EntityId? targetMonsterId, string displayText)
    {
        State = state;
        TargetMonsterId = targetMonsterId;
        DisplayText = displayText;
    }
}
