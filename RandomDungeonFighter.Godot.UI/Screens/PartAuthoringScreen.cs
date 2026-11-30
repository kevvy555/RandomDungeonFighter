using Godot;
using System.Globalization;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Edits a detached authoring draft and delegates validation/persistence to Core.</summary>
public sealed class PartAuthoringScreen
{
    private readonly PartAuthoringEditor _editor;
    private readonly Action<PartAuthoringDefinition?> _preview;
    private readonly Action<DefinitionId?> _selectionChanged;
    private readonly ItemList _parts=new(){SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly ItemList _anchors=new(){CustomMinimumSize=new Vector2(0,110)};
    private readonly Dictionary<string,LineEdit> _fields=new();
    private readonly Dictionary<string,LineEdit> _anchorFields=new();
    private readonly OptionButton _category=new(),_damage=new(),_kind=new();
    private readonly CheckButton _multiple=new(){Text="Allow multiple children"};
    private readonly Dictionary<MaterialCategory,CheckBox> _materials=new();
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly Button _delete;
    private readonly ConfirmationDialog _confirm=new(){Title="Delete definition?",DialogText="Delete the selected saved part definition?"};
    private readonly PartCategory[] _categories=Enum.GetValues<PartCategory>();
    private readonly WeaponType[] _damageTypes=Enum.GetValues<WeaponType>();
    private readonly AnchorKind[] _kinds=Enum.GetValues<AnchorKind>();
    private IReadOnlyList<PartAuthoringDefinition> _rows=[];
    private PartAuthoringDefinition _draft;
    private bool _creating;
    private int _anchorIndex=-1;
    public Control Root {get;}

    public PartAuthoringScreen(PartAuthoringEditor editor,Control preview,
        Action<PartAuthoringDefinition?> updatePreview,DefinitionId? selected,
        Action<DefinitionId?> selectionChanged,Action back)
    {
        _editor=editor;_preview=updatePreview;_selectionChanged=selectionChanged;
        _draft=editor.NewPart();_creating=true;
        var margin=new MarginContainer();Root=margin;
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})margin.AddThemeConstantOverride("margin_"+side,16);
        var stack=GameControls.Stack();margin.AddChild(stack);
        stack.AddChild(GameControls.Text("Part authoring",32));
        var columns=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        stack.AddChild(columns);
        var left=GameControls.Card(columns);left.CustomMinimumSize=new Vector2(220,0);
        left.AddChild(_parts);
        left.AddChild(GameControls.ActionButton("New part",()=>Load(_editor.NewPart(),true)));
        _delete=GameControls.ActionButton("Delete saved part",()=>_confirm.PopupCentered());
        left.AddChild(_delete);Root.AddChild(_confirm);
        _confirm.Confirmed+=Delete;
        var center=GameControls.Card(columns);
        center.AddChild(preview);
        center.AddChild(GameControls.Text("Left drag: orbit | Middle drag: pan | Wheel: zoom\nRight click: select anchor or place on part surface",14,GameTheme.Muted));
        center.AddChild(GameControls.ActionButton("Update preview",()=>Try(()=>{ReadDraft();Render();})));
        var right=GameControls.Card(columns);right.CustomMinimumSize=new Vector2(380,0);
        var form=GameControls.Stack(5);right.AddChild(GameControls.Scroll(form));
        BuildDefinitionFields(form);BuildAnchorFields(form);
        stack.AddChild(_status);
        var actions=new HBoxContainer();stack.AddChild(actions);
        actions.AddChild(GameControls.ActionButton("Save part",Save));
        actions.AddChild(GameControls.ActionButton("Back (discard unsaved edits)",back));
        _parts.ItemSelected+=i=>{if(i>=0&&i<_rows.Count)Load(_rows[(int)i],false);};
        _anchors.ItemSelected+=i=>{if(i>=0&&i<_draft.Anchors.Count)SelectAnchor((int)i);};
        RefreshList(selected);
    }

    private void BuildDefinitionFields(VBoxContainer form)
    {
        form.AddChild(GameControls.Text("Definition",20,GameTheme.Gold));
        foreach(var key in new[]{"Name","Width","Height","Depth","Contact weight","Thickness"})Field(form,_fields,key);
        AddOptions(form,"Category",_category,_categories);
        AddOptions(form,"Damage type",_damage,_damageTypes);
        form.AddChild(GameControls.Text("Allowed material categories (none = unrestricted)"));
        foreach(var type in Enum.GetValues<MaterialCategory>())
        {
            var check=new CheckBox{Text=type.ToString()};_materials.Add(type,check);form.AddChild(check);
        }
    }

    private void BuildAnchorFields(VBoxContainer form)
    {
        form.AddChild(GameControls.Text("Anchors",20,GameTheme.Gold));form.AddChild(_anchors);
        AddOptions(form,"Anchor kind",_kind,_kinds);
        foreach(var key in new[]{"X (0-1)","Y (0-1)","Z (0-1)","Max children","Snap rotation","Snap radius","Label","Child snap X","Child snap Y","Child snap Z"})
            Field(form,_anchorFields,key);
        form.AddChild(_multiple);
        form.AddChild(GameControls.ActionButton("Add anchor at centre",()=>AddAt(.5,.5,.5)));
        form.AddChild(GameControls.ActionButton("Apply anchor edits",()=>Try(()=>{ReadDraft();ApplyAnchor();Render();})));
        form.AddChild(GameControls.ActionButton("Remove anchor",()=>Try(()=>
        {
            ReadDraft();
            if(_anchorIndex<0)return;
            _draft=_draft with{Anchors=_draft.Anchors.Where((_,i)=>i!=_anchorIndex).ToArray()};
            _anchorIndex=-1;Render();
        })));
    }

    private static void Field(VBoxContainer form,Dictionary<string,LineEdit> fields,string label)
    {
        form.AddChild(GameControls.Text(label,14));var input=new LineEdit();fields.Add(label,input);form.AddChild(input);
    }
    private static void AddOptions<T>(VBoxContainer form,string label,OptionButton options,T[] values)
    {
        form.AddChild(GameControls.Text(label,14));
        foreach(var value in values)options.AddItem(value is null?"":value.ToString()??"");
        form.AddChild(options);
    }

    private void RefreshList(DefinitionId? selected)
    {
        _rows=_editor.Parts.OrderBy(p=>p.DisplayName).ToArray();_parts.Clear();
        foreach(var p in _rows)_parts.AddItem(p.DisplayName);
        var index=selected.HasValue?_rows.ToList().FindIndex(p=>p.Id==selected.Value):-1;
        if(index<0&&_rows.Count>0)index=0;
        if(index<0){Load(_editor.NewPart(),true);return;}
        _parts.Select(index);Load(_rows[index],false);
    }
    private void Load(PartAuthoringDefinition part,bool creating)
    {
        _draft=part with{Anchors=part.Anchors.ToArray()};_creating=creating;_anchorIndex=-1;
        _fields["Name"].Text=part.DisplayName;
        Set(_fields,"Width",part.DefaultWidth);Set(_fields,"Height",part.DefaultHeight);Set(_fields,"Depth",part.DefaultDepth);
        Set(_fields,"Contact weight",part.ContactWeight);Set(_fields,"Thickness",part.Thickness);
        _category.Select(Array.IndexOf(_categories,part.Category));_damage.Select(Array.IndexOf(_damageTypes,part.CombatDamageType));
        foreach(var (type,check) in _materials)check.ButtonPressed=part.AllowedMaterialCategories?.Contains(type)==true;
        _delete.Disabled=creating;_status.Text=creating?"New unsaved definition":part.Id.Value;
        if(creating)_parts.DeselectAll();
        Render();
    }
    private void ReadDraft()
    {
        var materials=_materials.Where(x=>x.Value.ButtonPressed).Select(x=>x.Key).ToHashSet();
        var next=_draft with{DisplayName=_fields["Name"].Text.Trim(),Category=_categories[_category.Selected],
            DefaultWidth=Number(_fields,"Width"),DefaultHeight=Number(_fields,"Height"),DefaultDepth=Number(_fields,"Depth"),
            CombatDamageType=_damageTypes[_damage.Selected],ContactWeight=Number(_fields,"Contact weight"),
            Thickness=Number(_fields,"Thickness"),AllowedMaterialCategories=materials.Count==0?null:materials};
        PartAuthoringEditor.Validate(next with{Anchors=[]});_draft=next;
    }
    private void ApplyAnchor()
    {
        if(_anchorIndex<0||_anchorIndex>=_draft.Anchors.Count)return;
        var list=_draft.Anchors.ToArray();
        var count=Number(_anchorFields,"Max children");
        if(count!=Math.Truncate(count)||count<1||count>int.MaxValue)throw new ArgumentException("Max children must be a positive integer.");
        list[_anchorIndex]=list[_anchorIndex] with{Kind=_kinds[_kind.Selected],
            NormalizedX=Number(_anchorFields,"X (0-1)"),NormalizedY=Number(_anchorFields,"Y (0-1)"),
            NormalizedZ=Number(_anchorFields,"Z (0-1)"),AllowsMultipleChildren=_multiple.ButtonPressed,MaxChildren=(int)count,
            SnapRotationDeg=Number(_anchorFields,"Snap rotation"),SnapRadiusLocal=Number(_anchorFields,"Snap radius"),
            Label=string.IsNullOrWhiteSpace(_anchorFields["Label"].Text)?null:_anchorFields["Label"].Text,
            ChildLocalSnapX=Optional("Child snap X"),ChildLocalSnapY=Optional("Child snap Y"),ChildLocalSnapZ=Optional("Child snap Z")};
        var next=_draft with{Anchors=list};PartAuthoringEditor.Validate(next);_draft=next;
    }
    public void AddAt(double x,double y,double z)=>Try(()=>
    {
        ReadDraft();
        var anchor=PartAuthoringEditor.NewAnchor(_draft,_kinds[Math.Max(0,_kind.Selected)],x,y,z);
        _draft=_draft with{Anchors=_draft.Anchors.Append(anchor).ToArray()};
        _anchorIndex=_draft.Anchors.Count-1;Render();
    });
    public void SelectAnchor(int index)
    {
        if(index<0||index>=_draft.Anchors.Count)return;
        _anchorIndex=index;_anchors.Select(index);
        var a=_draft.Anchors[index];_kind.Select(Array.IndexOf(_kinds,a.Kind));_multiple.ButtonPressed=a.AllowsMultipleChildren;
        Set(_anchorFields,"X (0-1)",a.NormalizedX);Set(_anchorFields,"Y (0-1)",a.NormalizedY);Set(_anchorFields,"Z (0-1)",a.NormalizedZ);
        Set(_anchorFields,"Max children",a.MaxChildren);Set(_anchorFields,"Snap rotation",a.SnapRotationDeg);Set(_anchorFields,"Snap radius",a.SnapRadiusLocal);
        _anchorFields["Label"].Text=a.Label??"";
        Set(_anchorFields,"Child snap X",a.ChildLocalSnapX);Set(_anchorFields,"Child snap Y",a.ChildLocalSnapY);Set(_anchorFields,"Child snap Z",a.ChildLocalSnapZ);
    }
    private void Render()
    {
        _preview(_draft);_anchors.Clear();
        foreach(var a in _draft.Anchors)_anchors.AddItem($"{a.AnchorSlotId}: {a.Kind} ({a.NormalizedX:F2}, {a.NormalizedY:F2}, {a.NormalizedZ:F2})");
        if(_anchorIndex>=0)SelectAnchor(_anchorIndex);
        else{foreach(var field in _anchorFields.Values)field.Text="";_kind.Select(0);_multiple.ButtonPressed=false;}
    }
    private void Save()=>Try(()=>
    {
        ReadDraft();ApplyAnchor();_editor.Save(_draft,_creating);
        _selectionChanged(_draft.Id);RefreshList(_draft.Id);_status.Text="Saved part definition.";
    });
    private void Delete()=>Try(()=>
    {
        if(_creating)return;
        _editor.Delete(_draft.Id);_selectionChanged(null);RefreshList(null);_status.Text="Deleted part definition.";
    });
    private void Try(Action action)
    {
        try{action();}catch(Exception e){GD.PushError(e.ToString());_status.Text=e.Message;}
    }
    private static double Number(Dictionary<string,LineEdit> fields,string key)
        =>double.TryParse(fields[key].Text,NumberStyles.Float,CultureInfo.InvariantCulture,out var value)&&double.IsFinite(value)
            ?value:throw new ArgumentException("Invalid "+key+".");
    private double? Optional(string key)=>string.IsNullOrWhiteSpace(_anchorFields[key].Text)?null:Number(_anchorFields,key);
    private static void Set(Dictionary<string,LineEdit> fields,string key,double? value)
        =>fields[key].Text=value?.ToString("G",CultureInfo.InvariantCulture)??"";
}
