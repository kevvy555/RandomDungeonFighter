using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>One Surface tab for all supported body plans, with independent
/// retained layer stacks and material selections per plan.</summary>
public sealed class SurfaceGenerationControls
{
    public VBoxContainer Root {get;}=GameControls.Stack(6);
    private readonly SurfaceNoiseControls _noise=new();
    private readonly SurfaceMaterialControls _materials=new();
    private readonly Func<CreatureVisualSettings,string> _apply;
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly Dictionary<bool,CreatureVisualSettings> _saved=new();
    private CreatureTopology _topology=CreatureTopology.Humanoid;
    private bool _editing;
    public CreatureVisualSettings Settings=>new(_noise.Settings,_materials.Settings);

    public SurfaceGenerationControls(Func<CreatureVisualSettings,string> apply)
    {
        _apply=apply;Root.AddChild(_materials.Root);Root.AddChild(_noise.Root);Root.AddChild(_status);
        _status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        Root.AddChild(GameControls.ActionButton("Reset surface",()=>SetSettings(CreatureVisualSettings.Default)));
        var regions=CreatureSurfaceRegions.For(_topology);_noise.SetRegions(regions);_materials.SetRegions(regions);
        _noise.Changed+=Refresh;_materials.Changed+=Refresh;
    }

    public void SetTopology(CreatureTopology topology)
    {
        topology.Validate();var before=_topology.Plan==CreatureTopology.Arachnid.Plan;
        var after=topology.Plan==CreatureTopology.Arachnid.Plan;
        _saved[before]=Settings;_topology=topology;
        _editing=true;
        try
        {
            var regions=CreatureSurfaceRegions.For(topology);
            _noise.SetRegions(regions);_materials.SetRegions(regions);
            if(before!=after)SetSettings(_saved.GetValueOrDefault(after,CreatureVisualSettings.Default),false);
        }
        finally{_editing=false;}
        Refresh();
    }

    public void SetSettings(CreatureVisualSettings settings,bool publish=true)
    {
        var prior=_editing;_editing=true;
        try{_noise.Set(settings.Noise);_materials.Set(settings.Materials);}
        finally{_editing=prior;}
        if(publish)Refresh();
    }

    public void Refresh()
    {
        if(_editing)return;
        try{_status.Text=_apply(Settings);}
        catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }
}
