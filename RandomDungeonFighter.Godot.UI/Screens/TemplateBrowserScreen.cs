using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public sealed record TemplateBrowserEntry(string Name,DateTime CreatedUtc,ItemInstance Design);

/// <summary>Read-only 3D template inspection. Loading passes a design to the real fabrication workspace.</summary>
public sealed class TemplateBrowserScreen
{
    private readonly Func<IReadOnlyList<TemplateBrowserEntry>> _read;
    private readonly Action<string> _delete;
    private readonly Action<TemplateBrowserEntry> _open;
    private readonly Action<ItemInstance?> _preview;
    private readonly ItemList _list=new(){SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly Label _details=GameControls.Text("",16);
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly Button _load,_remove;
    private readonly ConfirmationDialog _confirm=new(){Title="Delete template?",DialogText="Delete the selected saved design?"};
    private IReadOnlyList<TemplateBrowserEntry> _entries=[];
    private TemplateBrowserEntry? _selected;
    public Control Root {get;}

    public TemplateBrowserScreen(Func<IReadOnlyList<TemplateBrowserEntry>> read,Action<string> delete,
        Action<TemplateBrowserEntry> open,Control preview,Action<ItemInstance?> updatePreview,Action back)
    {
        _read=read;_delete=delete;_open=open;_preview=updatePreview;
        var margin=new MarginContainer();Root=margin;margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})margin.AddThemeConstantOverride("margin_"+side,24);
        var stack=GameControls.Stack();margin.AddChild(stack);
        stack.AddChild(GameControls.Text("Assembly templates",32));
        var columns=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};stack.AddChild(columns);
        var left=GameControls.Card(columns);left.CustomMinimumSize=new Vector2(330,0);left.AddChild(_list);
        var right=GameControls.Card(columns);right.AddChild(preview);right.AddChild(_details);
        _load=GameControls.ActionButton("Open design",()=>Try(()=>{if(_selected is { } row)_open(row);}),
            "Rebuild using current character materials; no free item is created.");
        _remove=GameControls.ActionButton("Delete template",()=>_confirm.PopupCentered());
        right.AddChild(_load);right.AddChild(_remove);stack.AddChild(_status);
        stack.AddChild(GameControls.ActionButton("Back to workshop",back));Root.AddChild(_confirm);
        _confirm.Confirmed+=()=>Try(()=>{if(_selected is { } row){_delete(row.Name);Reload();}});
        _list.ItemSelected+=i=>Try(()=>{if(i>=0&&i<_entries.Count)Select(_entries[(int)i]);});
        Try(Reload);
    }

    private void Reload()
    {
        _entries=_read();_list.Clear();
        foreach(var entry in _entries)_list.AddItem(entry.Name);
        if(_entries.Count>0){_list.Select(0);Select(_entries[0]);}else Select(null);
    }
    private void Select(TemplateBrowserEntry? entry)
    {
        _selected=entry;_load.Disabled=entry is null;_remove.Disabled=entry is null;
        _details.Text=entry is null?"No saved designs.":$"{entry.Name}\nParts: {entry.Design.Parts.Count} | Links: {entry.Design.Connections.Count}\nSaved: {entry.CreatedUtc:yyyy-MM-dd HH:mm} UTC";
        _preview(entry?.Design);
    }
    private void Try(Action action)
    {
        try{_status.Text="";action();}catch(Exception e){GD.PushError(e.ToString());_status.Text=e.Message;}
    }
}
