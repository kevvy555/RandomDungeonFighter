using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class SessionConfigSerializerTest
{
    [Test]
    public void RoundTrip_preserves_seed_and_speed()
    {
        var original = new SessionConfig(
            SegmentSizeTiles: 64,
            Seed: 12345,
            PlayerSpeedTilesPerSecond: 4.5f,
            RoomCount: 12);

        var json = SessionConfigSerializer.ToJson(original);
        var restored = SessionConfigSerializer.FromJson(json);

        Assert.That(restored, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(restored!.Seed, Is.EqualTo(12345));
            Assert.That(restored.SegmentSizeTiles, Is.EqualTo(64));
            Assert.That(restored.PlayerSpeedTilesPerSecond, Is.EqualTo(4.5f).Within(1e-6));
            Assert.That(restored.RoomCount, Is.EqualTo(12));
        });
    }

    [Test]
    public void FromJson_is_case_insensitive()
    {
        const string json = """{"seed":99,"segmentSizeTiles":32,"playerSpeedTilesPerSecond":3}""";
        var config = SessionConfigSerializer.FromJson(json);
        Assert.That(config, Is.Not.Null);
        Assert.That(config!.Seed, Is.EqualTo(99));
    }
}
