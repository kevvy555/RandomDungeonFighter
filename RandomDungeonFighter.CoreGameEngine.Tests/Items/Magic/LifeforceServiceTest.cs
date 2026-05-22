using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Magic;

[TestFixture]
public sealed class LifeforceServiceTest
{
    [Test]
    public void Drain_clamps_to_available_and_marks_depleted()
    {
        var creature = new MinimalCreatureStats(EntityId.New())
        {
            LifeforceCurrent = 3,
            LifeforceMax = 10,
        };
        var service = new LifeforceService();

        var result = service.Drain(creature, 10);

        Assert.Multiple(() =>
        {
            Assert.That(result.Drained, Is.EqualTo(3));
            Assert.That(result.Remaining, Is.EqualTo(0));
            Assert.That(result.Depleted, Is.True);
            Assert.That(creature.LifeforceCurrent, Is.EqualTo(0));
        });
    }

    [Test]
    public void Regenerate_respects_max_cap()
    {
        var creature = new MinimalCreatureStats(EntityId.New())
        {
            LifeforceCurrent = 9,
            LifeforceMax = 10,
            LifeforceRegenPerSecond = 2,
        };
        var service = new LifeforceService();

        var result = service.Regenerate(creature, 5);

        Assert.Multiple(() =>
        {
            Assert.That(result.Regenerated, Is.EqualTo(1).Within(1e-6));
            Assert.That(result.Current, Is.EqualTo(10));
            Assert.That(creature.LifeforceCurrent, Is.EqualTo(10));
        });
    }
}
