namespace RandomDungeonFighter.Desktop.Screens;

public sealed class ScreenManager
{
    public IScreen? Current { get; private set; }

    public void Set(IScreen screen) => Current = screen;
}
