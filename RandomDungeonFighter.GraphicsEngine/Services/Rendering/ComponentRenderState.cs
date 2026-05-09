using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Holds the current <see cref="ComponentRenderMode"/> for each renderable visual component
/// in the dungeon scene. Replaces the previous collection of ad-hoc boolean flags and
/// the old per-scene ad-hoc boolean flags.
/// Instantiated per-scene; not static.
/// </summary>
public sealed class ComponentRenderState
{
    // --- Three-state components ---

    /// <summary>Rooms, corridors, walls, floors.</summary>
    public ComponentRenderMode Environment { get; set; } = ComponentRenderMode.FullGraphics;

    /// <summary>Player and all monsters.</summary>
    public ComponentRenderMode Creatures { get; set; } = ComponentRenderMode.FullGraphics;

    /// <summary>Blood splatters.</summary>
    public ComponentRenderMode Blood { get; set; } = ComponentRenderMode.FullGraphics;

    /// <summary>Corpses of dead creatures.</summary>
    public ComponentRenderMode Corpses { get; set; } = ComponentRenderMode.FullGraphics;

    /// <summary>Collision shape overlays.</summary>
    public ComponentRenderMode Collision { get; set; } = ComponentRenderMode.Invisible;

    /// <summary>Line-of-sight debug lines.</summary>
    public ComponentRenderMode Los { get; set; } = ComponentRenderMode.Invisible;

    /// <summary>Combat debug info overlays.</summary>
    public ComponentRenderMode CombatDebug { get; set; } = ComponentRenderMode.Invisible;

    // --- On/Off toggles ---

    public bool ShowTileCoords  { get; set; } = false;
    public bool ShowDebugPanel  { get; set; } = false;
    public bool ShowCollisionDiagnostics { get; set; } = false;

    // --- Rendering tech toggles (number row) ---

    public bool ShowContours      { get; set; } = false;
    public bool ShowContourMask   { get; set; } = false;
    public bool ShowDistanceField { get; set; } = false;
    public bool ShowFloor         { get; set; } = true;
    public bool ShowInteriorWalls { get; set; } = false;
    public bool ShowExteriorWalls { get; set; } = true;
    public bool ShowPlayer        { get; set; } = true;

    // --- Helpers ---

    /// <summary>
    /// Returns true when creatures should use debug (pink shape) rendering.
    /// Convenience property consumed by creature renderers.
    /// </summary>
    public bool IsCreatureDebugMode => Creatures == ComponentRenderMode.Debug;

    /// <summary>
    /// Limb inspector hotkeys apply whenever creatures are drawn (debug or full graphics),
    /// independent of environment/blood/etc. modes. The panel UI is separate; see
    /// <see cref="ShowLimbInspectorPanelUi"/>.
    /// </summary>
    public bool ShowLimbInspectorPanel => Creatures != ComponentRenderMode.Invisible;

    /// <summary>
    /// When true (and <see cref="ShowLimbInspectorPanel"/>), the limb inspector HUD panel is shown.
    /// Default off so the panel does not cover normal gameplay until toggled.
    /// </summary>
    public bool ShowLimbInspectorPanelUi { get; set; } = false;

    /// <summary>
    /// Advances a <see cref="ComponentRenderMode"/> one step through the cycle:
    /// FullGraphics -> Debug -> Invisible -> FullGraphics.
    /// </summary>
    public static ComponentRenderMode Cycle(ComponentRenderMode current) => current switch
    {
        ComponentRenderMode.FullGraphics => ComponentRenderMode.Debug,
        ComponentRenderMode.Debug        => ComponentRenderMode.Invisible,
        ComponentRenderMode.Invisible    => ComponentRenderMode.FullGraphics,
        _                                => ComponentRenderMode.FullGraphics
    };

    /// <summary>
    /// F1 master toggle.
    /// If all three-state components are <see cref="ComponentRenderMode.FullGraphics"/>,
    /// sets all to <see cref="ComponentRenderMode.Debug"/>.
    /// Otherwise resets to normal game rendering with collision, LOS, and combat overlays off
    /// (<see cref="ComponentRenderMode.Invisible"/> for those three).
    /// </summary>
    public void ApplyMasterToggle()
    {
        bool allFull = Environment  == ComponentRenderMode.FullGraphics
                    && Creatures    == ComponentRenderMode.FullGraphics
                    && Blood        == ComponentRenderMode.FullGraphics
                    && Corpses      == ComponentRenderMode.FullGraphics
                    && Collision    == ComponentRenderMode.FullGraphics
                    && Los          == ComponentRenderMode.FullGraphics
                    && CombatDebug  == ComponentRenderMode.FullGraphics;

        if (allFull)
        {
            var target = ComponentRenderMode.Debug;
            Environment = Creatures = Blood = Corpses = Collision = Los = CombatDebug = target;
        }
        else
        {
            Environment = Creatures = Blood = Corpses = ComponentRenderMode.FullGraphics;
            Collision = Los = CombatDebug = ComponentRenderMode.Invisible;
        }
    }
}
