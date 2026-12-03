using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.Godot.UI.Controls;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Each anatomical region retains independent hair style and growth.</summary>
public sealed class BodyHairGenerationControls
{
    public VBoxContainer Root {get;}=GameControls.Stack(6);
    private readonly Func<BodyHairSettings,HairDetail,bool,string> _apply;
    private readonly BodyHairStyle[] _regions=Enum.GetValues<BodyHairRegion>().Select(_=>BodyHairStyle.Neutral).ToArray();
    private readonly OptionButton _region=new();
    private readonly OptionButton _detail=new();
    private readonly SpinBox _seed=new(){MinValue=int.MinValue,MaxValue=int.MaxValue,Step=1,Value=42};
    private readonly CheckBox _moving=new(){Text="Flowing body hair"};
    private readonly ColorPickerButton _colour=new(){EditAlpha=false};
    private readonly BodySliderGroup _style;
    private readonly Label _metrics=GameControls.Text("",14);
    private bool _editing;
    private BodyHairRegion[] _activeRegions=Enum.GetValues<BodyHairRegion>().Where(r=>(int)r<(int)BodyHairRegion.SpiderCarapace).ToArray();

    public BodyHairGenerationControls(Func<BodyHairSettings,HairDetail,bool,string> apply)
    {
        _apply=apply;
        Root.AddChild(GameControls.Text("Body hair and fur",19,GameTheme.Gold));
        foreach(var r in _activeRegions)
            _region.AddItem(System.Text.RegularExpressions.Regex.Replace(r.ToString(),"(?<=[a-z])([A-Z])"," $1"),(int)r);
        Root.AddChild(_region);
        _region.ItemSelected+=_=>LoadRegion();
        Root.AddChild(GameControls.ActionButton("Hairless body",()=>Preset(false)));
        Root.AddChild(GameControls.ActionButton("Full body fur",()=>Preset(true)));
        Root.AddChild(GameControls.Text("Body hair seed",14));Root.AddChild(_seed);
        foreach(var d in Enum.GetValues<HairDetail>())_detail.AddItem(d.ToString(),(int)d);
        Root.AddChild(_detail);Root.AddChild(_moving);
        _style=new BodySliderGroup(new[]{"Density","Length","Thickness","Curl","Stiffness",
            "Growth direction","Clumping","Colour variation"}.Select(n=>new BodySliderSpec(n)));
        Root.AddChild(_style.Root);Root.AddChild(_colour);
        Root.AddChild(GameControls.ActionButton("Copy selected style to all regions",CopyAll));
        _metrics.AutowrapMode=TextServer.AutowrapMode.WordSmart;Root.AddChild(_metrics);
        _style.Changed+=SaveRegion;_colour.ColorChanged+=_=>SaveRegion();
        _detail.ItemSelected+=_=>Refresh();_seed.ValueChanged+=_=>Refresh();_moving.Toggled+=_=>Refresh();
        LoadRegion();
    }

    public BodyHairSettings Settings=>new(_regions,(int)_seed.Value);
    public HairDetail Detail=>(HairDetail)_detail.GetSelectedId();

    public void SetTopology(CreatureTopology topology,bool extendedHumanoid=false)
    {
        var old=_region.GetSelectedId();
        _activeRegions=topology.Plan==CreatureTopology.Humanoid.Plan
            ?Enum.GetValues<BodyHairRegion>().Where(r=>(int)r<(int)BodyHairRegion.SpiderCarapace||
                extendedHumanoid&&r is BodyHairRegion.HumanoidHead or BodyHairRegion.HumanoidTail).ToArray()
            :Enum.GetValues<BodyHairRegion>().Where(r=>(int)r>=(int)BodyHairRegion.SpiderCarapace&&
                (int)r<(int)BodyHairRegion.SpiderLeftLeg1+topology.WalkingLegCount).ToArray();
        _region.Clear();
        foreach(var region in _activeRegions)
            _region.AddItem(System.Text.RegularExpressions.Regex.Replace(region.ToString(),"(?<=[a-z])([A-Z])"," $1"),(int)region);
        var index=Array.FindIndex(_activeRegions,r=>(int)r==old);
        _region.Select(Math.Max(0,index));LoadRegion();Refresh();
    }

    public void SetFurPreset(bool fur)=>Preset(fur);
    public void SetSeed(int seed){_seed.SetValueNoSignal(seed);Refresh();}

    private void LoadRegion()
    {
        _editing=true;
        try
        {
            var s=_regions[_region.GetSelectedId()];
            _style.Set([s.Growth.Density,s.Growth.Length,s.Thickness,s.Curl,s.Stiffness,s.Direction,s.Clumping,s.Variation]);
            _colour.Color=new Color(s.Colour.X,s.Colour.Y,s.Colour.Z);
        }
        finally{_editing=false;}
    }

    private void SaveRegion()
    {
        if(_editing)return;
        var v=_style.Values;var c=_colour.Color;
        _regions[_region.GetSelectedId()]=new(new HairGrowth(v[0],v[1]),v[2],v[3],v[4],v[5],v[6],v[7],new N(c.R,c.G,c.B));
        Refresh();
    }

    private void Preset(bool fur)
    {
        var settings=BodyHairSettings.Preset(fur,(int)_seed.Value);
        foreach(var region in _activeRegions)_regions[(int)region]=settings[region];
        LoadRegion();Refresh();
    }

    private void CopyAll()
    {
        var style=_regions[_region.GetSelectedId()];
        foreach(var region in _activeRegions)_regions[(int)region]=style;
        Refresh();
    }

    private void Refresh()
    {
        if(_editing)return;
        try{_metrics.Text=_apply(Settings,Detail,_moving.ButtonPressed);}
        catch(Exception ex){_metrics.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }
}
