namespace RandomDungeonFighter.CoreGameEngine.Commands;

/// <summary>
/// Marker interface for all commands dispatched through <see cref="CommandDispatcher"/>.
/// Commands are pure data objects describing an intent — handlers contain the logic.
/// </summary>
public interface ICommand { }

/// <summary>
/// Result returned by a command handler.
/// All state changes flow through commands so logging, validation, and undo
/// can be applied in a single place.
/// </summary>
public interface ICommandResult
{
    bool Success { get; }
    string? Error { get; }
}
