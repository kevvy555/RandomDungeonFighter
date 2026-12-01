using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Live HUD; no gameplay or character state is stored in presentation.</summary>
public sealed class DungeonHud
{
    public Control Root { get; } = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Label _action = GameControls.Text("Left click: swing | Right click: interact", 14, GameTheme.Muted);
    private readonly Label _identity = GameControls.Text("", 20, GameTheme.Gold);
    private readonly Label _context = GameControls.Text("", 14, GameTheme.Muted);
    private readonly Label _location = GameControls.Text("",14,GameTheme.Muted);
    private readonly Label _help = GameControls.Text("W/S move | A/D turn | Q/E strafe",14,GameTheme.Muted);
    private readonly Label _completion=GameControls.Text("",32,GameTheme.Green);
    private readonly Label _objective = GameControls.Text("", 15, GameTheme.Gold);
    private readonly Label _navigation = GameControls.Text("", 14, GameTheme.Muted);
    private readonly Label _health = GameControls.Text("");
    private readonly Label _stamina = GameControls.Text("");
    private readonly Label _blood = GameControls.Text("");
    private readonly Label _lifeforce = GameControls.Text("");
    private readonly Label _essence = GameControls.Text("");
    private readonly Label _carry = GameControls.Text("");
    private readonly Label _attributes = GameControls.Text("", 14);
    private readonly WeaponConditionPanel _weapon = new();
    private readonly IDefinitionStore? _definitions;
    private readonly ProgressBar _lifeforceBar = GameControls.StatusBar(GameTheme.Green);
    private readonly ProgressBar _essenceBar = GameControls.StatusBar(GameTheme.Gold);
    private readonly ProgressBar _carryBar = GameControls.StatusBar(GameTheme.Amber);
    private readonly ProgressBar _healthBar = GameControls.StatusBar(GameTheme.Green);
    private readonly ProgressBar _staminaBar = GameControls.StatusBar(GameTheme.Gold);
    private readonly ProgressBar _bloodBar = GameControls.StatusBar(GameTheme.Red);

    public DungeonHud(Action pause, Action crafting, Action anatomy, Action inventory, IDefinitionStore? definitions = null, Action? browser = null,bool arena=false)
    {
        _definitions = definitions;
        Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(285, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        Root.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide);
        panel.OffsetLeft = 16;
        panel.OffsetTop = 16;
        panel.OffsetRight = 330;
        panel.OffsetBottom = -72;
        var stack = GameControls.Stack(6);
        stack.MouseFilter = Control.MouseFilterEnum.Ignore;
        var scroll = GameControls.Scroll(stack);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        panel.AddChild(scroll);
        foreach (var control in new Control[] { _identity, _context, _location, _help, _health, _healthBar, _stamina,
                     _staminaBar, _blood, _bloodBar, _lifeforce, _lifeforceBar, _essence, _essenceBar,
                     _carry, _carryBar, _attributes, _objective, _navigation, _action })
        {
            control.MouseFilter = Control.MouseFilterEnum.Ignore;
            stack.AddChild(control);
        }

        stack.AddChild(_weapon.Root);

        var completionCenter=new CenterContainer { MouseFilter=Control.MouseFilterEnum.Ignore };
        Root.AddChild(completionCenter);
        completionCenter.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        completionCenter.MouseFilter=Control.MouseFilterEnum.Ignore;
        _completion.MouseFilter=Control.MouseFilterEnum.Ignore;
        _completion.Visible=false;
        completionCenter.AddChild(_completion);

        var actions = new HBoxContainer();
        Root.AddChild(actions);
        actions.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        actions.GrowHorizontal = Control.GrowDirection.Begin;
        actions.GrowVertical = Control.GrowDirection.Begin;
        actions.OffsetRight = -16;
        actions.OffsetBottom = -16;
        actions.MouseFilter = Control.MouseFilterEnum.Ignore;
        if(arena)
        {
            actions.AddChild(GameControls.ActionButton("Quit fight (Esc)",pause));
            return;
        }
        if (browser is not null) actions.AddChild(GameControls.ActionButton("Dungeons", browser));
        actions.AddChild(GameControls.ActionButton("Inventory (I)", inventory));
        actions.AddChild(GameControls.ActionButton("Body & injuries (B)", anatomy));
        actions.AddChild(GameControls.ActionButton("Crafting (O)", crafting));
        actions.AddChild(GameControls.ActionButton("Pause / save (Esc)", pause));
    }

