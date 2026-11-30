using Godot;
using System.Globalization;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public sealed class ProcessingScreen
{
    private readonly ProcessingWorkspace _work;
    private readonly IDefinitionStore _defs;
    private readonly Func<bool,Task> _persist;
    private readonly Action _back;
    private readonly Action<DefinitionId?,double> _preview;
    private readonly ItemList _inventory=new(){SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly ItemList _queue=new(){CustomMinimumSize=new Vector2(0,120)};
    private readonly ItemList _scrap=new(){CustomMinimumSize=new Vector2(0,90)};
    private readonly OptionButton _recipes=new();
    private readonly LineEdit _amount=new(){PlaceholderText="Mass in kg"},_setting=new(){Text="0"},_magic=new(){Text="0"};
    private readonly CheckButton _combine=new(){Text="Process all / combine compatible outputs"};
    private readonly Label _detail=GameControls.Text("",14),_constraints=GameControls.Text("",14),
        _essence=GameControls.Text("",14),_result=GameControls.Text("",14),_status=GameControls.Text("",14,GameTheme.Muted);
    private readonly Button _execute,_retry,_backButton,_recover;
    private IReadOnlyList<ResourceChunkEntity> _stock=[];
    private IReadOnlyList<PlacedObject> _scrapRows=[];
    private IReadOnlyList<ProcessingRecipeDef> _recipeRows=[];
    private EntityId? _selected;
    private bool _busy,_savePending,_worldChanged;
    private readonly ProcessingDebugState _debug = new();
    private readonly Label _debugLabel = GameControls.Text("",14,GameTheme.Muted);
    public Control Root {get;}
    public bool CanLeave=>!_busy&&!_savePending;

    public ProcessingScreen(ProcessingWorkspace work,IDefinitionStore definitions,Control preview,
        Action<DefinitionId?,double> showPreview,Func<bool,Task> persist,Action back)
    {
        _work=work;_defs=definitions;_persist=persist;_back=back;_preview=showPreview;
        var root=new MarginContainer();Root=root;root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})root.AddThemeConstantOverride("margin_"+side,16);
        var layout=GameControls.Stack();root.AddChild(layout);
        layout.AddChild(GameControls.Text("Material processing",30));layout.AddChild(_essence);
        var columns=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};layout.AddChild(columns);
        var left=GameControls.Card(columns);left.CustomMinimumSize=new Vector2(300,0);
        left.AddChild(GameControls.Text("Physical inventory",20,GameTheme.Gold));left.AddChild(_inventory);left.AddChild(_amount);
        left.AddChild(GameControls.ActionButton("Queue amount",()=>Try(()=>Enqueue(false))));
        left.AddChild(GameControls.ActionButton("Queue all available",()=>Try(()=>Enqueue(true))));
        left.AddChild(GameControls.Text("Available scrap",18,GameTheme.Gold));left.AddChild(_scrap);
        _recover=GameControls.ActionButton("Reprocess selected scrap",()=>_=RecoverAsync());left.AddChild(_recover);
        var middle=GameControls.Card(columns);middle.AddChild(preview);
        _detail.AutowrapMode=TextServer.AutowrapMode.WordSmart;middle.AddChild(GameControls.Scroll(_detail));
        var right=GameControls.Card(columns);right.CustomMinimumSize=new Vector2(350,0);
        var controls=GameControls.Stack(6);right.AddChild(GameControls.Scroll(controls));
        controls.AddChild(GameControls.Text("Processing queue",20,GameTheme.Gold));controls.AddChild(_queue);
        controls.AddChild(GameControls.ActionButton("Remove selected entry",()=>Try(Remove)));
        controls.AddChild(GameControls.ActionButton("Clear queue",()=>Try(()=>{_work.Clear();Refresh();})));
        controls.AddChild(GameControls.Text("Recipe / process type",18,GameTheme.Gold));controls.AddChild(_recipes);
        _constraints.AutowrapMode=TextServer.AutowrapMode.WordSmart;controls.AddChild(_constraints);
        controls.AddChild(GameControls.Text("Heat / force setting"));controls.AddChild(_setting);
        controls.AddChild(GameControls.Text("Magic augmentation (essence)"));controls.AddChild(_magic);controls.AddChild(_combine);
        controls.AddChild(GameControls.ActionButton("Predict outcome",()=>Try(Predict)));
        _execute=GameControls.ActionButton("Process",()=>_=ProcessAsync());controls.AddChild(_execute);
        _result.AutowrapMode=TextServer.AutowrapMode.WordSmart;controls.AddChild(_result);
        layout.AddChild(_debugLabel);
        _debugLabel.Text = _debug.Description;
        layout.AddChild(_status);
        var actions=new HBoxContainer();layout.AddChild(actions);
        _retry=GameControls.ActionButton("Retry save",()=>_=RetryAsync());actions.AddChild(_retry);
        _backButton=GameControls.ActionButton("Back to workshop",()=>{if(CanLeave)_back();});actions.AddChild(_backButton);
        _inventory.ItemSelected+=i=>Try(()=>{if(i>=0&&i<_stock.Count){_selected=_stock[(int)i].Id;UpdateDetail();UpdateRecipes();}});
        _queue.ItemSelected+=i=>Try(()=>{if(i>=0&&i<_work.Queue.Count)ShowMaterial(_work.Queue[(int)i].Input);});
        _scrap.ItemSelected+=i=>Try(()=>{if(i>=0&&i<_scrapRows.Count){var o=_scrapRows[(int)i];_detail.Text=$"{o.DisplayName}\nMass: {o.Mass:F3} kg\nRecovery: {o.Mass*.9:F3} kg";_preview(o.MaterialId,o.Mass);}});
        _recipes.ItemSelected+=_=>UpdateRecipe();
        Refresh();
    }

    public bool ApplyDebugShortcut(int functionKey)
    {
        if (!_debug.Apply(functionKey)) return false;
        _debugLabel.Text = _debug.Description;
        return true;
    }

    private void Refresh()
    {
        _stock=_work.Stock;_inventory.Clear();
        foreach(var c in _stock)
            _inventory.AddItem($"{Name(c.MaterialId)} | {_work.Available(c.Id):F3} kg | {c.Purity:P0}");
        var index=_selected.HasValue?_stock.ToList().FindIndex(c=>c.Id==_selected.Value):-1;
        if(index<0&&_stock.Count>0)index=0;
        _selected=index>=0?_stock[index].Id:null;
        if(index>=0)_inventory.Select(index);
        _queue.Clear();foreach(var q in _work.Queue)_queue.AddItem($"{Name(q.Input.MaterialId)} | {q.Input.Quantity:F3} kg | {q.Input.State}");
        _scrapRows=_work.Scrap;_scrap.Clear();foreach(var o in _scrapRows)_scrap.AddItem($"{o.DisplayName} | {o.Mass:F3} kg");
        _essence.Text=$"Essence: {_work.Essence:F2}";
        UpdateDetail();UpdateRecipes();UpdateButtons();
    }
    private void UpdateDetail()
    {
        var chunk=_stock.FirstOrDefault(c=>c.Id==_selected);
        if(chunk is null){_detail.Text="No available material.";_preview(null,0);return;}
        _amount.Text=_work.Available(chunk.Id).ToString("G",CultureInfo.InvariantCulture);
        ShowMaterial(_work.Describe(chunk));
    }
    private void ShowMaterial(MaterialInstance m)
    {
        var p=m.EffectiveProps;
        _detail.Text=$"{Name(m.MaterialId)}\nState: {m.State} | Tier: {m.ProcessedTier}\nQuantity: {m.Quantity:F3} {(m.State==MaterialState.Energy?"essence":"kg")}\nPurity: {m.Purity:P1}\n"+
            $"Yield grade: {m.EstimatedYieldGrade}\nTags: {m.Tags}\nDensity: {p.Density:F2}\nStrength: {p.StructuralStrength:F2}\n"+
            $"Durability: {p.Durability:F2}\nFlexibility: {p.Flexibility:F2}\nAffinity: {p.MagicalAffinity:F2}\n"+
            $"Conductivity: {p.MagicalConductivity:F2}\nStability: {p.Stability:F2}\nInherent essence: {p.InherentEssence:F2}\nWarped severity: {m.WarpedSeverity?.ToString("P1")??"None"}";
        if(m.State==MaterialState.Energy)_preview(null,0);
        else _preview(m.MaterialId,m.Quantity);
    }
    private void UpdateRecipes()
    {
        var old=_recipes.Selected>=0&&_recipes.Selected<_recipeRows.Count?_recipeRows[_recipes.Selected].Id:(DefinitionId?)null;
        var input=_work.Queue.FirstOrDefault()?.Input;
        if(input is null&&_stock.FirstOrDefault(c=>c.Id==_selected) is { } chunk)input=_work.Describe(chunk);
        _recipeRows=input is null?[]:_work.Recipes(input);
        _recipes.Clear();foreach(var r in _recipeRows)_recipes.AddItem($"{r.ProcessType}: {r.DisplayName}");
        if(_recipeRows.Count>0)_recipes.Select(Math.Max(0,old.HasValue?_recipeRows.ToList().FindIndex(r=>r.Id==old.Value):0));
        UpdateRecipe(old.HasValue&&SelectedRecipe()?.Id==old.Value);
    }
    private void UpdateRecipe(bool preserveSettings=false)
    {
        var recipe=SelectedRecipe();
        _constraints.Text=recipe is null?"No compatible recipe for selected material state/tier.":
            $"Input: {recipe.RequiredInputState}, tier >= {recipe.MinProcessedTier}\nPrimary: {Name(recipe.PrimaryOutput.MaterialId)} ({recipe.PrimaryOutput.OutputState})"+
            (recipe.HeatWindow is { } h?$"\nHeat: {h.H_min:G} / {h.H_opt:G} / {h.H_max:G}":recipe.MechanicalForceThreshold is { } f?$"\nMinimum force: {f:G}":"");
        _setting.Editable=recipe?.ProcessType is ProcessType.Mechanical or ProcessType.Thermal or ProcessType.Purification;
        if(!preserveSettings)_setting.Text=(recipe?.HeatWindow?.H_opt??recipe?.MechanicalForceThreshold??0).ToString("G",CultureInfo.InvariantCulture);
        _magic.Editable=recipe is not null&&recipe.ProcessType!=ProcessType.Extraction;
        if(!_magic.Editable)_magic.Text="0";
        UpdateButtons();
    }
    private ProcessingRecipeDef? SelectedRecipe()=>_recipes.Selected>=0&&_recipes.Selected<_recipeRows.Count?_recipeRows[_recipes.Selected]:null;
    private ProcessingSettings Settings()=>new((SelectedRecipe()??throw new InvalidOperationException("Select a compatible recipe.")).Id,
        Number(_setting),Number(_magic),_combine.ButtonPressed);
    private void Enqueue(bool all)
    {
        var id=_selected??throw new InvalidOperationException("Select a resource chunk.");
        _work.Enqueue(id,all?_work.Available(id):Number(_amount));Refresh();
    }
    private void Remove()
    {
        var selected=_queue.GetSelectedItems();
        if(selected.Length==0)throw new InvalidOperationException("Select a queue entry.");
        _work.RemoveAt(selected[0]);Refresh();
    }
    private void Predict()
    {
        var metrics=_work.Predict(Settings());
        _result.Text=metrics is null?"No deterministic prediction available.":$"Predicted quality: {metrics.QualityFactor:P1}\nYield factor: {metrics.YieldFactor:P1}";
    }
    private async Task ProcessAsync()
    {
        if(!CanLeave)return;
        _busy=true;UpdateButtons();
        try
        {
            var outcome=_work.Process(Settings());
            _savePending=true;
            _result.Text=string.Join("\n\n",outcome.Results.Select(DescribeResult))+$"\nEssence change: {outcome.EssenceChange:+0.00;-0.00;0.00}";
            Refresh();await SaveAsync();
            if(outcome.Results.LastOrDefault()?.PrimaryOutput is { } output)ShowMaterial(output);
        }
        catch(Exception e){Report(e);}
        finally{_busy=false;UpdateButtons();}
    }
    private async Task RecoverAsync()
    {
        if(!CanLeave)return;
        _busy=true;UpdateButtons();
        try
        {
            var selected=_scrap.GetSelectedItems();
            if(selected.Length==0)throw new InvalidOperationException("Select scrap.");
            var output=_work.ReprocessScrap(_scrapRows[selected[0]].ObjectId);
            _worldChanged=true;_savePending=true;
            _result.Text=$"Recovered {output.Mass:F3} kg of {Name(output.MaterialId)}.";
            Refresh();await SaveAsync();
        }
        catch(Exception e){Report(e);}
        finally{_busy=false;UpdateButtons();}
    }
    private async Task RetryAsync()
    {
        if(_busy||!_savePending)return;
        _busy=true;UpdateButtons();
        try{await SaveAsync();}catch(Exception e){Report(e);}finally{_busy=false;UpdateButtons();}
    }
    private async Task SaveAsync()
    {
        await _persist(_worldChanged);
        _savePending=false;_worldChanged=false;_status.Text="Saved.";
    }
    private string DescribeResult(Stage1ProcessResult r)
    {
        var parts=new List<string>{r.Outcome.ToString()};
        foreach(var (label,output) in new[]{("Primary",r.PrimaryOutput),("Waste",r.WasteOutput),("Byproduct",r.ByproductOutput)})
            if(output is not null)parts.Add($"{label}: {Name(output.MaterialId)} | {output.Quantity:F3} {(output.State==MaterialState.Energy?"essence":"kg")} | {output.State} | purity {output.Purity:P1}");
        if(r.WarningMessages is not null)parts.AddRange(r.WarningMessages);
        return string.Join("\n",parts);
    }
    private void UpdateButtons()
    {
        _execute.Disabled=!CanLeave||_work.Queue.Count==0||SelectedRecipe() is null;
        _recover.Disabled=!CanLeave||_scrapRows.Count==0;
        _retry.Disabled=_busy||!_savePending;_backButton.Disabled=!CanLeave;
    }
    private void Try(Action action)
    {
        if(!CanLeave)return;
        try{_status.Text="";action();}catch(Exception e){Report(e);}
    }
    private void Report(Exception e){GD.PushError(e.ToString());_status.Text=e.Message+(_savePending?" | Retry save before leaving.":"");}
    private string Name(DefinitionId id)=>_defs.GetMaterial(id).DisplayName;
    private static double Number(LineEdit input)=>double.TryParse(input.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out var value)&&double.IsFinite(value)
        ?value:throw new ArgumentException("Enter a valid number.");
}
