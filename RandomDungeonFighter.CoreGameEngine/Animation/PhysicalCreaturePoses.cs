using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Session-owned pose playback; hit selection and renderer sample the same snapshot.</summary>
public sealed class PhysicalCreaturePoses(ISpeciesDefinitionService species,Func<EntityId,ItemInstance?> resolveItem)
{
    private sealed class Entry(CreatureEntity creature,CreatureRigLayout layout,WalkTuning tuning)
    {
        internal CreatureEntity Creature=creature;
        internal CreatureRigLayout Layout=layout;
        internal CreaturePosePlayer Player=new(layout,tuning);
        internal SpatialCoordinate? Previous;
        internal PhysicalRigSnapshot? Snapshot;
    }
    private readonly Dictionary<EntityId,Entry> _entries=new();
    private readonly GripAssessmentService _grips=new();
    public WalkTuning Tuning {get;}=new();
    public float StrideMultiplier(EntityId id)=>_entries.GetValueOrDefault(id)?.Player.StrideMultiplier??1;
    public PhysicalRigSnapshot? Get(EntityId id)=>_entries.GetValueOrDefault(id)?.Snapshot;
    public void Clear()=>_entries.Clear();

    public void Advance(GameSessionController controller,CreatureEntity? player,float seconds,float? playerSwing,
        IReadOnlyDictionary<EntityId,PhysicalActionPose>? actions=null,int? kickSide=null,float? kickProgress=null,float? nodProgress=null)
    {
        var view=controller.GetPhysicalPlayerView();
        var size=controller.Session.Config.SegmentSizeTiles;
        var live=new HashSet<EntityId>();
        if(player is not null)
            Sample(player,view.Position,size,new(seconds,controller.EffectiveSpeedTilesPerSecond,
                controller.IsPhysicalGrounded,controller.IsJumping?controller.JumpProgress:null,playerSwing,kickSide,kickProgress,nodProgress),live,
                action:actions?.GetValueOrDefault(player.Id));
        if(controller.CurrentDigState is { } body&&view.Context!=PhysicalMovementContext.Space)
        {
            var world=new WorldVolumeQueries(size,controller.Session.CreateVolume);
            foreach(var m in body.Monsters.Concat(body.DeadMonsters))
            {
                if(!m.UsesPhysicalPosition||!m.IsActive)continue;
                var relative=SpatialCoordinateMath.RelativeTo(m.Position,view.Position,size);
                if(relative.X*relative.X+relative.Y*relative.Y+relative.Z*relative.Z>80*80)continue;
                var radius=m.CollisionRadius>0?Math.Min(m.CollisionRadius,.49f):.35f;
                var foot=SpatialCoordinateMath.Translate(m.Position,size,0,0,-radius);
                var supported=world.HasSupport(foot,0,0,-1,.025);
                var swing=m.SwingTimer>0&&m.SwingDuration>0?Math.Clamp(1-m.SwingTimer/m.SwingDuration,0,1):(float?)null;
                var action=actions?.GetValueOrDefault(m.Id);
                Sample(m,m.Position,size,new(seconds,0,supported,SwingProgress:action?.Progress??swing),live,true,action);
            }
        }
        foreach(var id in _entries.Keys.Where(id=>!live.Contains(id)).ToArray())_entries.Remove(id);
    }

    private void Sample(CreatureEntity creature,SpatialCoordinate position,int size,CreatureMotionFrame frame,
        HashSet<EntityId> live,bool measureSpeed=false,PhysicalActionPose? action=null)
    {
        if(!_entries.TryGetValue(creature.Id,out var entry)||!ReferenceEquals(entry.Creature,creature)||
            !entry.Layout.Parts.Select(p=>p.Part).ToHashSet().SetEquals(creature.BodyParts.Where(p=>!p.IsOrgan)))
        {
            entry=new(creature,CreatureRigLayout.Build(creature.BodyParts),Tuning);
            _entries[creature.Id]=entry;
        }
        if(measureSpeed&&frame.Seconds>0&&entry.Previous is { } previous)
        {
            var d=SpatialCoordinateMath.RelativeTo(position,previous,size);
            frame=frame with {SpeedTilesPerSecond=(float)(Math.Sqrt(d.X*d.X+d.Y*d.Y)/frame.Seconds)};
        }
        entry.Previous=position;
        var grip=action is not null?action.Grip:frame.SwingProgress.HasValue?_grips.AssessEquipped(creature,resolveItem):null;
        var pose=creature.IsDead?null:entry.Player.Step(frame,grip);
        entry.Snapshot=PhysicalRigSnapshot.Create(creature,entry.Layout,species.GetDefinition(creature.SpeciesId),
            pose,entry.Player.GroundContact,frame.KickSide,creature.IsDead?1:entry.Player.BobScale);
        live.Add(creature.Id);
    }
}
