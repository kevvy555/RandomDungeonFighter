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
