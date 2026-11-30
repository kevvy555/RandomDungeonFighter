using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class SessionConfigTest
{
    [TestCase(false)]
    [TestCase(true)]
    public void PhysicalEntryChoiceSurvivesSessionConfigurationTransport(bool startInDungeon)
    {
        var config = new SessionConfig(16, 42, 6)
            { UseConnectedPhysicalStairs = true, StartInPhysicalDungeon = startInDungeon };
        var restored = SessionConfigSerializer.FromJson(SessionConfigSerializer.ToJson(config));
        Assert.That(restored, Is.EqualTo(config));
    }

    [TestCase(1,1,2,2)]
    [TestCase(1,3,2,3)]
    [TestCase(4,6,4,6)]
    public void OnlyPhysicalLevelSpacingRequiresSolidInterveningVoxel(int min,int max,int expectedMin,int expectedMax)
    {
        var legacy=new SessionConfig(16,42,6,MinLevelSpacing:min,MaxLevelSpacing:max);
        Assert.That(legacy.WithPhysicalLevelSpacing(),Is.SameAs(legacy));
        var physical=(legacy with {UseConnectedPhysicalStairs=true}).WithPhysicalLevelSpacing();
        Assert.That(physical.MinLevelSpacing,Is.EqualTo(expectedMin));
        Assert.That(physical.MaxLevelSpacing,Is.EqualTo(expectedMax));
        Assert.That(physical.WithPhysicalLevelSpacing(),Is.EqualTo(physical));
    }
}
