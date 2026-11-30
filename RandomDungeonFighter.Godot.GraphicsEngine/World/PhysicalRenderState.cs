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
    public ComponentRenderMode Collision {get;private set;}
    public ComponentRenderMode Los {get;private set;}
    public ComponentRenderMode CombatDebug {get;private set;}
    public bool ShowTileCoordinates {get;private set;}
    public bool ShowContours {get;private set;}
    public bool ShowContourMask {get;private set;}
    public bool ShowDistanceField {get;private set;}
    public bool ShowFloor {get;private set;}=true;
    public bool ShowInteriorWalls {get;private set;}=true;
    public bool ShowExteriorWalls {get;private set;}=true;

    public bool Apply(InputAction action)
    {
        switch(action)
        {
            case InputAction.MasterDebugToggle:
                var mode=Environment==ComponentRenderMode.FullGraphics&&Creatures==ComponentRenderMode.FullGraphics&&
                    Blood==ComponentRenderMode.FullGraphics&&Corpses==ComponentRenderMode.FullGraphics&&
                    Collision==ComponentRenderMode.FullGraphics&&Los==ComponentRenderMode.FullGraphics&&CombatDebug==ComponentRenderMode.FullGraphics
                    ?ComponentRenderMode.Debug:ComponentRenderMode.FullGraphics;
                Environment=Creatures=Blood=Corpses=Collision=Los=CombatDebug=mode;
                break;
            case InputAction.CycleEnvironment:Environment=Cycle(Environment);break;
            case InputAction.CycleCreatures:Creatures=Cycle(Creatures);break;
            case InputAction.CycleBlood:Blood=Cycle(Blood);break;
            case InputAction.CycleCorpses:Corpses=Cycle(Corpses);break;
            case InputAction.CycleCollision:Collision=Cycle(Collision);break;
            case InputAction.CycleLos:Los=Cycle(Los);break;
            case InputAction.CycleCombatDebug:CombatDebug=Cycle(CombatDebug);break;
            case InputAction.ToggleTileCoords:ShowTileCoordinates=!ShowTileCoordinates;break;
            case InputAction.ToggleContours:ShowContours=!ShowContours;break;
            case InputAction.ToggleContourMask:ShowContourMask=!ShowContourMask;break;
            case InputAction.ToggleDistanceField:ShowDistanceField=!ShowDistanceField;break;
            case InputAction.ToggleFloor:ShowFloor=!ShowFloor;break;
            case InputAction.ToggleInteriorWalls:ShowInteriorWalls=!ShowInteriorWalls;break;
            case InputAction.ToggleExteriorWalls:ShowExteriorWalls=!ShowExteriorWalls;break;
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