    public void Refresh(Character? character, PhysicalPlayerView view, ItemInstance? weapon, double? speed = null,string? action = null)
    {
        _action.Text = string.IsNullOrEmpty(action)?"Left click: swing | Right click: interact":action;
        _identity.Text = character?.Name ?? "No character";
        var p=view.Position;
        _context.Text=$"{view.Context}\nSegment {p.Segment}\nLocal XYZ: {p.Local.X:F2}, {p.Local.Y:F2}, {p.Local.Z:F2}";
        _help.Text=view.Context switch
        {
            PhysicalMovementContext.Surface=>"W/S move | A/D turn | Q/E strafe\nC camera | First-person mouse look | Tab cursor\nT/F ascend/descend | R/G next/prev entry\n+ / X speed | Wheel zoom",
            PhysicalMovementContext.Space=>"W/S thrust | A/D turn | Q/E strafe\nT/F vertical thrust | + / X speed\nWheel zoom",
            _=>"W/S move | A/D turn | Q/E strafe\nMouse look | C camera | Tab cursor\nT/F climb | Shift run | Space jump\n+ / X speed | Wheel zoom"
        };
        Show(_health, _healthBar, "Health", character?.Health, character?.MaxHealth);
        Show(_stamina, _staminaBar, "Stamina", character?.StaminaCurrent, character?.StaminaMax);
        Show(_blood, _bloodBar, "Blood (L)", character?.Blood.CurrentVolume, character?.Blood.TotalVolume);
        Show(_lifeforce, _lifeforceBar, "Lifeforce", character?.LifeforceCurrent, character?.LifeforceMax);
        Show(_carry, _carryBar, "Carry mass (kg)", character?.CurrentCarryMass, character?.MaxCarryMass);
        _essence.Text = "Essence: " + CharacterConditionView.Attribute(character?.Essence);
        _essenceBar.Value = new ConditionMeter(character?.Essence,
            character is null ? null : Math.Max(1, character.LifeforceMax)).Percent;
        WarnLow(_stamina, _staminaBar, character?.StaminaCurrent, character?.StaminaMax);
        WarnLow(_blood, _bloodBar, character?.Blood.CurrentVolume, character?.Blood.TotalVolume);
        WarnLow(_lifeforce, _lifeforceBar, character?.LifeforceCurrent, character?.LifeforceMax);
        _attributes.Text = WeaponConditionSnapshot.Attributes(character, speed);
        _weapon.Refresh(WeaponConditionSnapshot.Create(character, weapon, _definitions));
    }

    public void RefreshLocation(string status)
    {
        _location.Text=status;
        _location.Visible=status.Length>0;
    }

    public void ShowDungeonCompletion(string message)
    {
        _completion.Text=message;
        _completion.Visible=message.Length>0;
    }

    public void RefreshDungeons(string objective,string navigation)
    {
        _objective.Text=objective;
        _objective.Visible=objective.Length>0;
        _navigation.Text=navigation;
        _navigation.Visible=navigation.Length>0;
    }

    private static void WarnLow(Label label, ProgressBar bar, double? current, double? maximum)
    {
        var meter = new ConditionMeter(current, maximum);
        var low = meter.Available && meter.Percent < 25;
        if (low) label.Text += " - LOW";
        var tone = low ? GameTheme.Red : GameTheme.Ink;
        label.AddThemeColorOverride("font_color", tone);
        bar.TooltipText = low ? "Below 25%" : "";
    }

    private static void Show(Label label, ProgressBar bar, string name, double? value, double? maximum)
    {
        var meter = new ConditionMeter(value, maximum);
        label.Text = meter.Format(name);
        bar.Value = meter.Percent;
    }
}
