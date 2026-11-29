using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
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
    private readonly Label _lifeforce = GameControls.Text("");
    private readonly Label _essence = GameControls.Text("");
    private readonly Label _carry = GameControls.Text("");
    private readonly Label _attributes = GameControls.Text("", 14);
    private readonly Label _weapon = GameControls.Text("", 14);
    private readonly ProgressBar _lifeforceBar = GameControls.StatusBar(GameTheme.Green);
    private readonly ProgressBar _carryBar = GameControls.StatusBar(GameTheme.Amber);
    private readonly ProgressBar _healthBar = GameControls.StatusBar(GameTheme.Green);
    private readonly ProgressBar _staminaBar = GameControls.StatusBar(GameTheme.Gold);
    private readonly ProgressBar _bloodBar = GameControls.StatusBar(GameTheme.Red);

    public DungeonHud(Action pause, Action crafting, Action anatomy, Action inventory)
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
                     _staminaBar, _blood, _bloodBar, _lifeforce, _lifeforceBar, _essence,
                     _carry, _carryBar, _attributes, _weapon })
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
        actions.AddChild(GameControls.ActionButton("Inventory (I)", inventory));
        actions.AddChild(GameControls.ActionButton("Body & injuries", anatomy));
        actions.AddChild(GameControls.ActionButton("Crafting (O)", crafting));
        actions.AddChild(GameControls.ActionButton("Pause / save (Esc)", pause));
    }

    public void Refresh(Character? character, PhysicalPlayerView view, ItemInstance? weapon)
    {
        _identity.Text = character?.Name ?? "No character";
        _context.Text = view.Context.ToString();
        Show(_health, _healthBar, "Health", character?.Health, character?.MaxHealth);
        Show(_stamina, _staminaBar, "Stamina", character?.StaminaCurrent, character?.StaminaMax);
        Show(_blood, _bloodBar, "Blood (L)", character?.Blood.CurrentVolume, character?.Blood.TotalVolume);
        Show(_lifeforce, _lifeforceBar, "Lifeforce", character?.LifeforceCurrent, character?.LifeforceMax);
        Show(_carry, _carryBar, "Carry mass (kg)", character?.CurrentCarryMass, character?.MaxCarryMass);
        _essence.Text = "Essence: " + CharacterConditionView.Attribute(character?.Essence);
        _attributes.Text = $"STR {CharacterConditionView.Attribute(character?.Strength)} | DEX {CharacterConditionView.Attribute(character?.Dexterity)}\nINT {CharacterConditionView.Attribute(character?.Intelligence)}";
        _weapon.Text = CharacterConditionView.Weapon(character, weapon);
    }

    private static void Show(Label label, ProgressBar bar, string name, double? value, double? maximum)
    {
        var meter = new ConditionMeter(value, maximum);
        label.Text = meter.Format(name);
        bar.Value = meter.Percent;
    }
}
