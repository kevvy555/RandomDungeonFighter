namespace RandomDungeonFighter.CoreGameEngine.Input;

/// <summary>
/// Engine-agnostic identifier for a physical keyboard key.
/// Only keys actually used by the game are listed here.
/// The graphics engine is responsible for translating these to engine-specific key types.
/// </summary>
public enum GameKey
{
    // Letters
    A, B, D, E, F, G, I, J, K, N, O, Q, R, S, T, U, W, X, Y, Z,

    // Arrow keys
    Up, Down, Left, Right,

    // Function keys
    F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,

    // Number row
    D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,

    // Symbols / punctuation
    OemPlus, OemMinus, OemOpenBrackets, OemCloseBrackets, OemQuotes, OemPipe, OemSemicolon,

    // Control keys
    Escape, Enter, Back, Space, Delete,
    LeftShift, RightShift,

    // Navigation cluster
    PageUp, PageDown, Home, End, Insert
}
