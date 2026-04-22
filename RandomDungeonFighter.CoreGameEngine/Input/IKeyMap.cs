using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Input;

/// <summary>
/// A scene-specific key binding map.
/// Maps each <see cref="InputAction"/> to one or more <see cref="GameKey"/> values
/// that trigger it. Using multiple keys for one action provides alternatives (e.g. WASD + arrows).
/// </summary>
public interface IKeyMap
{
    IReadOnlyDictionary<InputAction, GameKey[]> Bindings { get; }
}
