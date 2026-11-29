using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Live HUD; no gameplay or character state is stored in presentation.</summary>
public sealed class DungeonHud
{
    public Control Root { get; } = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Label _identity = GameControls.Text("", 20, GameTheme.Gold);
    private readonly Label _context = GameControls.Text("", 14, GameTheme.Muted);
    private readonly Label _health = GameControls.Text("");
    private readonly Label _stamina = GameControls.Text("");
    private readonly Label _blood = GameControls.Text("");
    private readonly ProgressBar _healthBar = GameControls.StatusBar(GameTheme.Green);
    private readonly ProgressBar _staminaBar = GameControls.StatusBar(GameTheme.Gold);
    private readonly ProgressBar _bloodBar = GameControls.StatusBar(GameTheme.Red);

    public DungeonHud(Action pause, Action crafting)
    {
        Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer
        {
            Position = new Vector2(16, 16),
            CustomMinimumSize = new Vector2(285, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        Root.AddChild(panel);
        var stack = GameControls.Stack(6);
        stack.MouseFilter = Control.MouseFilterEnum.Ignore;
        panel.AddChild(stack);
        foreach (var control in new Control[] { _identity, _context, _health, _healthBar, _stamina,
                     _staminaBar, _blood, _bloodBar })
        {
            control.MouseFilter = Control.MouseFilterEnum.Ignore;
            stack.AddChild(control);
        }

        var actions = new HBoxContainer();
        Root.AddChild(actions);
        actions.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        actions.GrowHorizontal = Control.GrowDirection.Begin;
        actions.GrowVertical = Control.GrowDirection.Begin;
        actions.OffsetRight = -16;
        actions.OffsetBottom = -16;
        actions.MouseFilter = Control.MouseFilterEnum.Ignore;
        actions.AddChild(GameControls.ActionButton("Crafting (O)", crafting));
        actions.AddChild(GameControls.ActionButton("Pause / save (Esc)", pause));
    }

    public void Refresh(Character? character, PhysicalPlayerView view)
    {
        _identity.Text = character?.Name ?? "No character";
        _context.Text = view.Context.ToString();
        Show(_health, _healthBar, "Health", character?.Health, character?.MaxHealth);
        Show(_stamina, _staminaBar, "Stamina", character?.StaminaCurrent, character?.StaminaMax);
        Show(_blood, _bloodBar, "Blood (mL)", character?.Blood.CurrentVolume, character?.Blood.TotalVolume);
    }

    private static void Show(Label label, ProgressBar bar, string name, double? value, double? maximum)
    {
        var valid = value is { } current && maximum is { } max && double.IsFinite(current) &&
            double.IsFinite(max) && max > 0;
        label.Text = valid ? $"{name}: {value:F1} / {maximum:F1}" : $"{name}: unavailable";
        bar.Value = valid ? Math.Clamp(value!.Value / maximum!.Value * 100, 0, 100) : 0;
    }
}
