namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Three-state render mode for a single visual component.
/// Cycle order: FullGraphics -> Debug -> Invisible -> FullGraphics.
/// </summary>
public enum ComponentRenderMode
{
    /// <summary>Normal textured / full-art rendering.</summary>
    FullGraphics,

    /// <summary>Debug visualisation (coloured shapes, overlays, diagnostic info).</summary>
    Debug,

    /// <summary>Component is not drawn at all.</summary>
    Invisible
}
