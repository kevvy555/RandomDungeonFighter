using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.RunEnd;

[TestFixture]
public sealed class RunEndPolicyTest
{
    [Test]
    public void ArenaRunEndPolicy_victory_shows_overlay_and_persists()
    {
        var policy = new ArenaRunEndPolicy();
        var decision = policy.Resolve(RunEndTrigger.AllMonstersDefeated);

        Assert.Multiple(() =>
        {
            Assert.That(policy.Mode, Is.EqualTo(GameRunMode.Arena));
            Assert.That(decision.InterceptDefaultFlow, Is.True);
            Assert.That(decision.PersistCurrentCharacter, Is.True);
            Assert.That(decision.ShowArenaOverlay, Is.True);
            Assert.That(decision.OutcomeCode, Is.EqualTo("VICTORY"));
        });
    }

    [Test]
    public void CampaignRunEndPolicy_defeat_navigates_to_game_over()
    {
        var policy = new CampaignRunEndPolicy();
        var decision = policy.Resolve(RunEndTrigger.PlayerDefeated);

        Assert.Multiple(() =>
        {
            Assert.That(policy.Mode, Is.EqualTo(GameRunMode.Campaign));
            Assert.That(decision.NavigateToGameOver, Is.True);
            Assert.That(decision.PersistCurrentCharacter, Is.True);
            Assert.That(decision.ShowArenaOverlay, Is.False);
        });
    }

    [Test]
    public void CampaignRunEndPolicy_non_defeat_uses_default_flow()
    {
        var policy = new CampaignRunEndPolicy();
        var decision = policy.Resolve(RunEndTrigger.AllMonstersDefeated);

        Assert.That(decision.InterceptDefaultFlow, Is.False);
        Assert.That(decision.NavigateToGameOver, Is.False);
    }
}
