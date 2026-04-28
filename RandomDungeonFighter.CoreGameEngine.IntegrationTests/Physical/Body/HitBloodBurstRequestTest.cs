using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Body;

[TestFixture]
public class HitBloodBurstRequestTest
{
    [Test]
    public void Request_stores_all_fields()
    {
        var request = new HitBloodBurstRequest(10f, 20f, 1, 0, 0.25, WoundSeverity.Cut, 0xFF0000FF);

        Assert.That(request.WorldX, Is.EqualTo(10f));
        Assert.That(request.WorldY, Is.EqualTo(20f));
        Assert.That(request.DepthLevel, Is.EqualTo(1));
        Assert.That(request.DungeonIndex, Is.EqualTo(0));
        Assert.That(request.DamageRatio, Is.EqualTo(0.25));
        Assert.That(request.WoundType, Is.EqualTo(WoundSeverity.Cut));
        Assert.That(request.BloodColorPacked, Is.EqualTo(0xFF0000FF));
    }

    [Test]
    public void Request_is_value_equal_by_content()
    {
        var a = new HitBloodBurstRequest(5f, 10f, 0, 0, 0.1, WoundSeverity.Scratch, 0x00FF00FF);
        var b = new HitBloodBurstRequest(5f, 10f, 0, 0, 0.1, WoundSeverity.Scratch, 0x00FF00FF);

        Assert.That(a, Is.EqualTo(b));
    }
}
