using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Input;

/// <summary>
/// Default key bindings for the crafting / processing scene.
/// Wiring to <see cref="NezInputActionSource"/> is deferred — ProcessingScene
/// currently handles its own F-key debug input directly.
/// </summary>
public sealed class ProcessingKeyMap : IKeyMap
{
    private static readonly IReadOnlyDictionary<InputAction, GameKey[]> DefaultBindings =
        new Dictionary<InputAction, GameKey[]>
        {
            [InputAction.Confirm] = [GameKey.Enter],
            [InputAction.Cancel]  = [GameKey.Escape],
        };

    public IReadOnlyDictionary<InputAction, GameKey[]> Bindings => DefaultBindings;
}
