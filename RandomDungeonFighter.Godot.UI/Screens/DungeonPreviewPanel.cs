using Godot;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Owns only transient preview selection. The immutable generation
/// config is captured before background generation; no session is published.</summary>
public sealed class DungeonPreviewPanel
{
    private sealed record PreviewResult(SessionConfig Config,DungeonPreviewData Data,IReadOnlyList<PreviewRun>[] Runs);
    private readonly Func<SessionConfig> _capture;
    private readonly Action<DungeonPreviewData.PlanetPreview,int,IReadOnlyList<PreviewRun>,long?> _show;
    private readonly Action<long?> _showLayer;
    private readonly OptionButton _planet=new();
    private readonly CheckButton _slice=new(){Text="Show one Z layer"};
    private readonly SpinBox _z=new(){Step=1};
    private readonly Label _info=GameControls.Text("Generate a preview using the current settings.",14,GameTheme.Muted);
    private readonly Button _generate;
    private Task<PreviewResult>? _pending;
    private PreviewResult? _result;
    public Control Root{get;}
    public bool Busy=>_pending is not null;

    public DungeonPreviewPanel(Control viewport,Func<SessionConfig> capture,
        Action<DungeonPreviewData.PlanetPreview,int,IReadOnlyList<PreviewRun>,long?> show,
        Action<long?> showLayer,Action reset)
    {
        _capture=capture;_show=show;_showLayer=showLayer;
        var layout=GameControls.Stack();Root=layout;
        var row=new HBoxContainer();layout.AddChild(row);
        _generate=GameControls.ActionButton("Generate preview",Generate);row.AddChild(_generate);
        row.AddChild(GameControls.ActionButton("Reset camera",reset));
        layout.AddChild(_planet);layout.AddChild(_slice);layout.AddChild(_z);layout.AddChild(viewport);
        layout.AddChild(GameControls.Text("Blue: rooms | Gray: corridors | Orange: doors | Gold: stairs | Magenta: shafts | Green: junctions",13));
        layout.AddChild(GameControls.Text("Left drag: orbit | Middle drag: pan | Wheel: zoom",13));
        layout.AddChild(_info);
        _planet.ItemSelected+=_=>SelectPlanet();_slice.Toggled+=_=>UpdateLayer();_z.ValueChanged+=_=>UpdateLayer();
        var timer=new global::Godot.Timer{Autostart=true,WaitTime=.05};layout.AddChild(timer);timer.Timeout+=Poll;
    }
    private void Generate()
    {
        if(Busy)return;
        try
        {
            var config=_capture();
            _pending=Task.Run(()=>
            {
                var data=GenerationController.GeneratePreview(config);
                return new PreviewResult(config,data,data.Planets.Select(p=>DungeonPreviewGeometry.Build(p,data.SegmentSize)).ToArray());
            });
            _generate.Disabled=true;_info.Text="Generating actual physical geometry...";
        }
        catch(Exception error){_info.Text=error.Message;GD.PushError(error.ToString());}
    }
    private void Poll()
    {
        if(_pending is not {IsCompleted:true} task)return;
        _pending=null;_generate.Disabled=false;
        try
        {
            _result=task.GetAwaiter().GetResult();_planet.Clear();
            foreach(var p in _result.Data.Planets)_planet.AddItem(p.Name);
            if(_planet.ItemCount==0)throw new InvalidOperationException("No generated celestial bodies.");
            _planet.Select(0);SelectPlanet();
        }
        catch(Exception error){_info.Text="Preview failed: "+error.Message;GD.PushError(error.ToString());}
    }
    private long? Layer()=>_slice.ButtonPressed?(long)_z.Value:null;
    private void SelectPlanet()
    {
        if(_result is not { } result||_planet.Selected<0||_planet.Selected>=result.Data.Planets.Count)return;
        var p=result.Data.Planets[_planet.Selected];var runs=result.Runs[_planet.Selected];
        var min=runs.Count==0?0:runs.Min(r=>r.Z);var max=runs.Count==0?0:runs.Max(r=>r.Z);
        _z.MinValue=min;_z.MaxValue=max;_z.SetValueNoSignal(min);
        _show(p,result.Data.SegmentSize,runs,Layer());
        _info.Text=$"Preview snapshot: seed {result.Config.Seed} | {p.Name} | {runs.Sum(r=>(long)r.Length):N0} excavated voxels | Z {min} to {max}. Regenerate after editing settings.";
    }
    private void UpdateLayer(){if(_result is not null)_showLayer(Layer());}
}
