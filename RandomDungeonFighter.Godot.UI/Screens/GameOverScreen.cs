using Godot;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Terminal presentation only. The application owns persistence and navigation.</summary>
public sealed class GameOverScreen
{
    private readonly Label _status;
    private readonly Button _retry, _return;
    public Control Root { get; }

    public GameOverScreen(string? cause, Action retry, Action leave)
    {
        var center = new CenterContainer();
        Root = center;
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = GameControls.Card(center);
        card.AddChild(GameControls.Text("YOU DIED", 36, GameTheme.Red));
        card.AddChild(GameControls.Text("Your journey has ended."));
        if (!string.IsNullOrWhiteSpace(cause)) card.AddChild(GameControls.Text(cause));
        _status = GameControls.Text("Saving character progress...");
        card.AddChild(_status);
        _retry = GameControls.ActionButton("Retry save", retry);
        _return = GameControls.ActionButton("Return to menu", leave);
        card.AddChild(_retry);
        card.AddChild(_return);
        SetSaveState("Saving character progress...", busy: true, saved: false);
    }

    public void SetSaveState(string message, bool busy, bool saved)
    {
        _status.Text = message;
        _retry.Disabled = busy || saved;
        _return.Disabled = busy || !saved;
    }
}
