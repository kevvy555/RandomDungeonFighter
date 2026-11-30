using Godot;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public sealed class SaveGameScreen
{
    public Control Root { get; }
    private readonly Func<Task<SaveResult>> _save;
    private readonly Label _status = GameControls.Text("", 16, GameTheme.Muted);
    private readonly Button _saveButton, _back, _menu;
    private Task<SaveResult>? _pending;

    public SaveGameScreen(Func<Task<SaveResult>> save, Action back, Action menu)
    {
        _save = save;
        var center = new CenterContainer();
        Root = center;
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = GameControls.Card(center);
        card.CustomMinimumSize = new Vector2(380, 0);
        card.AddChild(GameControls.Text("GAME PAUSED", 30, GameTheme.Gold));
        _saveButton = GameControls.ActionButton("Save game", Start);
        _back = GameControls.ActionButton("Back to game", back);
        _menu = GameControls.ActionButton("Main menu", menu);
        card.AddChild(_saveButton);
        card.AddChild(_back);
        card.AddChild(_menu);
        card.AddChild(_status);
        var timer = new global::Godot.Timer { Autostart = true, WaitTime = .05 };
        Root.AddChild(timer);
        timer.Timeout += Poll;
    }

    private void Start()
    {
        if (_pending is not null) return;
        try
        {
            _pending = _save();
            _status.Text = "Saving...";
            SetBusy(true);
        }
        catch (Exception error) { _status.Text = error.Message; GD.PushError(error.ToString()); }
    }

    private void Poll()
    {
        if (_pending is not { IsCompleted: true } task) return;
        _pending = null;
        SetBusy(false);
        if (task.IsCompletedSuccessfully)
            _status.Text = task.Result.Success && task.Result.SessionSaved
                ? "Game saved." : "Save failed: " + string.Join("; ", task.Result.Errors);
        else
        {
            var error = task.Exception?.GetBaseException();
            _status.Text = error?.Message ?? "Save cancelled.";
            GD.PushError(error?.ToString() ?? _status.Text);
        }
    }

    private void SetBusy(bool busy) => _saveButton.Disabled = _back.Disabled = _menu.Disabled = busy;
}
