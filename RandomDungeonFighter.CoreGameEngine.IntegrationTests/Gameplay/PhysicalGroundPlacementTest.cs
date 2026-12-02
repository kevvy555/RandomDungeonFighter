using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalGroundPlacementTest
{
    private static TerrainMotionSolver Floor()=>new(new WorldVolumeQueries(8,a=>
        new UniformSegmentVolume(a,8,a.SegZ<0?SegmentTileKind.Rock:SegmentTileKind.Space)));

    [TestCase(.35f,.45f)]
    [TestCase(.45f,.25f)]
    public void GroundedMigrationPreservesSupportAndCanonicalHorizontalCoordinates(float oldHeight,float newHeight)
    {
        var solver=Floor();
        var old=new PhysicalClearanceShape(oldHeight);
        var next=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,newHeight),Vector3.UnitZ);
        var saved=new SpatialCoordinate(-1,2,0,7.5f,1.5f,oldHeight+.001f);
        Assert.That(PhysicalGroundPlacement.TryAlignSavedCenter(solver,saved,old,next,Vector3.UnitZ,out var result),Is.True);
        Assert.That(result.Segment,Is.EqualTo(saved.Segment));
        Assert.That(result.Local.X,Is.EqualTo(saved.Local.X));
        Assert.That(result.Local.Y,Is.EqualTo(saved.Local.Y));
        Assert.That(result.Local.Z,Is.EqualTo(newHeight+.001f).Within(.0001));
    }

    [Test]
    public void AirborneSavedPositionIsNotShifted()
    {
        var saved=new SpatialCoordinate(0,0,0,2,2,4);
        var next=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ);
        Assert.That(PhysicalGroundPlacement.TryAlignSavedCenter(Floor(),saved,new(.35f),next,Vector3.UnitZ,out var result),Is.True);
        Assert.That(result,Is.EqualTo(saved));
    }

    [Test]
    public void InsufficientClearanceRejectsMigrationWithoutRelocatingSavedPosition()
    {
        var body=new CelestialBodyState();body.SetRoom(1,1,1);
        var solver=new TerrainMotionSolver(new WorldVolumeQueries(8,a=>
            new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body)));
        var saved=new SpatialCoordinate(0,0,0,1.5f,1.5f,1.3501f);
        var next=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.65f),Vector3.UnitZ);
        Assert.That(PhysicalGroundPlacement.TryAlignSavedCenter(solver,saved,new(.35f),next,Vector3.UnitZ,out var result),Is.False);
        Assert.That(result,Is.EqualTo(saved));
    }

    [Test]
    public void ObliqueRadialSupportPreservesActualVoxelFaceInsteadOfCapsuleHeight()
    {
        var solver=new TerrainMotionSolver(new WorldVolumeQueries(8,a=>
            new UniformSegmentVolume(a,8,a.SegX<0?SegmentTileKind.Rock:SegmentTileKind.Open)));
        var up=Vector3.Normalize(new Vector3(.6f,0,.8f));
        var previous=new PhysicalClearanceShape(.35f);
        var next=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),up);
        var saved=new SpatialCoordinate(0,0,0,.351f,2,2);
        Assert.That(PhysicalGroundPlacement.TryAlignSavedCenter(solver,saved,previous,next,up,out var position),Is.True);
        Assert.That(position.Local.X,Is.EqualTo(next.HalfExtents.X+.001f).Within(.0001));
        Assert.That(next.CanOccupy(solver,position),Is.True);
        Assert.That(GroundGravity.HasSupport(solver,position,next,up),Is.True);
        Assert.That(position.Local.Y,Is.EqualTo(saved.Local.Y));
    }
}
