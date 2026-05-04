using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

/// <summary>
/// Tests for <see cref="DungeonCombatPipeline"/>.
/// Full instantiation requires a definition store and file system assets, so these tests
/// verify observable constants and initial state that have gameplay significance.
/// </summary>
[TestFixture]
public sealed class DungeonCombatPipelineTest
{
    [Test]
    public void Never_cleaned_sentinel_is_negative_one()
    {
        // The sentinel must be -1 so that game-day 0 is always greater,
        // ensuring the very first cleanup pass fires on the first frame.
        Assert.That(DungeonCombatPipeline.NeverCleaned, Is.EqualTo(-1L));
    }

    [Test]
    public void Never_cleaned_sentinel_is_less_than_first_game_day()
    {
        // Confirms the sentinel value triggers cleanup on day 0.
        const long firstGameDay = 0L;
        Assert.That(DungeonCombatPipeline.NeverCleaned, Is.LessThan(firstGameDay));
    }
}
