using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public sealed class DungeonPresetPanel
{
    private readonly GenerationController _generation;
    private readonly Func<Task<DungeonPresetsDocument>> _load;
    private readonly Func<DungeonPresetsDocument,Task> _save;
    private readonly OptionButton _list=new();
    private readonly LineEdit _name=new(){PlaceholderText="Preset name"};
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly List<Button> _buttons=new();
    private DungeonPresetsDocument? _document;
    private Task? _pending;
    private Action? _completed;
    public bool Busy=>_pending is not null;
    public Control Root{get;}

    public DungeonPresetPanel(GenerationController generation,Func<Task<DungeonPresetsDocument>> load,Func<DungeonPresetsDocument,Task> save)
    {
        _generation=generation;_load=load;_save=save;
        var layout=GameControls.Stack(5);Root=layout;
        var fields = new HBoxContainer(); layout.AddChild(fields);
        _list.SizeFlagsHorizontal = _name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _name.AddThemeConstantOverride("minimum_character_width", 4);
        fields.AddChild(_list);fields.AddChild(_name);
        var buttons = new HFlowContainer(); layout.AddChild(buttons);
        Add(buttons,"Load selected",()=>_generation.ApplyPreset(Selected()));
        Add(buttons,"Add preset",()=>Write(DungeonPresetLibrary.Edit(Document(),_generation.CapturePreset(_name.Text),false)));
        Add(buttons,"Update selected",()=>Write(DungeonPresetLibrary.Edit(Document(),_generation.CapturePreset(Selected().Name),true)));
        Add(buttons,"Delete selected",()=>Write(DungeonPresetLibrary.Delete(Document(),Selected().Name)));
        Add(buttons,"Reload presets",Reload);
        layout.AddChild(_status);
        _list.ItemSelected+=_=>_name.Text=Selected().Name;
        var timer=new global::Godot.Timer{Autostart=true,WaitTime=.05};Root.AddChild(timer);timer.Timeout+=Poll;
        Reload();
    }
    private void Add(Container layout,string title,Action action)
    {
        var b=GameControls.ActionButton(title,()=>Try(action));
        b.CustomMinimumSize = new Vector2(0, 28);
        b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _buttons.Add(b);layout.AddChild(b);
    }
    private DungeonPresetsDocument Document()=>_document??throw new InvalidOperationException("Load presets first.");
    private DungeonGenerationPreset Selected()
        =>_list.Selected>=0&&_list.Selected<Document().Presets.Count?Document().Presets[_list.Selected]:
            throw new InvalidOperationException("Select a preset.");
    private void Reload()
    {
        var task=_load();Begin(task,()=>{_document=DungeonPresetLibrary.Copy(task.Result);Refresh();});
    }
    private void Write(DungeonPresetsDocument next)
    {
        Begin(_save(next),()=>{_document=next;Refresh();});
    }
    private void Begin(Task task,Action completed)
    {
        _pending=task;_completed=completed;_status.Text="Working...";
        SetBusy(true);
    }
    private void Poll()
    {
        if(_pending is not {IsCompleted:true} task)return;
        var complete=_completed;_pending=null;_completed=null;SetBusy(false);
        Try(()=>{task.GetAwaiter().GetResult();complete!();_status.Text="Ready.";});
    }
    private void SetBusy(bool busy)
    {
        _list.Disabled=busy;_name.Editable=!busy;
        foreach(var button in _buttons)button.Disabled=busy;
    }
    private void Refresh()
    {
        _list.Clear();foreach(var p in Document().Presets)_list.AddItem(p.Name);
        if(_list.ItemCount>0){_list.Select(0);_name.Text=Selected().Name;}
    }
    private void Try(Action action)
    {
        if(Busy)return;
        try{action();}catch(Exception e){GD.PushError(e.ToString());_status.Text=e.Message;}
    }
}
