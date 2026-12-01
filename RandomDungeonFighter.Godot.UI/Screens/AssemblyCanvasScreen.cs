using Godot;
using AssemblyTransform=RandomDungeonFighter.CoreGameEngine.Items.Common.Transform3D;
using System.Globalization;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public sealed class AssemblyCanvasScreen
{
    private readonly PhysicalAssemblyDraft _draft;
    private readonly Character _character;
    private readonly IDefinitionStore _definitions;
    private readonly IDerivedStatsService _derived;
    private readonly IAssemblyAnalysisService _analysis;
    private readonly StubPartDefinitionService _library;
    private readonly Action<ItemInstance,EntityId?,bool,PhysicalSnapCandidate?> _preview;
    private readonly Func<ItemInstance,bool> _store;
    private readonly Func<Task> _persist;
    private readonly Action _back;
    private readonly OptionButton _category=new(),_definition=new(),_material=new(),_snapOptions=new();
    private readonly ItemList _parts=new(){CustomMinimumSize=new Vector2(0,120)};
    private readonly CheckButton _anchors=new(){Text="Show anchors",ButtonPressed=true};
    private readonly LineEdit _name=new(){PlaceholderText="Item name"};
    private readonly Dictionary<string,LineEdit> _transform=new();
    private readonly Label _cost=GameControls.Text("",14),_status=GameControls.Text("",14,GameTheme.Muted);
    private readonly Label _summary=GameControls.Text("",14),_events=GameControls.Text("",14,GameTheme.Muted);
    private IReadOnlyList<PartAuthoringDefinition> _definitionsShown=[];
    private IReadOnlyList<DefinitionId> _materials=[];
    private IReadOnlyList<EntityId> _partIds=[];
    private IReadOnlyList<PhysicalSnapCandidate> _candidates=[];
    private EntityId? _selected;
    private bool _saving;
    private const double SnapDistance=40;
    public Control Root {get;}

    public AssemblyCanvasScreen(PhysicalAssemblyDraft draft,Character character,IDefinitionStore definitions,
        StubPartDefinitionService library,IDerivedStatsService derived,IAssemblyAnalysisService analysis,Control preview,
        Action<ItemInstance,EntityId?,bool,PhysicalSnapCandidate?> updatePreview,
        Func<ItemInstance,bool> store,Func<Task> persist,Action back,DefinitionId? initialPart=null,Action<string,ItemInstance>? saveTemplate=null)
    {
        _draft=draft;_character=character;_definitions=definitions;_library=library;_derived=derived;_analysis=analysis;
        _preview=updatePreview;_store=store;_persist=persist;_back=back;
        var margin=new MarginContainer();Root=margin;margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})margin.AddThemeConstantOverride("margin_"+side,16);
        var stack=GameControls.Stack();margin.AddChild(stack);
        stack.AddChild(GameControls.Text("3D assembly workshop",30));
        var columns=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};stack.AddChild(columns);
        var left=GameControls.Card(columns);left.CustomMinimumSize=new Vector2(290,0);
        var leftForm=GameControls.Stack(6);left.AddChild(GameControls.Scroll(leftForm));
        BuildPicker(leftForm);
        var middle=GameControls.Card(columns);middle.AddChild(preview);
        middle.AddChild(GameControls.Text("Left drag: orbit | Middle drag: pan | Wheel: zoom\nRight click: select physical part | Delete: remove | R/T: rotate Z",14,GameTheme.Muted));
        middle.AddChild(_anchors);_anchors.Toggled+=_=>Render();
        middle.AddChild(_parts);
        var right=GameControls.Card(columns);right.CustomMinimumSize=new Vector2(320,0);
        var rightForm=GameControls.Stack(5);right.AddChild(GameControls.Scroll(rightForm));
        BuildEditor(rightForm);
        stack.AddChild(_status);
        var actions=new HBoxContainer();stack.AddChild(actions);actions.AddChild(_name);
        _name.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        actions.AddChild(GameControls.ActionButton("Finalize item",()=>_=FinalizeAsync()));
        if(saveTemplate is not null)actions.AddChild(GameControls.ActionButton("Save / replace template",()=>Try(()=>
        {
            _draft.ValidateReady(_name.Text);
            saveTemplate(_name.Text,_draft.Item);
            _status.Text="Template saved.";
        }),"Save or replace a design with the same name; no material is consumed."));
        actions.AddChild(GameControls.ActionButton("Back / discard draft",()=>{if(!_saving&&!_draft.Completed)_back();}));
        _parts.ItemSelected+=i=>{if(i>=0&&i<_partIds.Count)SelectPart(_partIds[(int)i]);};
        _snapOptions.ItemSelected+=_=>Render();
        var initial=initialPart.HasValue?library.GetPartById(initialPart.Value.Value):null;
        _category.Select(initial is null?0:(int)initial.Category);
        RebuildDefinitions(initialPart);
        _name.Text=_draft.Item.Name;
        Refresh();
    }

    private void BuildPicker(VBoxContainer form)
    {
        form.AddChild(GameControls.Text("Fabricate part",20,GameTheme.Gold));
        foreach(var cat in Enum.GetValues<PartCategory>())_category.AddItem(cat.ToString());
        form.AddChild(_category);form.AddChild(_definition);form.AddChild(_material);form.AddChild(_cost);
        form.AddChild(GameControls.ActionButton("Add to assembly",()=>Try(Add)));
        _category.ItemSelected+=_=>RebuildDefinitions(null);
        _definition.ItemSelected+=_=>RebuildMaterials();
        _material.ItemSelected+=_=>UpdateCost();
        form.AddChild(GameControls.Text("Activity log",20,GameTheme.Gold));_events.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        form.AddChild(_events);
    }

    private void BuildEditor(VBoxContainer form)
    {
        form.AddChild(GameControls.Text("Selected part transform",20,GameTheme.Gold));
        foreach(var key in new[]{"X","Y","Z","Rotate X","Rotate Y","Rotate Z"})
        {
            var row=new HBoxContainer();row.AddChild(GameControls.Text(key,14));
            var input=new LineEdit{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};row.AddChild(input);form.AddChild(row);_transform.Add(key,input);
        }
        form.AddChild(GameControls.ActionButton("Apply transform",()=>Try(ApplyTransform)));
        form.AddChild(GameControls.Text("Nearby compatible anchors",18,GameTheme.Gold));
        form.AddChild(_snapOptions);
        form.AddChild(GameControls.ActionButton("Snap and attach",()=>Try(Attach)));
        form.AddChild(GameControls.ActionButton("Detach selected part",()=>Try(()=>{_draft.Detach(Selected());Refresh();})));
        form.AddChild(GameControls.ActionButton("Remove selected part",()=>Try(RemoveSelected)));
        form.AddChild(GameControls.Text("Item summary",20,GameTheme.Gold));
        _summary.AutowrapMode=TextServer.AutowrapMode.WordSmart;form.AddChild(_summary);
    }

    private void RebuildDefinitions(DefinitionId? initial)
    {
        _definitionsShown=_library.GetPartsByCategory((PartCategory)Math.Max(0,_category.Selected)).OrderBy(p=>p.DisplayName).ToArray();
        _definition.Clear();foreach(var p in _definitionsShown)_definition.AddItem(p.DisplayName);
        if(_definitionsShown.Count>0)
        {
            var i=initial.HasValue?_definitionsShown.ToList().FindIndex(p=>p.Id==initial.Value):-1;
            _definition.Select(Math.Max(0,i));
        }
        RebuildMaterials();
    }
    private void RebuildMaterials()
    {
        var old=_material.Selected>=0&&_material.Selected<_materials.Count?_materials[_material.Selected]:(DefinitionId?)null;
        var part=SelectedDefinition();
        var allowed=part?.AllowedMaterialCategories;
        _materials=_character.GetMaterialSummaries().Where(s=>_draft.Available(s.MaterialId)>0&&
            _definitions.GetAllMaterials().Any(m=>m.Id==s.MaterialId&&(allowed is null||allowed.Contains(m.Category))))
            .Select(s=>s.MaterialId).ToArray();
        _material.Clear();
        foreach(var id in _materials)_material.AddItem($"{_definitions.GetMaterial(id).DisplayName} ({_draft.Available(id):F2} kg)");
        if(_materials.Count>0)_material.Select(Math.Max(0,old.HasValue?_materials.ToList().IndexOf(old.Value):0));
        UpdateCost();
    }
    private PartAuthoringDefinition? SelectedDefinition()=>_definition.Selected>=0&&_definition.Selected<_definitionsShown.Count
        ?_definitionsShown[_definition.Selected]:null;
    private void UpdateCost()
    {
        _cost.Text=SelectedDefinition() is { } p && _material.Selected>=0 && _material.Selected<_materials.Count
            ?$"Required: {_draft.RequiredMass(p.Id,_materials[_material.Selected],AssemblyTransform.Identity):F3} kg"
            :"Select a definition and material.";
    }
    private void Add()
    {
        var p=SelectedDefinition()??throw new InvalidOperationException("Select a part definition.");
        if(_material.Selected<0||_material.Selected>=_materials.Count)throw new InvalidOperationException("No compatible material available.");
        var offset=_draft.Item.Parts.Count==0?0:_draft.Item.Parts.Values.Max(x=>x.Transform.X+x.Width*x.Transform.ScaleX/2)+p.DefaultWidth/2+2;
        _selected=_draft.Add(p.Id,_materials[_material.Selected],AssemblyTransform.Identity with{X=offset});
        Refresh();
    }
    private void ApplyTransform()
    {
        var id=Selected();var old=_draft.Item.Parts[id].Transform;
        _draft.Move(id,old with{X=Number("X"),Y=Number("Y"),Z=Number("Z"),
            RotationXDeg=Number("Rotate X"),RotationYDeg=Number("Rotate Y"),RotationDeg=Number("Rotate Z")});
        Refresh();
    }
    private void RemoveSelected()
    {
        _draft.Remove(Selected());
        _selected = null;
        Refresh();
    }

    public bool ApplyShortcut(Key key, bool repeat)
    {
        if (key is not (Key.Delete or Key.R or Key.T)) return false;
        if (_selected is null || _saving || _draft.Completed) return true;
        if (key == Key.Delete)
        {
            if (!repeat) Try(RemoveSelected);
        }
        else Try(() =>
        {
            var id = Selected();
            var old = _draft.Item.Parts[id].Transform;
            _draft.Move(id, old with { RotationDeg = (old.RotationDeg + (key == Key.R ? -1 : 1)) % 360 });
            Refresh();
        });
        return true;
    }

    private void Attach()
    {
        if(_snapOptions.Selected<0||_snapOptions.Selected>=_candidates.Count)throw new InvalidOperationException("No compatible anchor in range.");
        _draft.Attach(Selected(),_candidates[_snapOptions.Selected],SnapDistance);Refresh();
    }
    public void SelectPart(EntityId id)
    {
        if(!_draft.Item.Parts.ContainsKey(id))return;
        _selected=id;
        var i=_partIds.ToList().IndexOf(id);if(i>=0)_parts.Select(i);
        UpdateSelection();Render();
    }
    private void UpdateSelection()
    {
        _snapOptions.Clear();_candidates=[];
        if(_selected is not { } id||!_draft.Item.Parts.TryGetValue(id,out var p))
        {
            foreach(var field in _transform.Values)field.Text="";
            return;
        }
        var t=p.Transform;
        Set("X",t.X);Set("Y",t.Y);Set("Z",t.Z);Set("Rotate X",t.RotationXDeg);Set("Rotate Y",t.RotationYDeg);Set("Rotate Z",t.RotationDeg);
        _candidates=_draft.Candidates(id,SnapDistance);
        foreach(var candidate in _candidates)
        {
            var parent=_draft.Item.Parts[candidate.Slot.PartId];
            _snapOptions.AddItem($"{_definitions.GetPart(parent.DefinitionId).DisplayName} / {candidate.Slot.AnchorSlotId} ({candidate.Distance:F1})");
        }
        if(_candidates.Count>0)_snapOptions.Select(0);
    }
    private void Refresh()
    {
        _partIds=_draft.Item.Parts.Keys.ToArray();_parts.Clear();
        foreach(var id in _partIds)
        {
            var part=_draft.Item.Parts[id];
            _parts.AddItem(_definitions.GetPart(part.DefinitionId).DisplayName+(id==_draft.Item.RootPartId?" (root)":""));
        }
        if(_selected is null||!_draft.Item.Parts.ContainsKey(_selected.Value))_selected=_partIds.Count>0?_partIds[0]:null;
        if(_selected.HasValue)_parts.Select(_partIds.ToList().IndexOf(_selected.Value));
        UpdateSelection();RebuildMaterials();Render();
        var stats=_derived.ComputeItem(_draft.Item,_character,_definitions);
        _summary.Text=$"Parts: {_draft.Item.Parts.Count} | Links: {_draft.Item.Connections.Count}\n"+
            $"Lifecycle: {_draft.Item.LifecycleState}\nMass: {stats.TotalMass:F2} kg\nDamage: {stats.DamagePotential:F2}\n"+
            $"Handling: {stats.HandlingDemand:F2}\nAttack speed: {stats.AttackSpeedFactor:F2}\nReach: {stats.WeaponReachTiles:F2}\n"+
            $"Condition: {stats.ConditionLabel}\nInstability: {stats.InstabilityRiskIndicator}\n"+
            $"Magic dependent: {stats.IsMagicDependent}\nPassive drain: {stats.EstimatedPassiveDrainPerMinute:F2}\n"+
            $"MQ/AQ: {(_draft.Item.Parts.Count==0?0:_draft.Item.Parts.Values.Average(p=>p.MQ)):F1} / {(_draft.Item.Parts.Count==0?0:_draft.Item.Parts.Values.Average(p=>p.AQ)):F1}";
        var analysis=_analysis.Analyze(_draft.Item,_character,_definitions);
        _summary.Text+=$"\n\nDesign analysis\nStress rating: {analysis.StressRating}\nGravity stress: {analysis.GravityStress:F2}\nDesign load: {analysis.DesignLoadStress:F2}"+
            $"\nTolerance: {analysis.PhysicalTolerance:F2}\nHeadroom: {analysis.StressHeadroom:F2}\nInstability: {analysis.InstabilityRating}"+
            $"\nMagic joints: {analysis.MagicDependentJointCount}\nReinforcement cost/hit: {analysis.EstimatedReinforcementCostPerHit:F2}"+
            $"\nCarry load: {_character.CurrentCarryMass:F2}/{_character.MaxCarryMass:F2} kg";
        foreach(var joint in analysis.ConnectionStresses)
            _summary.Text+=$"\n{joint.ParentPartName} -> {joint.ChildPartName}: {joint.Rating}";
        _events.Text=string.Join("\n",_draft.Events.TakeLast(12));
    }
    private void Render()=>_preview(_draft.Item,_selected,_anchors.ButtonPressed,
        _snapOptions.Selected>=0&&_snapOptions.Selected<_candidates.Count?_candidates[_snapOptions.Selected]:null);
    private async Task FinalizeAsync()
    {
        if(_saving)return;
        _saving=true;
        try
        {
            if(!_draft.Completed)_draft.Finalize(_name.Text,_store);
            await _persist();
            _back();
        }
        catch(Exception e){GD.PushError(e.ToString());_status.Text=e.Message;}
        finally{_saving=false;}
    }
    private void Try(Action action)
    {
        if(_saving||_draft.Completed)return;
        try{_status.Text="";action();}catch(Exception e){GD.PushError(e.ToString());_status.Text=e.Message;}
    }
    private EntityId Selected()=>_selected??throw new InvalidOperationException("Select a part.");
    private double Number(string key)=>double.TryParse(_transform[key].Text,NumberStyles.Float,CultureInfo.InvariantCulture,out var value)&&double.IsFinite(value)
        ?value:throw new ArgumentException("Invalid "+key+".");
    private void Set(string key,double value)=>_transform[key].Text=value.ToString("G",CultureInfo.InvariantCulture);
}
