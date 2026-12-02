using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.Godot.UI.Controls;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Transient hair settings and crowd controls; injected native operations.</summary>
public sealed class HairGenerationControls
{
    public VBoxContainer Root {get;}=GameControls.Stack(6);
    private readonly Func<HairSettings,HairDetail,bool,string> _apply;
    private readonly Func<int,int,HairDetail,HairSettings,string> _prepare;
    private readonly Func<bool,Task<string>> _compare;
    private readonly Action _back;
    private readonly Action<bool> _visibility;
    private readonly HSlider[] _density=new HSlider[Enum.GetValues<HairRegion>().Length];
    private readonly HSlider[] _length=new HSlider[Enum.GetValues<HairRegion>().Length];
    private readonly HSlider[] _shape=new HSlider[6];
    private readonly SpinBox _seed=new(){MinValue=0,MaxValue=int.MaxValue,Step=1,Value=42};
    private readonly ColorPickerButton _colour=new(){Color=new Color(.28f,.17f,.09f),EditAlpha=false};
    private readonly OptionButton _detail=new();
    private readonly OptionButton _preset=new();
    private readonly OptionButton _count=new();
    private readonly CheckBox _moving=new(){Text="Flowing hair (guide motion)"};
    private readonly CheckBox _visible=new(){Text="Crowd hair visible",ButtonPressed=true};
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly Label _metrics=GameControls.Text("",14);
    private readonly Label _crowdMetrics=GameControls.Text("",14);
    private bool _editing=true,_busy;
    public HairGenerationControls(Func<HairSettings,HairDetail,bool,string> apply,
        Func<int,int,HairDetail,HairSettings,string> prepare,Func<bool,Task<string>> compare,Action back,Action<bool> visibility)
    {
        _apply=apply;_prepare=prepare;_compare=compare;_back=back;_visibility=visibility;
        Root.AddChild(GameControls.Text("Hair and fur",19,GameTheme.Gold));
        foreach(var p in Enum.GetValues<HairPreset>())_preset.AddItem(p.ToString(),(int)p);
        Root.AddChild(_preset);_preset.ItemSelected+=_=>Preset((HairPreset)_preset.GetSelectedId());
        Root.AddChild(GameControls.Text("Hair seed",14));Root.AddChild(_seed);_seed.ValueChanged+=_=>Refresh();
        foreach(var d in Enum.GetValues<HairDetail>())_detail.AddItem(d.ToString(),(int)d);
        Root.AddChild(_detail);_detail.ItemSelected+=_=>Refresh();
        Root.AddChild(_moving);_moving.Toggled+=_=>Refresh();
        Root.AddChild(GameControls.Text("Colour",14));Root.AddChild(_colour);_colour.ColorChanged+=_=>Refresh();
        var names=new[]{"Thickness","Curl","Stiffness","Direction (right = upright top)","Clumping","Colour variation"};
        var initial=new[]{.45,.25,.45,.5,.45,.25};
        for(var i=0;i<names.Length;i++)_shape[i]=Slider(names[i],initial[i]);
        Root.AddChild(GameControls.Text("Crowd benchmark",19,GameTheme.Gold));
        foreach(var n in new[]{1,10,50,100,200})_count.AddItem($"{n} heads",n);
        _count.Select(2);Root.AddChild(_count);
        Root.AddChild(GameControls.ActionButton("Prepare crowd",Prepare));
        Root.AddChild(_visible);_visible.Toggled+=v=>{if(!_busy)_visibility(v);};
        Root.AddChild(GameControls.ActionButton("Compare hair on/off",RunComparison));
        Root.AddChild(GameControls.ActionButton("Return to single head",()=>{if(!_busy)_back();}));
        Root.AddChild(_crowdMetrics);
        Root.AddChild(GameControls.Text("Regional density and length",19,GameTheme.Gold));
        foreach(var r in Enum.GetValues<HairRegion>())
        {
            _density[(int)r]=Slider($"{r} density",0);
            _length[(int)r]=Slider($"{r} length",0);
        }
        Root.AddChild(_status);Root.AddChild(_metrics);
        foreach(var l in new[]{_status,_metrics,_crowdMetrics})l.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        _editing=false;
        Preset(HairPreset.Hairless);
    }

    private HSlider Slider(string name,double initial)
    {
        var label=GameControls.Text($"{name}: {initial:F2}",14);
        var slider=new HSlider{MinValue=0,MaxValue=1,Step=.01,Value=initial,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        Root.AddChild(label);Root.AddChild(slider);
        slider.ValueChanged+=v=>{label.Text=$"{name}: {v:F2}";Refresh();};
        return slider;
    }

    private HairSettings Settings()
    {
        float F(int i)=>(float)_shape[i].Value;
        var c=_colour.Color;
        return new HairSettings(_density.Select((s,i)=>new HairGrowth((float)s.Value,(float)_length[i].Value)),(int)_seed.Value,
            F(0),F(1),F(2),F(3),F(4),F(5),new N(c.R,c.G,c.B));
    }

    private HairDetail Detail=>(HairDetail)_detail.GetSelectedId();
    private void Preset(HairPreset preset)
    {
        var s=HairSettings.Preset(preset,(int)_seed.Value);
        _editing=true;
        try
        {
            for(var i=0;i<_density.Length;i++){_density[i].Value=s.Regions[i].Density;_length[i].Value=s.Regions[i].Length;}
            var shape=new[]{s.Thickness,s.Curl,s.Stiffness,s.Direction,s.Clumping,s.Variation};
            for(var i=0;i<shape.Length;i++)_shape[i].Value=shape[i];
            _colour.Color=new Color(s.Colour.X,s.Colour.Y,s.Colour.Z);
            if(preset==HairPreset.Mohawk)_shape[3].Value=1;
        }
        finally{_editing=false;}
        Refresh();
    }

    private void Refresh()
    {
        if(_editing||_busy)return;
        try{_metrics.Text=_apply(Settings(),Detail,_moving.ButtonPressed);_status.Text="";}
        catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }

    private void Prepare()
    {
        if(_busy)return;
        try
        {
            _crowdMetrics.Text=_prepare(_count.GetSelectedId(),(int)_seed.Value,Detail,Settings());
            _visible.ButtonPressed=true;_visibility(true);_status.Text="";
        }
        catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
    }

    private async void RunComparison()
    {
        if(_busy)return;
        _busy=true;
        try
        {
            _crowdMetrics.Text="Measuring identical crowd with hair off and on...";
            var result=await _compare(_moving.ButtonPressed);
            if(GodotObject.IsInstanceValid(Root)&&Root.IsInsideTree())_crowdMetrics.Text=result;
        }
        catch(Exception ex)
        {
            if(GodotObject.IsInstanceValid(Root)&&Root.IsInsideTree())_status.Text=ex.Message;
            GD.PushWarning(ex.ToString());
        }
        finally{_busy=false;}
    }
}
