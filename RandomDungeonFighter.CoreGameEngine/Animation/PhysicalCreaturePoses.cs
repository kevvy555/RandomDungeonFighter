using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Session-owned pose playback; hit selection and renderer sample the same snapshot.</summary>
public sealed class PhysicalCreaturePoses(ISpeciesDefinitionService species,Func<EntityId,ItemInstance?> resolveItem,
    PhysicalAnatomyCalibration? calibration=null)
{
    private sealed class Entry(CreatureEntity creature,CreatureRigLayout layout,WalkTuning tuning)
    {
        internal CreatureEntity Creature=creature;
        internal CreatureRigLayout Layout=layout;
        internal CreaturePosePlayer Player=new(layout,tuning);
        internal SpatialCoordinate? Previous;
        internal PhysicalRigSnapshot? Snapshot;
        internal IEnumerable<PhysicalRigSnapshot>? Strike;
        internal TerrainFootPlacement Feet=new();
    }
    private readonly Dictionary<EntityId,Entry> _entries=new();
    private readonly GripAssessmentService _grips=new();
    public WalkTuning Tuning {get;}=new();
    // Physical cadence reads movement; it no longer modulates authoritative speed.
    public float StrideMultiplier(EntityId id)=>1;
    public PhysicalRigSnapshot? Get(EntityId id)=>_entries.GetValueOrDefault(id)?.Snapshot;
    public IEnumerable<PhysicalRigSnapshot> GetStrike(EntityId id)=>
        _entries.GetValueOrDefault(id)?.Strike??Array.Empty<PhysicalRigSnapshot>();
    public void Clear()=>_entries.Clear();

    public void Advance(GameSessionController controller,CreatureEntity? player,float seconds,float? playerSwing,
        IReadOnlyDictionary<EntityId,PhysicalActionPose>? actions=null,int? kickSide=null,float? kickProgress=null,float? nodProgress=null)
    {
        var view=controller.GetPhysicalPlayerView();
        var size=controller.Session.Config.SegmentSizeTiles;
        var live=new HashSet<EntityId>();
        var world=new WorldVolumeQueries(size,controller.Session.CreateVolume);
        var playerFrame=view.Context==PhysicalMovementContext.Surface&&controller.FindSphereShape() is { } sphere
            ?PhysicalRigFrame.Surface(view.Position,sphere,size,view.FacingAngle):PhysicalRigFrame.Underground(view.FacingAngle);
        if(player is not null)
        {
            Sample(player,view.Position,size,new(seconds,controller.EffectiveSpeedTilesPerSecond,
                controller.IsPhysicalGrounded,controller.IsJumping?controller.JumpProgress:null,playerSwing,kickSide,kickProgress,nodProgress)
                {LocalTravel=controller.PhysicalLocalTravel,Running=controller.IsRunning,
                    MotionState=controller.PhysicalMotionState,VerticalSpeed=controller.PhysicalVerticalSpeed},live,
                action:actions?.GetValueOrDefault(player.Id),world:view.Context==PhysicalMovementContext.Space?null:world,rigFrame:playerFrame,
                playerClearance:controller.PhysicalClearance);
        }
        if(controller.CurrentDigState is { } body&&view.Context!=PhysicalMovementContext.Space)
        {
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
                Sample(m,m.Position,size,new(seconds,0,supported,SwingProgress:action?.Progress??swing),live,true,action,world,PhysicalRigFrame.Underground(m.FacingAngle));
            }
        }
        foreach(var id in _entries.Keys.Where(id=>!live.Contains(id)).ToArray())_entries.Remove(id);
    }

    private void Sample(CreatureEntity creature,SpatialCoordinate position,int size,CreatureMotionFrame frame,
        HashSet<EntityId> live,bool measureSpeed=false,PhysicalActionPose? action=null,
        WorldVolumeQueries? world=null,PhysicalRigFrame? rigFrame=null,PhysicalClearanceShape? playerClearance=null)
    {
        if(!_entries.TryGetValue(creature.Id,out var entry)||!ReferenceEquals(entry.Creature,creature)||
            !entry.Layout.Parts.Select(p=>p.Part).ToHashSet().SetEquals(creature.BodyParts.Where(p=>!p.IsOrgan)))
        {
            entry=new(creature,CreatureRigLayout.Build(creature.BodyParts),Tuning);
            _entries[creature.Id]=entry;
        }
        if(calibration is not null&&!creature.IsDead&&playerClearance is { } clearance&&
            clearance.Anatomy!=calibration.Envelope(entry.Layout))
            throw new InvalidOperationException("Physical pose calibration must match authoritative player clearance.");
        if(measureSpeed&&calibration is not null&&!creature.IsDead&&world is not null)
        {
            var halfHeight=calibration.Envelope(entry.Layout).HalfHeight;
            var foot=SpatialCoordinateMath.Translate(position,size,0,0,-halfHeight);
            frame=frame with {Grounded=world.HasSupport(foot,0,0,-1,.025)};
        }
        if(measureSpeed&&frame.Seconds>0&&entry.Previous is { } previous)
        {
            var d=SpatialCoordinateMath.RelativeTo(position,previous,size);
            var facing=creature.FacingAngle;
            var right=(float)(d.X*MathF.Cos(facing)+d.Y*MathF.Sin(facing));
            var forward=(float)(d.X*MathF.Sin(facing)-d.Y*MathF.Cos(facing));
            frame=frame with {SpeedTilesPerSecond=(float)(Math.Sqrt(d.X*d.X+d.Y*d.Y)/frame.Seconds),LocalTravel=new Vector2(right,forward),VerticalSpeed=(float)(d.Z/frame.Seconds)};
        }
        entry.Previous=position;
        if(action is not null)
            frame=frame with {SwingProgress=action.Progress,LocalAim=action.Direction is { } aim&&rigFrame is { } basis?basis.ToRig(aim):null,
                SwingImpactFraction=action.ImpactFraction};
        var grip=action is not null?action.Grip:frame.SwingProgress.HasValue?_grips.AssessEquipped(creature,resolveItem):null;
        var pose=creature.IsDead?null:entry.Player.Step(frame,grip);
        var native=creature.IsDead?null:entry.Player.SampleNativeLocomotion(frame,grip);
        var definition=species.GetDefinition(creature.SpeciesId);
        var snapshot=PhysicalRigSnapshot.Create(creature,entry.Layout,definition,
            pose,entry.Player.GroundContact,frame.KickSide,creature.IsDead?1:entry.Player.BobScale,native,calibration:calibration);
        if(native is not null&&frame.Grounded&&world is not null&&rigFrame is { } orientation&&!frame.KickProgress.HasValue)
        {
            if(calibration is not null)
            {
                var solved=PhysicalFootPoseSolver.Solve(world,position,orientation,creature,definition,pose,snapshot,
                    native,entry.Player.GroundContact,entry.Feet,calibration);
                snapshot=solved.Snapshot;native=solved.Pose;entry.Feet=solved.Feet;
            }
            else if(entry.Feet.Apply(world,position,orientation,snapshot,native,entry.Player.GroundContact,definition))
                snapshot=PhysicalRigSnapshot.Create(creature,entry.Layout,definition,pose,entry.Player.GroundContact,
                    frame.KickSide,nativePose:native,resolvedCenter:snapshot.CenterOffset);
        }
        else entry.Feet.Clear();
        if(native is not null&&grip is not null&&action?.WeaponId is { } weaponId&&resolveItem(weaponId) is { } weapon&&
            NativeSupportGrip.Apply(snapshot,native,grip,weapon,definition))
            snapshot=PhysicalRigSnapshot.Create(creature,entry.Layout,definition,pose,entry.Player.GroundContact,
                frame.KickSide,nativePose:native,resolvedCenter:snapshot.CenterOffset,calibration:calibration);
        entry.Snapshot=snapshot;
        entry.Strike=null;
        if(calibration is not null&&native is not null&&grip is not null&&
            action is {ImpactFraction:{ } impactFraction,WeaponId:{ } strikeId}&&
            action.Progress==impactFraction&&resolveItem(strikeId) is { } strikeWeapon)
            entry.Strike=PhysicalStrikeTrajectory.Sample(creature,definition,pose,native,snapshot,
                entry.Player.GroundContact,grip,strikeWeapon,frame.LocalAim,impactFraction,calibration);
        live.Add(creature.Id);
    }
}
