using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Explicit scale admission before movement is constructed. A
/// populated legacy world cannot be silently reinterpreted or partially
/// migrated. Empty legacy starts can align the player on the same support.
/// Already calibrated saves must match the requested session calibration.</summary>
public static class PhysicalCalibrationTransition
{
    public static PhysicalMovementSnapshot? Prepare(GameSession session,WorldVolumeQueries world,
        PhysicalMovementSnapshot? saved,PhysicalAnatomyCalibration? calibration,AnatomicalCollisionEnvelope? anatomy)
    {
        var requested=calibration?.MetresPerTile;
        if(saved?.MetresPerTile is { } recorded&&recorded!=requested)
            throw new InvalidOperationException("Saved anatomical scale does not match the requested session calibration.");
        if(calibration is null)return saved;
        if(anatomy is not { } envelope)
            throw new InvalidOperationException("Missing calibrated player clearance.");
        if(saved?.MetresPerTile==requested)return saved;
        if(session.SphereDigStates.Values.Any(body=>body.Monsters.Count>0||body.DeadMonsters.Count>0||
            body.PlacedObjects.Any(o=>o.DetachedAnatomy is not null)))
            throw new InvalidOperationException("Existing physical actors or detached anatomy require an explicit scale migration.");
        if(saved is null)return null;
        if(saved.Context==PhysicalMovementContext.Space)return saved with {MetresPerTile=requested};
        if(saved.BodyId is not { } bodyId||session.GetDigState(bodyId) is not { } state)
            throw new InvalidOperationException("Calibrated ground placement requires the saved celestial body.");
        var up=Vector3.UnitZ;
        if(saved.Context==PhysicalMovementContext.Surface)
        {
            var sphere=session.Spatial?.FindAllSphereRegions().FirstOrDefault(b=>b.Region.Id==bodyId).Sphere;
            if(sphere is null)throw new InvalidOperationException("Calibrated surface placement requires the saved sphere.");
            up=PhysicalRigFrame.Surface(saved.Position,sphere,world.SegmentSize,saved.FacingAngle).Up;
        }
        var terrain=new TerrainMotionSolver(world,
            (p,r)=>PhysicalDoorCollision.IsBlocked(state.Doors,p,r,world.SegmentSize),
            (p,half)=>PhysicalDoorCollision.IsBlocked(state.Doors,p,half,world.SegmentSize));
        var previous=new PhysicalClearanceShape(PhysicalActorCollision.Radius(session.World.Player.CollisionRadius));
        var next=new PhysicalClearanceShape(envelope,up);
        var position=saved.Position;
        if(saved.Jump is not null||saved.FallSpeed>0)
        {
            if(!next.CanOccupy(terrain,position))
                throw new InvalidOperationException("Saved airborne actor has insufficient calibrated clearance.");
        }
        else if(!PhysicalGroundPlacement.TryAlignSavedCenter(terrain,position,previous,next,up,out position))
            throw new InvalidOperationException("Saved player cannot be aligned to the calibrated support without overlap.");
        return saved with {Position=position,MetresPerTile=requested};
    }
}
