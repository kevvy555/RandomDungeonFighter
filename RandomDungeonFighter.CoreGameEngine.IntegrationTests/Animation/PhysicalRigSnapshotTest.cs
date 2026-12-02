using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class PhysicalRigSnapshotTest
{
    [TestCase(0)]
    [TestCase(42)]
    [TestCase(123)]
    public void AllSpeciesShareExplicitMetreScaleAndStandingCollisionEnvelope(int seed)
    {
        var store=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(store);
        var calibration=new PhysicalAnatomyCalibration(3);
        foreach(var species in store.AllSpecies)
        {
            var actor=new Character();
            actor.SetBodyParts(new SpeciesBodyGenerator().Generate(species,seed));
            var layout=CreatureRigLayout.Build(actor.BodyParts);
            var shape=calibration.StandingShape(actor);
            var snapshot=PhysicalRigSnapshot.Create(actor,layout,species,null,calibration:calibration);
            Assert.That(snapshot.UsesAnatomicalScale,Is.True);
            Assert.That(snapshot.Scale,Is.EqualTo(1f/3).Within(.000001));
            Assert.That(snapshot.StandingHalfHeight,Is.EqualTo(shape.HalfHeight));
            Assert.That(layout.BoundsSize.Y*snapshot.Scale,Is.LessThanOrEqualTo(shape.HalfHeight*2+.00001f));
            Assert.That(Math.Max(layout.BoundsSize.X,layout.BoundsSize.Z)*snapshot.Scale,Is.EqualTo(shape.Radius*2).Within(.00001));
            foreach(var joint in snapshot.Joints.Where(j=>j.Visible))
            for(var x=-1;x<=1;x+=2)
            for(var y=-1;y<=1;y+=2)
            for(var z=-1;z<=1;z+=2)
            {
                var vertex=Vector3.Abs(Vector3.Transform(new Vector3(x,y,z)*.5f,joint.MeshTransform)*snapshot.Scale);
                Assert.That(vertex.X,Is.LessThanOrEqualTo(shape.Radius+.00001f));
                Assert.That(vertex.Y,Is.LessThanOrEqualTo(shape.HalfHeight+.00001f));
                Assert.That(vertex.Z,Is.LessThanOrEqualTo(shape.Radius+.00001f));
            }
        }
    }

    [Test]
    public void CandidateCalibrationPreservesActualAnatomicalSizeThroughDeath()
    {
        var species=InitialSpeciesData.Human.Definition;
        var actor=new Character{CollisionRadius=.35f};
        actor.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var calibration=new PhysicalAnatomyCalibration(3);
        var layout=CreatureRigLayout.Build(actor.BodyParts);
        var before=calibration.StandingShape(actor);
        var legacy=PhysicalRigSnapshot.Create(actor,layout,species,null);
        Assert.That(legacy.Scale,Is.EqualTo(.7f/layout.LargestExtent).Within(.00001));
        Assert.That(legacy.UsesAnatomicalScale,Is.False);
        actor.IsDead=true;
        var corpse=PhysicalRigSnapshot.Create(actor,layout,species,null,calibration:calibration);
        Assert.That(corpse.UsesAnatomicalScale,Is.True);
        Assert.That(corpse.Scale,Is.EqualTo(calibration.TilesPerMetre));
        var legacyCorpse=PhysicalRigSnapshot.Create(actor,layout,species,null);
        Assert.That(legacyCorpse.UsesAnatomicalScale,Is.False);
        Assert.That(legacyCorpse.Scale,Is.EqualTo(legacy.Scale));
        Assert.That(calibration.StandingShape(actor),Is.EqualTo(before));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void InvalidScaleIsRejected(float metresPerTile)
        =>Assert.Throws<ArgumentOutOfRangeException>(()=>new PhysicalAnatomyCalibration(metresPerTile));
}
