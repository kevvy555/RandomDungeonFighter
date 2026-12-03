using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class CreatureTopologyTest
{
    [Test]
    public void PresetsSeparateStructuralIdentityFromSpecies()
    {
        foreach(var p in CreaturePresets.Available)p.Topology.Validate();
        Assert.That(CreaturePresets.Available.Select(p=>p.Id).Distinct().Count(),Is.EqualTo(CreaturePresets.Available.Count));
        Assert.That(CreaturePresets.Get("giant-spider").Topology.WalkingLegCount,Is.EqualTo(8));
        Assert.That(CreaturePresets.Get("cave-spider").Topology.EyeCount,Is.Zero);
        Assert.That(CreaturePresets.Get("long-legged-spider").Topology,Is.EqualTo(CreatureTopology.Arachnid));
        Assert.That(CreatureTopology.Humanoid.WalkingLegCount,Is.EqualTo(2));
    }

    [Test]
    public void StructuralLimitsRejectUnsupportedPlansAndInvalidCounts()
    {
        var spider=CreatureTopology.Arachnid;
        Assert.DoesNotThrow(()=>(spider with {LegPairs=8,EyeCount=0,Pedipalps=false}).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(()=>(spider with {LegPairs=9}).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(()=>(spider with {EyeCount=3}).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(()=>(spider with {Plan=BodyPlan.Quadruped}).Validate());
        Assert.Throws<ArgumentException>(()=>(CreatureTopology.Humanoid with {LegPairs=2}).Validate());
    }
}
