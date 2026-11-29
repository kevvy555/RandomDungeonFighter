using Godot;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Paused anatomy inspection. Every selection refers to an existing component instance.</summary>
public sealed class BodyDamageScreen
{
    private readonly Character _character;
    private readonly VBoxContainer _parts = GameControls.Stack(6);
    private readonly VBoxContainer _diagram = GameControls.Stack(8);
    private readonly VBoxContainer _details = GameControls.Stack(9);
    private readonly List<(Button Button, BodyPartComponent Part)> _buttons = new();
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private BodyPartComponent? _selected;
    public Control Root { get; }

    public BodyDamageScreen(Character character, Action back)
    {
        _character = character;
        var margin = new MarginContainer();
        Root = margin;
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 24);
        var stack = GameControls.Stack();
        margin.AddChild(stack);
        var header = new HBoxContainer();
        stack.AddChild(header);
        var title = GameControls.Stack(3);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(title);
        title.AddChild(GameControls.Text("CHARACTER / BODY & INJURIES", 14, GameTheme.Gold));
        title.AddChild(GameControls.Text(character.Name, 32));
        title.AddChild(GameControls.Text($"{character.Race} {character.Class}", 16, GameTheme.Muted));
        var blood = GameControls.Stack(5);
        blood.CustomMinimumSize = new Vector2(250, 0);
        header.AddChild(blood);
        var meter = new ConditionMeter(character.Blood.CurrentVolume, character.Blood.TotalVolume);
        blood.AddChild(GameControls.Text(meter.Format("Blood (L)", 2)));
        var bar = GameControls.StatusBar(GameTheme.Red);
        bar.Value = meter.Percent;
        blood.AddChild(bar);
        blood.AddChild(GameControls.Text($"Bleeding: {character.TotalBleedRate:F4} L/s", 15, GameTheme.Amber));
        stack.AddChild(_tabs);
        var external = new HBoxContainer { Name = "External" };
        var organs = new HBoxContainer { Name = "Organs" };
        _tabs.AddChild(external);
        _tabs.AddChild(organs);
        BuildExternal(external);
        BuildOrgans(organs);
        _tabs.TabChanged += _ => SelectFirstVisible();
        stack.AddChild(GameControls.ActionButton("Back to game", back));
        SelectFirstVisible();
    }

    private void BuildExternal(HBoxContainer page)
    {
        var left = GameControls.Card(page);
        left.CustomMinimumSize = new Vector2(250, 0);
        left.AddChild(GameControls.Text("Body parts", 22));
        left.AddChild(GameControls.Scroll(_parts));
        foreach (var part in _character.BodyParts.Where(p => !p.IsOrgan))
            _parts.AddChild(PartButton(part));
        if (_parts.GetChildCount() == 0)
            _parts.AddChild(GameControls.Text("No external anatomy recorded.", 15, GameTheme.Muted));
        var middle = GameControls.Card(page);
        middle.AddChild(GameControls.Text("Anatomy", 22));
        middle.AddChild(GameControls.Text("Front view: character left is on your right.", 14, GameTheme.Muted));
        middle.AddChild(GameControls.Scroll(_diagram));
        BuildSchematic();
        middle.AddChild(GameControls.Text("Green: healthy | Amber: minor | Red: severe", 13, GameTheme.Muted));
        var right = GameControls.Card(page);
        right.CustomMinimumSize = new Vector2(270, 0);
        right.AddChild(GameControls.Text("Selected body part", 22));
        right.AddChild(GameControls.Scroll(_details));
    }

    private readonly VBoxContainer _organDetails = GameControls.Stack();
    private void BuildOrgans(HBoxContainer page)
    {
        var left = GameControls.Card(page);
        left.AddChild(GameControls.Text("Internal organs", 22));
        var list = GameControls.Stack();
        left.AddChild(GameControls.Scroll(list));
        var organs = _character.BodyParts.Where(p => p.IsOrgan).ToArray();
        foreach (var group in organs.GroupBy(p => p.ParentBodyPartId))
        {
            var parent = _character.BodyParts.FirstOrDefault(p => p.ComponentId.Value == group.Key);
            list.AddChild(GameControls.Text(parent is null ? "Container unavailable" : AnatomyView.PartName(parent), 16, GameTheme.Gold));
            foreach (var part in group)
                list.AddChild(PartButton(part));
        }
        if (organs.Length == 0)
            list.AddChild(GameControls.Text("No internal organs recorded.", 15, GameTheme.Muted));
        var right = GameControls.Card(page);
        right.AddChild(GameControls.Text("Selected organ", 22));
        right.AddChild(GameControls.Scroll(_organDetails));
    }

    private void BuildSchematic()
    {
        SlotRow(null, BodyPartType.Head, null);
        SlotRow(BodyPartType.Shoulder, BodyPartType.Torso, BodyPartType.Shoulder);
        SlotRow(BodyPartType.UpperArm, null, BodyPartType.UpperArm);
        SlotRow(BodyPartType.LowerArm, null, BodyPartType.LowerArm);
        SlotRow(BodyPartType.Hand, null, BodyPartType.Hand);
        SlotRow(BodyPartType.UpperLeg, null, BodyPartType.UpperLeg);
        SlotRow(BodyPartType.LowerLeg, null, BodyPartType.LowerLeg);
        SlotRow(BodyPartType.Foot, null, BodyPartType.Foot);
        if (_character.BodyParts.Any(p => !p.IsOrgan && AnatomyView.IsBilateral(p.PartType) && !p.HasKnownSideIndex))
            _diagram.AddChild(GameControls.Text("Older save: some sides are unknown. Inspect those parts in the list.", 14, GameTheme.Amber));
    }

    private void SlotRow(BodyPartType? right, BodyPartType? center, BodyPartType? left)
    {
        var row = new HBoxContainer();
        _diagram.AddChild(row);
        Slot(row, right, 1);
        Slot(row, center, null);
        Slot(row, left, 0);
    }

    private void Slot(HBoxContainer row, BodyPartType? type, int? side)
    {
        Control cell;
        if (!type.HasValue) cell = new Control();
        else if (AnatomyView.FindSlot(_character.BodyParts, type.Value, side) is { } part)
            cell = PartButton(part, compact: true);
        else
            cell = new Button { Text = type.Value + "\nNot identified", Disabled = true,
                TooltipText = "No unique recorded component for this slot." };
        cell.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        cell.CustomMinimumSize = new Vector2(0, 38);
        row.AddChild(cell);
    }

    private Button PartButton(BodyPartComponent part, bool compact = false)
    {
        var name = AnatomyView.PartName(part);
        var button = GameControls.ActionButton(compact ? name : name + " - " + AnatomyView.Condition(part), () => Select(part));
        button.TooltipText = name + ": " + AnatomyView.Condition(part);
        button.AddThemeColorOverride("font_color", Tone(part));
        _buttons.Add((button, part));
        return button;
    }

    private static Color Tone(BodyPartComponent part)
    {
        if (part.IsSevered || part.CurrentWound == WoundSeverity.DeepWound ||
            (part.OrganHealth is { } health && health <= 0)) return GameTheme.Red;
        if (part.IsOrgan && (!part.OrganHealth.HasValue || !float.IsFinite(part.OrganHealth.Value))) return GameTheme.Muted;
        return part.CurrentWound != WoundSeverity.None || (part.OrganHealth is { } h && h < 1)
            ? GameTheme.Amber : GameTheme.Green;
    }

    private void SelectFirstVisible()
    {
        var organs = _tabs.CurrentTab == 1;
        Select(_selected is { } selected && selected.IsOrgan == organs ? selected
            : _character.BodyParts.FirstOrDefault(p => p.IsOrgan == organs));
    }

    private void Select(BodyPartComponent? part)
    {
        _selected = part;
        foreach (var (button, item) in _buttons)
            button.AddThemeColorOverride("font_color", ReferenceEquals(item, part) ? GameTheme.Gold : Tone(item));
        var panel = _tabs.CurrentTab == 1 ? _organDetails : _details;
        foreach (var child in panel.GetChildren())
        {
            panel.RemoveChild(child);
            child.QueueFree();
        }
        if (part is null)
        {
            panel.AddChild(GameControls.Text("No component selected.", 16, GameTheme.Muted));
            return;
        }
        panel.AddChild(GameControls.Text(AnatomyView.PartName(part), 24, GameTheme.Gold));
        panel.AddChild(GameControls.Text(AnatomyView.Condition(part), 20, Tone(part)));
        panel.AddChild(GameControls.Text($"Scratches: {part.ScratchCount}\nCuts: {part.CutCount}\nDeep wounds: {part.DeepWoundCount}\nBruises: {part.BluntCutCount}\nSevere bruises: {part.BluntDeepWoundCount}\nSevered: {(part.IsSevered ? "Yes" : "No")}"));
        panel.AddChild(GameControls.Text($"Bleed rate: {part.ActiveBleedRate:F4} L/s"));
        if (part.IsOrgan)
        {
            var health = new ConditionMeter(part.OrganHealth, 1);
            var bar = GameControls.StatusBar(Tone(part));
            bar.Value = health.Percent;
            panel.AddChild(bar);
        }
        else
        {
            panel.AddChild(GameControls.Text("Tissue composition", 18, GameTheme.Gold));
            panel.AddChild(GameControls.Text(part.Tissues.Count == 0 ? "Not recorded" : string.Join(", ", part.Tissues)));
            panel.AddChild(GameControls.Text("Individual tissue damage is not tracked.", 13, GameTheme.Muted));
            foreach (var organ in _character.BodyParts.Where(p => p.ParentBodyPartId == part.ComponentId.Value))
                panel.AddChild(GameControls.Text($"{AnatomyView.PartName(organ)}: {AnatomyView.Condition(organ)}", 15, Tone(organ)));
        }
    }
}
