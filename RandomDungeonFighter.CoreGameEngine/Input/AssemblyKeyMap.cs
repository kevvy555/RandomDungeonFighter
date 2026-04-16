using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Input;

/// <summary>
/// Default key bindings for the assembly canvas scene.
/// Wiring to <see cref="NezInputActionSource"/> is deferred — AssemblyCanvasScene
/// currently handles its own keyboard input directly.
/// </summary>
public sealed class AssemblyKeyMap : IKeyMap
{
    private static readonly IReadOnlyDictionary<InputAction, GameKey[]> DefaultBindings =
        new Dictionary<InputAction, GameKey[]>
        {
            [InputAction.Confirm] = [GameKey.Enter],
            [InputAction.Cancel]  = [GameKey.Escape],
        };

    public IReadOnlyDictionary<InputAction, GameKey[]> Bindings => DefaultBindings;
}
