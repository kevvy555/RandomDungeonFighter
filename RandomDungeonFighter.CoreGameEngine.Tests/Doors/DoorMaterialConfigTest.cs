using RandomDungeonFighter.CoreGameEngine.Doors;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Doors;

[TestFixture]
public sealed class DoorMaterialConfigTest
{
    [Test]
    public void Roll_both_ways_mode_always_enables_two_way_swing()
    {
        var config = DoorLevelConfig.Roll(0, 1, new Random(123), DoorSwingMode.BothWays);

        Assert.That(config.IsTwoWaySwing, Is.True);
    }

    [Test]
    public void Roll_one_way_mode_never_enables_two_way_swing()
    {
        var config = DoorLevelConfig.Roll(0, 1, new Random(123), DoorSwingMode.OneWay);

        Assert.That(config.IsTwoWaySwing, Is.False);
    }
}
