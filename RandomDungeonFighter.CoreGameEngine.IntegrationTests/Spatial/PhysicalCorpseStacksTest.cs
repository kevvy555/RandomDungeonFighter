using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class PhysicalCorpseStacksTest
{
    private const int Size=8;
    private static SpatialCoordinate At(long x,long y=2,long z=3)=>VoxelAddress.FromAbsolute(x,y,z,Size).Center;
    private static MonsterInstance Corpse(long x,long z=3,double time=0)
    {
        var corpse=new MonsterInstance{IsDead=true,IsActive=true,State=MonsterState.Dead,
            DeathState=new DeathState{IsDead=true,DeathGameTime=time}};
        corpse.SetPhysicalLocation(At(x,2,z),0,0,Size);
        return corpse;
    }

    [Test]
    public void TwoCorpsesBlockSightButNotTheirOwnTargetAndRemovalReopensRay()
    {
        var body=new CelestialBodyState();
        var a=Corpse(0);var b=Corpse(0);
        body.DeadMonsters.Add(a);
        Assert.That(PhysicalCorpseStacks.BlocksRay(body,At(-1),At(1),Size),Is.False);
        body.DeadMonsters.Add(b);
        Assert.That(PhysicalCorpseStacks.BlocksRay(body,At(-1),At(1),Size),Is.True);
        Assert.That(PhysicalCorpseStacks.BlocksRay(body,At(-1),At(0),Size,
            VoxelAddress.FromPosition(a.Position,Size)),Is.False);
        Assert.That(PhysicalCorpseStacks.BlocksRay(body,At(-1,2,4),At(1,2,4),Size),Is.False);
        b.IsActive=false;
        Assert.That(PhysicalCorpseStacks.BlocksRay(body,At(-1),At(1),Size),Is.False);
        PhysicalCorpseStacks.Rebuild(body,Size);
        Assert.That(a.DeathState!.StackHeight,Is.EqualTo(1));
    }

    [Test]
    public void StackPoseAnchorsAreDistinctStableAndRemainInOccupiedVoxel()
    {
        var body=new CelestialBodyState();
        var first=Corpse(-1,time:1);var second=Corpse(-1,time:2);var third=Corpse(-1,time:3);
        body.DeadMonsters.AddRange(new[]{third,first,second});
        var anchors=new[]{first,second,third}.Select(c=>PhysicalCorpseStacks.PosePosition(body,c,Size)).ToArray();
        Assert.That(anchors.Distinct().Count(),Is.EqualTo(3));
        Assert.That(anchors.All(p=>VoxelAddress.FromPosition(p,Size)==VoxelAddress.FromPosition(first.Position,Size)),Is.True);
        Assert.That(first.Position,Is.EqualTo(At(-1)));
        Assert.That(SpatialCoordinateMath.RelativeTo(anchors[2],anchors[0],Size).Z,Is.GreaterThan(0));
        body.DeadMonsters.Reverse();
        Assert.That(PhysicalCorpseStacks.PosePosition(body,second,Size),Is.EqualTo(anchors[1]));
    }

    [Test]
    public void StaleSavedStackHeightDoesNotBlockSingleCorpse()
    {
        var body=new CelestialBodyState();var a=Corpse(0);
        a.DeathState!.StackHeight=3;body.DeadMonsters.Add(a);
        var world=new WorldVolumeQueries(Size,p=>new UniformSegmentVolume(p,Size,SegmentTileKind.Open));
        var collision=new PhysicalActorCollision(new TerrainMotionSolver(world),()=>body);
        Assert.That(collision.IsBlocked(a.Position,.35f),Is.False);
        Assert.That(PhysicalCorpseStacks.BlockingCells(body,Size),Is.Empty);
    }
}
