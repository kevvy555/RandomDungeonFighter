using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.RunEnd;

public sealed class RunEndPolicyResolverTest
{
    [Test]
    public void Resolve_ReturnsArenaPolicy_ForArenaMode()
    {
        var resolver = new RunEndPolicyResolver();

        var policy = resolver.Resolve(GameRunMode.Arena);
        var decision = policy.Resolve(RunEndTrigger.PlayerDefeated);

        Assert.That(policy.Mode, Is.EqualTo(GameRunMode.Arena));
        Assert.That(decision.InterceptDefaultFlow, Is.True);
        Assert.That(decision.ShowArenaOverlay, Is.True);
        Assert.That(decision.OutcomeCode, Is.EqualTo("DEFEAT"));
    }

    [Test]
    public void Resolve_ReturnsCampaignPolicy_ForCampaignMode()
    {
        var resolver = new RunEndPolicyResolver();

        var policy = resolver.Resolve(GameRunMode.Campaign);
        var decision = policy.Resolve(RunEndTrigger.PlayerDefeated);

        Assert.That(policy.Mode, Is.EqualTo(GameRunMode.Campaign));
        Assert.That(decision.InterceptDefaultFlow, Is.True);
        Assert.That(decision.NavigateToGameOver, Is.True);
        Assert.That(decision.ShowArenaOverlay, Is.False);
    }
}