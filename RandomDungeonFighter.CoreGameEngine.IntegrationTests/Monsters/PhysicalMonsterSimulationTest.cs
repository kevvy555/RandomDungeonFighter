using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalMonsterSimulationTest
{
    [TestCase(50,SimulationTier.Full)]
    [TestCase(51,SimulationTier.Reduced)]
    [TestCase(80,SimulationTier.Reduced)]
    [TestCase(81,SimulationTier.Dormant)]
    public void OriginalTierThresholdsAndActivationAreRetained(int distance,SimulationTier expected)
    {
        var m=new MonsterInstance{IsActive=true};
        m.SetPhysicalLocation(VoxelAddress.FromAbsolute(0,0,2,8).Center,1,3,8);
        var player=VoxelAddress.FromAbsolute(distance,0,2,8).Center;
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,3,1),Is.EqualTo(expected));
        m.EverActivated=true;
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,3,1),Is.EqualTo(SimulationTier.Full));
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,4,1),Is.EqualTo(SimulationTier.Dormant));
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,3,0),Is.EqualTo(SimulationTier.Dormant));
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,VoxelAddress.FromAbsolute(distance,0,3,8).Center,8,null,null),Is.EqualTo(SimulationTier.Dormant));
        m.IsActive=false;
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,3,1),Is.EqualTo(SimulationTier.Dormant));
    }
}
