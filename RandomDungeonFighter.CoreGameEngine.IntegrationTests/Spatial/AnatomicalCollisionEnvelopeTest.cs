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
    public void PrototypeCannotSilentlyBypassRadiusOnlyDoorOrActorCallback()
    {
        var queries=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(queries,(p,r)=>true);
        var start=new SpatialCoordinate(0,0,0,2,2,2);
        Assert.That(solver.CanOccupy(start,.35f),Is.False);
        Assert.Throws<InvalidOperationException>(()=>solver.CanOccupyAnatomyTerrain(start,
            new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ));
    }
}
