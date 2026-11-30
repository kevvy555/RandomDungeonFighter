using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.Godot.UI.Navigation;

namespace RandomDungeonFighter.Godot.Tests.Navigation;

public sealed class ScreenRoutesTest
{
    [Test]
    public void RegisteredRouteReceivesCanonicalState()
    {
        var routes = new ScreenRoutes<GameFlowState>();
        routes.Register(GameFlowScreen.DungeonGeneration, state => state);
        var state = new GameFlowState(GameFlowScreen.DungeonGeneration,
            EntityId.New(), GameFlowScreen.MainMenu);

        Assert.That(routes.TryCreate(state, out var result), Is.True);
        Assert.That(result, Is.SameAs(state));
    }

    [Test]
    public void MissingRouteIsExplicitAndDoesNotInventScreen()
    {
        var routes = new ScreenRoutes<GameFlowState>();
        Assert.That(routes.TryCreate(new GameFlowState(GameFlowScreen.Settings), out var result), Is.False);
        Assert.That(result, Is.Null);
    }

    [Test]
    public void CompletenessCheckReportsMissingFactoriesAndAcceptsEveryDeclaredRoute()
    {
        var routes = new ScreenRoutes<GameFlowState>();
        var missing = Assert.Throws<InvalidOperationException>(() => routes.RequireCompleteRegistration());
        Assert.That(missing!.Message, Does.Contain(nameof(GameFlowScreen.GameOver)));
        foreach (var screen in Enum.GetValues<GameFlowScreen>())
            routes.Register(screen, state => state);
        Assert.DoesNotThrow(() => routes.RequireCompleteRegistration());
    }

    [Test]
    public void DuplicateRegistrationIsRejected()
    {
        var routes = new ScreenRoutes<GameFlowState>();
        routes.Register(GameFlowScreen.MainMenu, state => state);
        Assert.Throws<InvalidOperationException>(
            () => routes.Register(GameFlowScreen.MainMenu, state => state));
    }
}
