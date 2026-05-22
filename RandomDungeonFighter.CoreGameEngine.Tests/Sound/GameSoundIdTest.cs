using RandomDungeonFighter.CoreGameEngine.Sound;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Sound;

[TestFixture]
public sealed class GameSoundIdTest
{
    [Test]
    public void Enum_defines_at_least_one_sound_id()
    {
        var values = Enum.GetValues<GameSoundId>();
        Assert.That(values.Length, Is.GreaterThan(0));
    }
}
