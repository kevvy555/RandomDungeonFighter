using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Native library over the existing persisted definition service.
/// Selection remains a definition ID, never a copied or fabricated inventory item.</summary>
public sealed class PartLibraryScreen
{
    private readonly StubPartDefinitionService _parts;
    private readonly ItemList _list=new(){SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly VBoxContainer _details=GameControls.Stack(6);
    private readonly OptionButton _category=new();
    private readonly Action<PartAuthoringDefinition?> _preview;
    private readonly Action<DefinitionId?> _selectionChanged;
    private readonly Button _assemble;
    private IReadOnlyList<PartAuthoringDefinition> _rows=[];
    private readonly PartCategory[] _categories=[PartCategory.Structural,PartCategory.Finishing,PartCategory.Augment];
    private DefinitionId? _selectedId;
    private readonly Action<DefinitionId>? _assembly;
    public Control Root {get;}

    public PartLibraryScreen(StubPartDefinitionService parts,Control preview,
        Action<PartAuthoringDefinition?> updatePreview,DefinitionId? selection,
        Action<DefinitionId?> selectionChanged,Action back,Action<DefinitionId>? assembly=null,Action? authoring=null)
    {
        _parts=parts;_preview=updatePreview;_selectionChanged=selectionChanged;_assembly=assembly;
        _selectedId=selection;
        var margin=new MarginContainer();
        Root=margin;
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})
            margin.AddThemeConstantOverride("margin_"+side,24);
        var stack=GameControls.Stack();
        margin.AddChild(stack);
        stack.AddChild(GameControls.Text("Part library",32));
        var columns=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        stack.AddChild(columns);
        var left=GameControls.Card(columns);
        left.CustomMinimumSize=new Vector2(340,0);
        foreach(var category in _categories)_category.AddItem(category.ToString());
        left.AddChild(_category);
        left.AddChild(_list);
        var right=GameControls.Card(columns);
        right.AddChild(preview);
        right.AddChild(GameControls.Text("Drag to rotate | Wheel to zoom",14,GameTheme.Muted));
        right.AddChild(GameControls.Scroll(_details));
        _assemble=GameControls.ActionButton("Use selected part in assembly",()=>
        {
            if(_selectedId is { } id&&_parts.GetPartById(id.Value) is not null)_assembly?.Invoke(id);
        });
        right.AddChild(_assemble);
        if(assembly is null)
            right.AddChild(GameControls.Text("Select a living character to use parts in assembly.",14,GameTheme.Muted));
        if(authoring is not null)stack.AddChild(GameControls.ActionButton("Edit part definitions",authoring));
        stack.AddChild(GameControls.ActionButton("Back to workshop",back));
        _category.ItemSelected+=_=>Rebuild();
        _list.ItemSelected+=i=>
        {
            if(i<0||i>=_rows.Count)return;
            Select(_rows[(int)i]);
        };
        var initial=selection is { } saved?_parts.GetPartById(saved.Value):null;
        _category.Select(initial is null?0:Math.Max(0,Array.IndexOf(_categories,initial.Category)));
        Rebuild();
    }

    private void Rebuild()
    {
        _rows=_parts.GetPartsByCategory(_categories[Math.Max(0,_category.Selected)]);
        _list.Clear();
        foreach(var part in _rows)_list.AddItem(part.DisplayName);
        var selected=_selectedId.HasValue?_rows.ToList().FindIndex(x=>x.Id==_selectedId.Value):-1;
        if(selected<0&&_rows.Count>0)selected=0;
        if(selected>=0){_list.Select(selected);Select(_rows[selected]);}
        else Select(null);
    }

    private void Select(PartAuthoringDefinition? part)
    {
        _selectedId=part?.Id;
        _selectionChanged(_selectedId);
        _preview(part);
        foreach(var child in _details.GetChildren()){_details.RemoveChild(child);child.QueueFree();}
        _assemble.Disabled=part is null||_assembly is null;
        if(part is null)
        {
            _details.AddChild(GameControls.Text("No parts in this category."));
            return;
        }
        _details.AddChild(GameControls.Text(part.DisplayName,24,GameTheme.Gold));
        _details.AddChild(GameControls.Text($"Category: {part.Category}"));
        _details.AddChild(GameControls.Text($"Size: {part.DefaultWidth:G} x {part.DefaultHeight:G} x {part.DefaultDepth:G}"));
        _details.AddChild(GameControls.Text($"Major anchors: {part.Anchors.Count(a=>a.Kind==AnchorKind.Major)} | Augment anchors: {part.Anchors.Count(a=>a.Kind==AnchorKind.Augment)}"));
        _details.AddChild(GameControls.Text($"Damage: {part.CombatDamageType} | Contact weight: {part.ContactWeight:G}"));
        _details.AddChild(GameControls.Text("Allowed materials: "+(part.AllowedMaterialCategories is {Count:>0} allowed
            ?string.Join(", ",allowed.OrderBy(x=>x)):"All")));
        foreach(var anchor in part.Anchors)
            _details.AddChild(GameControls.Text($"{anchor.AnchorSlotId}: {anchor.Kind} ({anchor.NormalizedX:F2}, {anchor.NormalizedY:F2}, {anchor.NormalizedZ:F2})"));
    }
}
