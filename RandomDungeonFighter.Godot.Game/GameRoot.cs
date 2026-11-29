using Godot;
using RandomDungeonFighter.Godot.Game.Application;

namespace RandomDungeonFighter.Godot.Game;

public partial class GameRoot : Node
{
    private readonly CancellationTokenSource _lifetime = new();
    private GameServices? _services;
    private SceneHost? _scenes;
    private Task? _startup;
    private Task? _shutdown;
    private bool _initialized;

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        _scenes = new SceneHost(GetNode<Node3D>("World"), GetNode<Control>("Interface/Screen"));
        ShowStatus("Loading game data...");
        try
        {
            _services = GameServices.CreateDesktop();
            _startup = _services.InitializeAsync(_lifetime.Token);
        }
        catch (Exception error)
        {
            ReportFailure("Startup failed", error);
        }
    }

    public override void _Process(double delta)
    {
        if (_startup is { IsCompleted: true } startup)
        {
            _startup = null;
            if (startup.IsCompletedSuccessfully)
            {
                _initialized = true;
                ShowStatus("Game services initialized");
            }
            else if (startup.Exception is { } error)
                ReportFailure("Startup failed", error.GetBaseException());
        }

        if (_shutdown is not { IsCompleted: true } shutdown)
            return;

        _shutdown = null;
        if (shutdown.IsCompletedSuccessfully)
            GetTree().Quit();
        else
            ReportFailure("Unable to save settings. Close again to retry.",
                shutdown.Exception?.GetBaseException() ?? new OperationCanceledException());
    }

    public override void _Notification(int what)
    {
        if (what != NotificationWMCloseRequest || _shutdown is not null)
            return;

        if (!_initialized || _services is null)
        {
            _lifetime.Cancel();
            GetTree().Quit();
            return;
        }

        try
        {
            _shutdown = _services.PersistAsync(_lifetime.Token);
        }
        catch (Exception error)
        {
            ReportFailure("Unable to save settings. Close again to retry.", error);
        }
    }

    private void ShowStatus(string message)
    {
        var panel = new CenterContainer();
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        panel.AddChild(new Label { Text = message });
        _scenes?.ShowScreen(panel);
    }

    private void ReportFailure(string message, Exception error)
    {
        GD.PushError($"{message}: {error}");
        ShowStatus(message);
    }

    public override void _ExitTree()
    {
        _lifetime.Cancel();
        _services?.Dispose();
        _lifetime.Dispose();
    }
}
