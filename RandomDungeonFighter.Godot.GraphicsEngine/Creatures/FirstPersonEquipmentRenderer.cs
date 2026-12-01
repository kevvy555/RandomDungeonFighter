using RandomDungeonFighter.CoreGameEngine.Input;
using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Camera-local projection of the actual player rig. No action clock or hit logic.</summary>
public sealed class FirstPersonEquipmentRenderer(Camera3D camera,TerrainMaterialPalette palette,
    ISpeciesDefinitionService? species,Func<EntityId,ItemInstance?>? resolveItem,
    Func<EntityId,PhysicalRigSnapshot?>? resolvePose)
{
    private PrimitiveCreatureRig? _rig;
    public PhysicalRenderState RenderState {get;set;}=new();

    public void Refresh(CreatureEntity? creature,bool underground,float unitsPerTile,WorldCameraPose? actorFrame=null,
        PhysicalRigSnapshot? sharedSnapshot=null)
    {
        if(!underground||creature is null||creature.IsDead)
        {
            Clear();
            return;
        }
        if(_rig is null||!ReferenceEquals(_rig.Creature,creature)||!_rig.MatchesAnatomy())
        {
            Clear();
            _rig=new PrimitiveCreatureRig(creature,palette,species?.GetDefinition(creature.SpeciesId),resolveItem,firstPerson:true);
            camera.AddChild(_rig.Root);
        }
        // Framing is presentation-only. All actual part dimensions and attachments
        // retain their proportions; no proxy body enters the physical world.
        _rig.SetRenderModes(RenderState.Creatures,RenderState.Blood);
        var snapshot=sharedSnapshot??resolvePose?.Invoke(creature.Id);
        if(snapshot is {UsesAnatomicalScale:true,IsDead:false}&&actorFrame is { } actor)
        {
            // Project the real upright body frame into the camera's local
            // coordinates. Looking up/down cannot rotate or enlarge the weapon.
            var inverse=camera.GlobalTransform.Basis.Inverse();
            _rig.PlaceAtScale(camera.ToLocal(actor.Position),inverse*actor.Up,
                inverse*(actor.Target-actor.Position),snapshot.Scale*unitsPerTile);
        }
        else
            _rig.Place(new Vector3(0,-.08f,-.38f)*unitsPerTile,Vector3.Up,Vector3.Forward,.72f*unitsPerTile);
        if(snapshot is not null&&!snapshot.IsDead)_rig.ApplySnapshot(snapshot);
        else _rig.ApplyPose(null);
    }

    public void Clear()
    {
        if(_rig is null)return;
        _rig.Root.GetParent()?.RemoveChild(_rig.Root);
        _rig.Root.QueueFree();
        _rig=null;
    }
}
