using Godot;
using RandomDungeonFighter.CoreGameEngine.Input;

namespace RandomDungeonFighter.Godot.Game.Input;

/// <summary>Only this adapter translates Godot physical keyboard codes to canonical game keys.</summary>
public static class GodotPhysicalKeyTranslator
{
    private static readonly IReadOnlyDictionary<Key, GameKey> Keys = BuildMap();

    public static GameKey? Translate(Key key, KeyLocation location = KeyLocation.Unspecified)
    {
        if (key == Key.Shift)
            return location == KeyLocation.Right ? GameKey.RightShift : GameKey.LeftShift;
        return Keys.TryGetValue(key, out var gameKey) ? gameKey : null;
    }

    private static Dictionary<Key, GameKey> BuildMap()
    {
        var result = new Dictionary<Key, GameKey>();
        foreach (var key in Enum.GetValues<GameKey>())
        {
            if (key is GameKey.LeftShift or GameKey.RightShift)
                continue;

            var name = key switch
            {
                GameKey.OemPlus => "Equal",
                GameKey.OemMinus => "Minus",
                GameKey.OemOpenBrackets => "Bracketleft",
                GameKey.OemCloseBrackets => "Bracketright",
                GameKey.Back => "Backspace",
                _ => key.ToString()
            };
            if (name.Length == 2 && name[0] == 'D' && char.IsAsciiDigit(name[1]))
            {
                result[(Key)name[1]] = key; // Godot printable digit codes equal ASCII.
                continue;
            }

            if (!Enum.TryParse<Key>(name, ignoreCase: true, out var engineKey))
                throw new InvalidOperationException($"Missing Godot mapping for {key}.");
            result.Add(engineKey, key);
        }
        return result;
    }
}
