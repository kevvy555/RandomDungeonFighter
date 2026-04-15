namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Global state for the creature body rendering mode.
/// Toggled by F10 in <c>DungeonGameScene</c>.
/// When <see cref="IsDebugMode"/> is true, all creature bodies render using
/// <see cref="Strategies.DebugLimbDrawStrategy"/> (pink shapes with outlines).
/// Does NOT affect tile rendering, UI, blood splatters, health bars, or collision debug overlays.
/// </summary>
public static class RenderModeState
{
    /// <summary>
    /// When true, creatures are drawn in debug mode (pink shapes, organ colours, equipment grey overlays).
    /// When false, creatures use texture-based rendering.
    /// Defaults to true for debugging.
    /// </summary>
    public static bool IsDebugMode { get; set; } = true;
}
