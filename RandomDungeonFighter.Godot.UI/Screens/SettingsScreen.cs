using Godot;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public sealed class SettingsScreen
{
    private readonly GameSettings _original;
    private readonly Func<GameSettings, Task> _save;
    private readonly Action<GameSettings> _applied;
    private SettingsDraft _draft;
    private readonly Label _status = GameControls.Text("", 15, GameTheme.Muted);
    private readonly Button _apply, _back;
    private readonly VBoxContainer _fields = GameControls.Stack(12);
    private Task? _pending;
    private GameSettings? _submitted;
    public Control Root { get; }

    public SettingsScreen(GameSettings settings, Vector2I windowSize,
        Func<GameSettings, Task> save, Action<GameSettings> applied, Action back)
    {
        _original = settings;
        _save = save;
        _applied = applied;
        _draft = SettingsDraft.From(settings, windowSize.X, windowSize.Y);
        var margin = new MarginContainer();
        Root = margin;
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 24);
        var stack = GameControls.Stack();
        margin.AddChild(stack);
        stack.AddChild(GameControls.Text("Settings", 32));
        stack.AddChild(GameControls.Scroll(_fields));
        _fields.AddChild(GameControls.Text("Audio", 22, GameTheme.Gold));
        Volume("Master volume", _draft.Master, v => _draft = _draft with { Master = v });
        Volume("Music volume", _draft.Music, v => _draft = _draft with { Music = v });
        Volume("Effects volume", _draft.Effects, v => _draft = _draft with { Effects = v });
        Toggle("Mute audio", _draft.Muted, v => _draft = _draft with { Muted = v });
        _fields.AddChild(new HSeparator());
        _fields.AddChild(GameControls.Text("Graphics", 22, GameTheme.Gold));
        Toggle("Fullscreen", _draft.Fullscreen, v => _draft = _draft with { Fullscreen = v });
        Toggle("V-Sync", _draft.VSync, v => _draft = _draft with { VSync = v });
        Resolution();
        _fields.AddChild(new HSeparator());
        _fields.AddChild(GameControls.Text("Gameplay", 22, GameTheme.Gold));
        _fields.AddChild(GameControls.Text("Difficulty: Normal (not implemented in the original game)", 15, GameTheme.Muted));
        _fields.AddChild(GameControls.Text("Show tooltips: original setting had no gameplay effect", 15, GameTheme.Muted));
        stack.AddChild(_status);
        var actions = new HBoxContainer();
        stack.AddChild(actions);
        _apply = GameControls.ActionButton("Save & apply", BeginSave);
        _back = GameControls.ActionButton("Cancel / back", back);
        actions.AddChild(_apply);
        actions.AddChild(_back);
        var timer = new global::Godot.Timer { Autostart = true, WaitTime = .05 };
        Root.AddChild(timer);
        timer.Timeout += Poll;
    }

    private void Volume(string name, float initial, Action<float> update)
    {
        var row = new HBoxContainer();
        _fields.AddChild(row);
        row.AddChild(GameControls.Text(name));
        var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = .05,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Value = Math.Clamp(initial, 0, 1) };
        row.AddChild(slider);
        var value = GameControls.Text($"{slider.Value:P0}");
        row.AddChild(value);
        slider.ValueChanged += v => { update((float)v); value.Text = $"{v:P0}"; };
    }

    private void Toggle(string name, bool initial, Action<bool> update)
    {
        var check = new CheckBox { Text = name, ButtonPressed = initial };
        _fields.AddChild(check);
        check.Toggled += value => update(value);
    }

    private void Resolution()
    {
        _fields.AddChild(GameControls.Text("Windowed resolution"));
        var sizes = new List<(int W, int H)> { (1280,720), (1366,768), (1440,900),
            (1600,900), (1920,1080), (2560,1440), (3840,2160) };
        var current = (_draft.Width, _draft.Height);
        if (!sizes.Contains(current)) sizes.Add(current);
        var select = new OptionButton();
        foreach (var size in sizes) select.AddItem($"{size.W} x {size.H}");
        select.Select(sizes.IndexOf(current));
        select.ItemSelected += index =>
        {
            var size = sizes[(int)index];
            _draft = _draft with { Width = size.W, Height = size.H };
        };
        _fields.AddChild(select);
        _fields.AddChild(GameControls.Text("Fullscreen uses the current monitor resolution.", 14, GameTheme.Muted));
    }

    private void BeginSave()
    {
        if (_pending is not null) return;
        try
        {
            _submitted = _draft.Apply(_original);
            _pending = _save(_submitted);
            _status.Text = "Saving settings...";
            _fields.Hide();
            _apply.Disabled = _back.Disabled = true;
        }
        catch (Exception error) { _status.Text = error.Message; GD.PushError(error.ToString()); }
    }

    private void Poll()
    {
        if (_pending is not { IsCompleted: true } task) return;
        _pending = null;
        _fields.Show();
        _apply.Disabled = _back.Disabled = false;
        if (task.IsCompletedSuccessfully && _submitted is { } settings)
        {
            try
            {
                _applied(settings);
                _status.Text = "Settings saved.";
                _back.Text = "Back";
            }
            catch (Exception error)
            {
                GD.PushError(error.ToString());
                _status.Text = "Settings saved, but applying them failed: " + error.Message;
            }
            return;
        }
        var saveError = task.Exception?.GetBaseException();
        _status.Text = saveError?.Message ?? "Settings save cancelled.";
        GD.PushError(saveError?.ToString() ?? _status.Text);
    }
}
