using RandomDungeonFighter.CoreGameEngine.Input;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Per-presentation component visibility and inspection, not world state.
/// Modes follow the existing full/debug/invisible cycle.</summary>
public sealed class PhysicalRenderState
{
    public ComponentRenderMode Environment {get;private set;}
    public ComponentRenderMode Creatures {get;private set;}=ComponentRenderMode.Debug;
    public ComponentRenderMode Blood {get;private set;}
    public ComponentRenderMode Corpses {get;private set;}
    public bool ShowTileCoordinates {get;private set;}

    public bool Apply(InputAction action)
    {
        switch(action)
        {
            case InputAction.MasterDebugToggle:
                var mode=Environment==ComponentRenderMode.FullGraphics&&Creatures==ComponentRenderMode.FullGraphics&&
                    Blood==ComponentRenderMode.FullGraphics&&Corpses==ComponentRenderMode.FullGraphics
                    ?ComponentRenderMode.Debug:ComponentRenderMode.FullGraphics;
                Environment=Creatures=Blood=Corpses=mode;
                break;
            case InputAction.CycleEnvironment:Environment=Cycle(Environment);break;
            case InputAction.CycleCreatures:Creatures=Cycle(Creatures);break;
            case InputAction.CycleBlood:Blood=Cycle(Blood);break;
            case InputAction.CycleCorpses:Corpses=Cycle(Corpses);break;
            case InputAction.ToggleTileCoords:ShowTileCoordinates=!ShowTileCoordinates;break;
            default:return false;
        }
        return true;
    }

    private static ComponentRenderMode Cycle(ComponentRenderMode mode)=>mode switch
    {
        ComponentRenderMode.FullGraphics=>ComponentRenderMode.Debug,
        ComponentRenderMode.Debug=>ComponentRenderMode.Invisible,
        _=>ComponentRenderMode.FullGraphics
    };
}
