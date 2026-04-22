using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Commands;

/// <summary>
/// Routes <see cref="ICommand"/> instances to registered handler functions and returns
/// typed <see cref="ICommandResult"/> objects. Provides a single dispatch point for
/// logging, validation, and future undo support.
/// </summary>
public sealed class CommandDispatcher
{
    private readonly Dictionary<Type, Func<ICommand, ICommandResult>> _handlers = new();

    public void Register<TCommand>(Func<TCommand, ICommandResult> handler) where TCommand : ICommand
    {
        _handlers[typeof(TCommand)] = cmd => handler((TCommand)cmd);
    }

    public TResult Dispatch<TResult>(ICommand command) where TResult : ICommandResult
    {
        if (!_handlers.TryGetValue(command.GetType(), out var handler))
            throw new InvalidOperationException($"No handler registered for command type '{command.GetType().Name}'.");

        return (TResult)handler(command);
    }

    public ICommandResult Dispatch(ICommand command)
    {
        if (!_handlers.TryGetValue(command.GetType(), out var handler))
            throw new InvalidOperationException($"No handler registered for command type '{command.GetType().Name}'.");

        return handler(command);
    }
}
