using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class PhysicalCorpseVolumeTest
{
    private const int Size=8;
    private static MonsterInstance Corpse(CelestialBodyState body,SpeciesDefinition species,int seed,float facing)
    {
        var m=new MonsterInstance{IsActive=true,IsDead=true,FacingAngle=facing,CollisionRadius=.35f};
        m.SetBodyParts(new SpeciesBodyGenerator().Generate(species,seed));
        m.SetPhysicalLocation(VoxelAddress.FromAbsolute(-1,2,3,Size).Center,0,0,Size);
        body.DeadMonsters.Add(m);
        return m;
    }

    [TestCase(0)]
    [TestCase(42)]
    [TestCase(123)]
    public void CalibratedLyingBoundsContainRenderedCornersForEverySpecies(int seed)
    {
        var store=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(store);
        var scale=new PhysicalAnatomyCalibration(3);
        foreach(var species in store.AllSpecies)
        {
            var body=new CelestialBodyState();
            var m=Corpse(body,species,seed,.61f);
            var original=m.Position;
            var layout=CreatureRigLayout.Build(m.BodyParts);
            var pose=PhysicalRigSnapshot.Create(m,layout,species,null,calibration:scale);
            var volume=PhysicalCorpseVolume.FromCorpse(body,m,Size,scale.TilesPerMetre);
            var frame=PhysicalRigFrame.Underground(m.FacingAngle);
            Assert.That(pose.IsDead&&pose.UsesAnatomicalScale,Is.True);
            Assert.That(m.Position,Is.EqualTo(original));
            Assert.That(VoxelAddress.FromPosition(volume.Center,Size),Is.EqualTo(VoxelAddress.FromPosition(original,Size)));
            foreach(var joint in pose.Joints.Where(j=>j.Visible))
            for(var x=-1;x<=1;x+=2)
            for(var y=-1;y<=1;y+=2)
            for(var z=-1;z<=1;z+=2)
            {
                var offset=Vector3.Abs(frame.ToWorld(Vector3.Transform(new Vector3(x,y,z)*.5f,joint.MeshTransform))*pose.Scale);
                Assert.That(offset.X,Is.LessThanOrEqualTo(volume.HalfExtents.X+.0001f));
                Assert.That(offset.Y,Is.LessThanOrEqualTo(volume.HalfExtents.Y+.0001f));
                Assert.That(offset.Z,Is.LessThanOrEqualTo(volume.HalfExtents.Z+.0001f));
            }
            Assert.That(volume.Center.Local.Z-volume.HalfExtents.Z,Is.EqualTo(3).Within(.0002));
        }
    }

    [Test]
    public void CorpseLayersUseRealThicknessAndPreserveExistingBlockingCell()
    {
        var body=new CelestialBodyState();
        var species=InitialSpeciesData.Human.Definition;
        var scale=new PhysicalAnatomyCalibration(3);
        var a=Corpse(body,species,42,0);var b=Corpse(body,species,42,0);
        var av=PhysicalCorpseVolume.FromCorpse(body,a,Size,scale.TilesPerMetre);
        var bv=PhysicalCorpseVolume.FromCorpse(body,b,Size,scale.TilesPerMetre);
        Assert.That(Math.Abs(PhysicalSight.Difference(av.Center,bv.Center,Size).Z),
            Is.EqualTo(av.HalfExtents.Z+bv.HalfExtents.Z).Within(.0002));
        Assert.That(PhysicalCorpseStacks.BlockingCells(body,Size),Is.EquivalentTo(new[]{VoxelAddress.FromPosition(a.Position,Size)}));
        Assert.That(av.Overlaps(av.Center,new Vector3(.01f),Size),Is.True);
        Assert.That(av.Overlaps(SpatialCoordinateMath.Translate(av.Center,Size,0,0,av.HalfExtents.Z+.1f),
            new Vector3(.01f),Size),Is.False);
        body.DeadMonsters.Remove(b);
        Assert.That(PhysicalCorpseStacks.BlockingCells(body,Size),Is.Empty);
    }
}
