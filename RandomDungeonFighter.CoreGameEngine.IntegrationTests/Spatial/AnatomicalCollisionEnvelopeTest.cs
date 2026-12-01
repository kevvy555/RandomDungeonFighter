using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class AnatomicalCollisionEnvelopeTest
{
    [TestCase(0)]
    [TestCase(42)]
    [TestCase(123)]
    public void EverySeededStandingSpeciesFitsOneTileAtCandidateScale(int seed)
    {
        var store=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(store);
        var body=new CelestialBodyState();body.SetRoom(7,0,0);body.SetRoom(8,0,0);
        var queries=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body));
        var solver=new TerrainMotionSolver(queries);
        foreach(var species in store.AllSpecies)
        {
            var layout=CreatureRigLayout.Build(new SpeciesBodyGenerator().Generate(species,seed));
            var shape=AnatomicalCollisionEnvelope.FromStandingRig(layout);
            Assert.That(shape.Height,Is.LessThan(1),species.SpeciesId);
            Assert.That(shape.Radius,Is.LessThan(.5f),species.SpeciesId);
            var start=VoxelAddress.FromAbsolute(7,0,0,8).Center;
            Assert.That(solver.CanOccupyAnatomyTerrain(start,shape,Vector3.UnitZ),Is.True,species.SpeciesId);
            var end=solver.SweepAnatomyTerrain(start,Vector3.UnitX,shape,Vector3.UnitZ);
            Assert.That(end.Segment.SegX,Is.EqualTo(1),species.SpeciesId);
            Assert.That(end.Local.X,Is.EqualTo(.5f).Within(.001f),species.SpeciesId);
        }
    }

    [Test]
    public void StandingEnvelopeUsesIndependentHeightAndWidthAndRotatesWithLocalUp()
    {
        var shape=new AnatomicalCollisionEnvelope(.15f,.45f);
        Assert.That(shape.ConservativeHalfExtents(Vector3.UnitZ),Is.EqualTo(new Vector3(.15f,.15f,.45f)));
        Assert.That(shape.ConservativeHalfExtents(Vector3.UnitX),Is.EqualTo(new Vector3(.45f,.15f,.15f)));
        var diagonal=shape.ConservativeHalfExtents(new Vector3(1,0,1));
        Assert.That(diagonal.X,Is.EqualTo(.15f+.3f/MathF.Sqrt(2)).Within(.00001));
        Assert.That(diagonal.Z,Is.EqualTo(diagonal.X).Within(.00001));
    }

    [Test]
    public void SweptStandingAndRadialEnvelopeStopAtCorrectSolidFace()
    {
        var queries=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegZ<0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(queries);
        var shape=new AnatomicalCollisionEnvelope(.15f,.45f);
        var start=new SpatialCoordinate(0,0,0,2,2,2);
        var standing=solver.SweepAnatomyTerrain(start,-Vector3.UnitZ*4,shape,Vector3.UnitZ,false);
        var radial=solver.SweepAnatomyTerrain(start,-Vector3.UnitZ*4,shape,Vector3.UnitX,false);
        Assert.That(standing.Local.Z,Is.EqualTo(.45f).Within(.001f));
        Assert.That(radial.Local.Z,Is.EqualTo(.15f).Within(.001f));
        Assert.That(solver.CanOccupyAnatomyTerrain(standing,shape,Vector3.UnitZ),Is.True);
        Assert.That(solver.CanOccupyAnatomyTerrain(radial,shape,Vector3.UnitX),Is.True);
    }

    [Test]
    public void AnatomicalNavigationAndGravityShareHeightAndLiveDoorClearance()
    {
        var body=new CelestialBodyState();
        body.SetDug(1,1,1);body.SetDug(1,2,1);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body));
        var solver=new TerrainMotionSolver(world,isEnvelopeBlocked:(pos,half)=>
            PhysicalDoorCollision.IsBlocked(body.Doors,pos,half,8));
        var navigation=new PhysicalPathfinder(world,solver);
        var shape=new AnatomicalCollisionEnvelope(.15f,.45f);
        var from=VoxelAddress.FromAbsolute(1,1,1,8);var to=VoxelAddress.FromAbsolute(1,2,1,8);
        Assert.That(navigation.TryGetWaypoint(from,shape,out var waypoint),Is.True);
        Assert.That(waypoint.Local.Z,Is.EqualTo(1.4501f).Within(.0001));
        Assert.That(navigation.FindPath(from,to,shape),Is.Not.Null);
        var gravity=new GroundGravity();
        var landed=gravity.Step(solver,from.Center,shape,Vector3.UnitZ,.3f);
        Assert.That(landed.Local.Z,Is.EqualTo(1.45f).Within(.001));
        Assert.That(GroundGravity.HasSupport(solver,landed,shape,Vector3.UnitZ),Is.True);
        var door=new DoorInstance(EntityId.New()){Position=new SpatialCoordinate(1,1,1,0,0,0),
            Width=1,FaceDirection=CardinalDirection.North,SwingDirection=DoorSwingDirection.Left};
        body.Doors.AddDoor(door);
        Assert.That(navigation.FindPath(from,to,shape),Is.Null);
        door.State=DoorState.Destroyed;
        Assert.That(navigation.FindPath(from,to,shape),Is.Not.Null);
    }

    [Test]
    public void DoorAndActorCollisionRespectIndependentVerticalClearance()
    {
        var shape=new AnatomicalCollisionEnvelope(.15f,.45f);
        var half=shape.ConservativeHalfExtents(Vector3.UnitZ);
        var door=new PhysicalDoorPanel(new SpatialCoordinate(0,0,0,2,2,2),1,0,1);
        var above=new SpatialCoordinate(0,0,0,2.5f,2,3.3f);
        Assert.That(door.Overlaps(above,.15f,8),Is.False);
        Assert.That(door.Overlaps(above,half,8),Is.True);
        Assert.That(door.Overlaps(above,shape.ConservativeHalfExtents(Vector3.UnitX),8),Is.False);
        var body=new CelestialBodyState();
        var actor=new MonsterInstance{IsActive=true,State=MonsterState.Alive};
        actor.SetPhysicalLocation(new SpatialCoordinate(0,0,0,2,2,2),0,0,8);
        body.Monsters.Add(actor);
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Open));
        var actors=new PhysicalActorCollision(new TerrainMotionSolver(world),()=>body);
        var mover=new SpatialCoordinate(0,0,0,2,2,2.7f);
        Assert.That(actors.IsEnvelopeBlocked(mover,half,_=>half),Is.True);
        Assert.That(actors.IsEnvelopeBlocked(mover,new Vector3(.15f),_=>new Vector3(.15f)),Is.False);
        Assert.That(actors.IsEnvelopeBlocked(mover,half,_=>half,actor),Is.False);
    }

    [Test]
    public void PrototypeCannotSilentlyBypassRadiusOnlyDoorOrActorCallback()
    {
        var queries=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(queries,(p,r)=>true);
        var start=new SpatialCoordinate(0,0,0,2,2,2);
        Assert.That(solver.CanOccupy(start,.35f),Is.False);
        Assert.Throws<InvalidOperationException>(()=>solver.CanOccupyAnatomyTerrain(start,
            new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ));
    }

    [Test]
    public void DualDynamicContractsKeepLegacyAndAnatomicalQueriesIndependent()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Space));
        var legacyCalls=0;var anatomyCalls=0;
        var solver=new TerrainMotionSolver(world,(p,r)=>{legacyCalls++;return false;},
            (p,half)=>{anatomyCalls++;return true;});
        var center=new SpatialCoordinate(0,0,0,2,2,2);
        var legacy=new PhysicalClearanceShape(.35f);
        var anatomy=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ);
        Assert.That(legacy.CanOccupy(solver,center),Is.True);
        Assert.That(legacyCalls,Is.EqualTo(1));Assert.That(anatomyCalls,Is.Zero);
        Assert.That(anatomy.CanOccupy(solver,center),Is.False);
        Assert.That(legacyCalls,Is.EqualTo(1));Assert.That(anatomyCalls,Is.EqualTo(1));
        var envelopeOnly=new TerrainMotionSolver(world,isEnvelopeBlocked:(p,half)=>true);
        Assert.That(legacy.CanOccupy(envelopeOnly,center),Is.False);
    }

    [Test]
    public void EnvelopeQueryUsesTheSameResolvedActorShapeAsPushCollision()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Open));
        var body=new CelestialBodyState();
        var actor=new MonsterInstance{IsActive=true,State=MonsterState.Alive};
        actor.SetPhysicalLocation(new SpatialCoordinate(0,0,0,2,2,2),0,0,8);
        body.Monsters.Add(actor);
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ);
        var actors=new PhysicalActorCollision(new TerrainMotionSolver(world),()=>body,resolveShape:_=>shape);
        var candidate=new SpatialCoordinate(0,0,0,2,2,2.7f);
        Assert.That(actors.IsEnvelopeBlocked(candidate,shape.HalfExtents),Is.True);
        Assert.That(actors.IsBlocked(candidate,shape),Is.True);
        candidate=new SpatialCoordinate(0,0,0,2,2,3);
        Assert.That(actors.IsEnvelopeBlocked(candidate,shape.HalfExtents),Is.False);
        Assert.That(actors.IsBlocked(candidate,shape),Is.False);
    }

    [Test]
    public void ReorientationIncludesInteriorExtremaNotJustEndpointBounds()
    {
        var envelope=new AnatomicalCollisionEnvelope(.15f,.45f);
        var from=Vector3.Normalize(new Vector3(1,0,1));
        var to=Vector3.Normalize(new Vector3(1,0,-1));
        var bound=envelope.ReorientationHalfExtents(from,to);
        Assert.That(bound.X,Is.EqualTo(.45f).Within(.00001));
        Assert.That(bound.Y,Is.EqualTo(.15f).Within(.00001));
        Assert.That(bound.Z,Is.EqualTo(.15f+.3f/MathF.Sqrt(2)).Within(.00001));
        Assert.That(envelope.ReorientationHalfExtents(Vector3.UnitZ,-Vector3.UnitZ),
            Is.EqualTo(new Vector3(.45f)));
    }

    [TestCase(1,2,3,4,5,6)]
    [TestCase(-2,1,3,4,-5,6)]
    [TestCase(0,0,1,0,0,1)]
    public void RotationBoundContainsEverySampledIntermediateAxis(float x,float y,float z,float a,float b,float c)
    {
        var envelope=new AnatomicalCollisionEnvelope(.13f,.43f);
        var from=Vector3.Normalize(new Vector3(x,y,z));
        var to=Vector3.Normalize(new Vector3(a,b,c));
        var bound=envelope.ReorientationHalfExtents(from,to);
        var dot=Math.Clamp(Vector3.Dot(from,to),-1,1);
        var tangent=to-from*dot;
        var angle=MathF.Atan2(tangent.Length(),dot);
        if(tangent.LengthSquared()>1e-8f)tangent=Vector3.Normalize(tangent);
        else tangent=Vector3.UnitX;
        for(var i=0;i<=100;i++)
        {
            var t=angle*i/100;
            var half=envelope.ConservativeHalfExtents(from*MathF.Cos(t)+tangent*MathF.Sin(t));
            Assert.That(half.X,Is.LessThanOrEqualTo(bound.X+.00001f));
            Assert.That(half.Y,Is.LessThanOrEqualTo(bound.Y+.00001f));
            Assert.That(half.Z,Is.LessThanOrEqualTo(bound.Z+.00001f));
        }
    }
}
