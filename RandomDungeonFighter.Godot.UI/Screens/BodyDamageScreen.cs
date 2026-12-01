using Godot;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public sealed record AnatomyPreviewBinding(Control Root,Action<BodyPartComponent?> Select,Action Reset,Action<bool> ShowEquipment);

/// <summary>Paused anatomy inspection. Every selection refers to an existing component instance.</summary>
public sealed class BodyDamageScreen
{
    private readonly Character _character;
    private readonly VBoxContainer _parts = GameControls.Stack(6);
    private AnatomyPreviewBinding? _externalPreview,_organPreview;
    private readonly Func<bool,Action<BodyPartComponent>,AnatomyPreviewBinding> _createPreview;
    private readonly VBoxContainer _details = GameControls.Stack(9);
    private readonly List<(Button Button, BodyPartComponent Part)> _buttons = new();
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private BodyPartComponent? _selected;
    public Control Root { get; }

    public BodyDamageScreen(Character character, Action back,
        Func<bool,Action<BodyPartComponent>,AnatomyPreviewBinding> createPreview)
    {
        _character = character;
        _createPreview=createPreview;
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
        _externalPreview=BuildPreview(middle,false);
        middle.AddChild(GameControls.Text("Green: healthy | Amber: minor | Red: severe | Gold: selected", 13, GameTheme.Muted));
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
        var middle=GameControls.Card(page);
        middle.AddChild(GameControls.Text("Organ inspection",22));
        _organPreview=BuildPreview(middle,true);
        middle.AddChild(GameControls.Text("Illustrative organ positions inside actual recorded body parts.",13,GameTheme.Muted));
        var right = GameControls.Card(page);
        right.AddChild(GameControls.Text("Selected organ", 22));
        right.AddChild(GameControls.Scroll(_organDetails));
    }

    private AnatomyPreviewBinding BuildPreview(VBoxContainer panel,bool organs)
    {
        var preview=_createPreview(organs,Select);
        var controls=new HBoxContainer();panel.AddChild(controls);
        controls.AddChild(GameControls.ActionButton("Front view",preview.Reset));
        if(!organs)
        {
            var equipment=new CheckButton{Text="Equipment"};
            equipment.Toggled+=visible=>preview.ShowEquipment(visible);
            controls.AddChild(equipment);
        }
        panel.AddChild(GameControls.Text("Click to select | Drag to rotate | Wheel to zoom",14,GameTheme.Muted));
        preview.Root.SizeFlagsVertical=Control.SizeFlags.ExpandFill;
        panel.AddChild(preview.Root);
        return preview;
    }

    private Button PartButton(BodyPartComponent part)
    {
        var name = AnatomyView.PartName(part);
        var button = GameControls.ActionButton(name + " - " + AnatomyView.Condition(part), () => Select(part));
        button.TooltipText = name + ": " + AnatomyView.Condition(part);
        button.AddThemeColorOverride("font_color", ConditionColor(part));
        _buttons.Add((button, part));
        return button;
    }

    public static Color ConditionColor(BodyPartComponent part)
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
        _externalPreview?.Select(part?.IsOrgan==false?part:null);
        _organPreview?.Select(part?.IsOrgan==true?part:null);
        foreach (var (button, item) in _buttons)
            button.AddThemeColorOverride("font_color", ReferenceEquals(item, part) ? GameTheme.Gold : ConditionColor(item));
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
        panel.AddChild(GameControls.Text(AnatomyView.Condition(part), 20, ConditionColor(part)));
        panel.AddChild(GameControls.Text($"Scratches: {part.ScratchCount}\nCuts: {part.CutCount}\nDeep wounds: {part.DeepWoundCount}\nBruises: {part.BluntCutCount}\nSevere bruises: {part.BluntDeepWoundCount}\nSevered: {(part.IsSevered ? "Yes" : "No")}"));
        panel.AddChild(GameControls.Text($"Bleed rate: {part.ActiveBleedRate:F4} L/s"));
        if (part.IsOrgan)
        {
            var health = new ConditionMeter(part.OrganHealth, 1);
            var bar = GameControls.StatusBar(ConditionColor(part));
            bar.Value = health.Percent;
            panel.AddChild(bar);
        }
        else
        {
            panel.AddChild(GameControls.Text("Tissue composition", 18, GameTheme.Gold));
            panel.AddChild(GameControls.Text(part.Tissues.Count == 0 ? "Not recorded" : string.Join(", ", part.Tissues)));
            panel.AddChild(GameControls.Text("Individual tissue damage is not tracked.", 13, GameTheme.Muted));
            foreach (var organ in _character.BodyParts.Where(p => p.ParentBodyPartId == part.ComponentId.Value))
                panel.AddChild(GameControls.Text($"{AnatomyView.PartName(organ)}: {AnatomyView.Condition(organ)}", 15, ConditionColor(organ)));
        }
    }
}
