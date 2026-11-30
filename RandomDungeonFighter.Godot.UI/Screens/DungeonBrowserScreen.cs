using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Read-only scenario inspection and selection of a physical navigation target.</summary>
public sealed class DungeonBrowserScreen
{
    public Control Root { get; }
    private readonly ItemList _list=new(){SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly VBoxContainer _details=GameControls.Stack(8);
    private readonly Button _navigate;
    private readonly Button _travel;
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly PhysicalPlayerView _player;
    private readonly GameSession _session;
    private readonly IReadOnlyList<PhysicalDungeonSummary> _rows;
    private readonly IDefinitionStore? _definitions;
    private PhysicalDungeonSummary? _selected;

    public DungeonBrowserScreen(GameSession session,IDefinitionStore? definitions,
        PhysicalDungeonId? target,Action<PhysicalDungeonId?> selectTarget,Action back,
        PhysicalPlayerView player,Func<PhysicalDungeonId,bool> travel)
    {
        _session=session;_definitions=definitions;_player=player;
        _rows=PhysicalDungeonBrowser.List(session);
        var margin=new MarginContainer();
        Root=margin;
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})
            margin.AddThemeConstantOverride("margin_"+side,24);
        var stack=GameControls.Stack();
        margin.AddChild(stack);
        stack.AddChild(GameControls.Text("Dungeons and objectives",32));
        var columns=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        stack.AddChild(columns);
        var left=GameControls.Card(columns);
        left.CustomMinimumSize=new Vector2(420,0);
        left.AddChild(_list);
        foreach(var row in _rows)
            _list.AddItem($"{row.BodyName} / {row.Name} - {row.State}");
        var right=GameControls.Card(columns);
        right.AddChild(GameControls.Scroll(_details));
        _navigate=GameControls.ActionButton("Track entrance",()=>
        {
            if(_selected is not {SurfaceEntry:not null} selected)return;
            selectTarget(selected.Id);back();
        });
        right.AddChild(_navigate);
        _travel=GameControls.ActionButton("Fast travel to surface entrance",()=>
        {
            if(_selected is not { } selected)return;
            if(!travel(selected.Id)){_status.Text="No clear surface destination or travel is unavailable.";return;}
            selectTarget(selected.Id);back();
        },"Existing surface-only fast travel; never enters the underground automatically.");
        right.AddChild(_travel);
        right.AddChild(_status);
        right.AddChild(GameControls.ActionButton("Clear tracked entrance",()=>{selectTarget(null);back();}));
        stack.AddChild(GameControls.ActionButton("Back to game",back));
        _list.ItemSelected+=index=>
        {
            if(index<0||index>=_rows.Count)return;
            _selected=_rows[(int)index];Refresh();
        };
        var initial=target.HasValue?_rows.ToList().FindIndex(x=>x.Id==target.Value):-1;
        if(initial<0&&_rows.Count>0)initial=0;
        if(initial>=0){_list.Select(initial);_selected=_rows[initial];}
        Refresh();
    }

    private void Refresh()
    {
        foreach(var child in _details.GetChildren()){_details.RemoveChild(child);child.QueueFree();}
        _navigate.Disabled=_selected?.SurfaceEntry is null;
        _travel.Disabled=_selected?.SurfaceEntry is null||_player.Context!=PhysicalMovementContext.Surface||
            _player.BodyId!=_selected?.Id.BodyId;
        _status.Text=string.Empty;
        if(_selected is not { } row)
        {
            _details.AddChild(GameControls.Text("No generated dungeons available."));
            return;
        }
        _details.AddChild(GameControls.Text(row.Name,26,GameTheme.Gold));
        _details.AddChild(GameControls.Text($"{row.BodyName} | Difficulty: {row.Difficulty}"));
        _details.AddChild(GameControls.Text($"Levels: {row.LevelCount} | Rooms: {row.RoomCount}"));
        _details.AddChild(GameControls.Text(row.Objective,18));
        _details.AddChild(GameControls.Text($"Objective: {row.State}",18,row.IsCompleted?GameTheme.Green:GameTheme.Ink));
        if(!string.IsNullOrWhiteSpace(row.BossName))
            _details.AddChild(GameControls.Text($"Boss: {row.BossName} | Strength: {row.BossStrength:F1}"));
        _details.AddChild(GameControls.Text(row.SurfaceEntry is { } entry
            ?$"Entrance: {entry}\nTrack the recorded position and travel there physically. Route not guaranteed."
            :"No recorded entrance is available."));
        ShowRewards(row);
    }

    private void ShowRewards(PhysicalDungeonSummary row)
    {
        if(!row.IsCompleted)return;
        _details.AddChild(GameControls.Text("Dungeon completed!",22,GameTheme.Green));
        var body=_session.GetDigState(row.Id.BodyId);
        if(body is null||!body.DungeonScenarios.TryGetValue(row.Id.DungeonIndex,out var scenario)||
            scenario.Objective.TargetMonsterId is not { } target)return;
        var boss=body.DeadMonsters.FirstOrDefault(x=>x.Id==target);
        _details.AddChild(GameControls.Text("Remaining boss loot",18,GameTheme.Gold));
        if(boss is null||boss.ResourceChunks.Count==0)
        {
            _details.AddChild(GameControls.Text("No resource loot remaining on the boss."));
            return;
        }
        foreach(var chunk in boss.ResourceChunks.Values)
        {
            var name=_definitions is not null&&_definitions.TryGetMaterial(chunk.MaterialId,out var material)
                ?material.DisplayName:chunk.MaterialId.Value;
            _details.AddChild(GameControls.Text($"{name} - {chunk.Mass:F3} kg"));
        }
    }
}
