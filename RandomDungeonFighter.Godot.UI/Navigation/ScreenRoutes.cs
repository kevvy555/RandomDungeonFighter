using RandomDungeonFighter.CoreGameEngine.Gameplay;

namespace RandomDungeonFighter.Godot.UI.Navigation;

/// <summary>Presentation factory registry. Core's GameFlowState remains the navigation authority.</summary>
public sealed class ScreenRoutes<TScreen> where TScreen : class
{
    private readonly Dictionary<GameFlowScreen, Func<GameFlowState, TScreen>> _factories = new();

    public void Register(GameFlowScreen screen, Func<GameFlowState, TScreen> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (!_factories.TryAdd(screen, factory))
            throw new InvalidOperationException($"Screen {screen} already has a registered factory.");
    }

    /// <summary>Validate the production registration before publishing the first screen.</summary>
    public void RequireCompleteRegistration()
    {
        var missing = Enum.GetValues<GameFlowScreen>().Where(screen => !_factories.ContainsKey(screen)).ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException("Missing screen factories: " + string.Join(", ", missing));
    }

    public bool TryCreate(GameFlowState state, out TScreen? screen)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!_factories.TryGetValue(state.Screen, out var factory))
        {
            screen = null;
            return false;
        }

        screen = factory(state) ?? throw new InvalidOperationException(
            $"Screen {state.Screen} factory returned null.");
        return true;
    }
}
