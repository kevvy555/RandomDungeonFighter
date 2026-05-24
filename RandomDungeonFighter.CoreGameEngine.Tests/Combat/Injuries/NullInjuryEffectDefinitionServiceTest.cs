using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat.Injuries;

[TestFixture]
public sealed class NullInjuryEffectDefinitionServiceTest
{
    [Test]
    public void GetDefinition_always_returns_null()
    {
        var sut = new NullInjuryEffectDefinitionService();

        Assert.That(sut.GetDefinition("human"), Is.Null);
        Assert.That(sut.GetDefinition(""), Is.Null);
    }
}
