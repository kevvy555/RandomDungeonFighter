using Godot;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

internal readonly record struct BodySliderSpec(string Name,float Min=0,float Max=1,float Initial=.5f,float Step=.01f);

/// <summary>Reusable transient slider group with one refresh for programmatic resets.</summary>
internal sealed class BodySliderGroup
{
    public VBoxContainer Root {get;}=GameControls.Stack(5);
    private readonly HSlider[] _sliders;
    private bool _editing;
    public event Action? Changed;
    public int Count=>_sliders.Length;
    public float[] Values=>_sliders.Select(s=>(float)s.Value).ToArray();

    public BodySliderGroup(IEnumerable<BodySliderSpec> specs)
    {
        var controls=new List<HSlider>();
        foreach(var spec in specs)
        {
            var label=GameControls.Text($"{spec.Name}: {spec.Initial:F2}",14);
            var slider=new HSlider{MinValue=spec.Min,MaxValue=spec.Max,Step=spec.Step,
                Value=spec.Initial,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            Root.AddChild(label);Root.AddChild(slider);controls.Add(slider);
            slider.ValueChanged+=value=>
            {
                label.Text=$"{spec.Name}: {value:F2}";
                if(!_editing)Changed?.Invoke();
            };
        }
        _sliders=controls.ToArray();
    }

    public void Set(IReadOnlyList<float> values)
    {
        if(values.Count!=Count)throw new ArgumentException("Slider count differs.");
        _editing=true;
        try{for(var i=0;i<Count;i++)_sliders[i].Value=values[i];}
        finally{_editing=false;}
    }
}

/// <summary>Independent side values with mirrored default editing. Selecting
/// a side loads its values without publishing a spurious morph.</summary>
internal sealed class PairedBodySliders
{
    public VBoxContainer Root {get;}=GameControls.Stack(5);
    private readonly CheckBox _mirror=new(){Text="Symmetrical",ButtonPressed=true};
    private readonly OptionButton _side=new();
    private readonly BodySliderGroup _group;
    private float[] _left,_right;
    public event Action? Changed;
    public float[] Left=>_left.ToArray();
    public float[] Right=>_right.ToArray();

    public PairedBodySliders(IEnumerable<BodySliderSpec> specs)
    {
        _group=new BodySliderGroup(specs);
        _left=_group.Values;_right=_left.ToArray();
        _side.AddItem("Left",0);_side.AddItem("Right",1);_side.Disabled=true;
        Root.AddChild(_mirror);Root.AddChild(_side);Root.AddChild(_group.Root);
        _side.ItemSelected+=_=>_group.Set(_side.GetSelectedId()==0?_left:_right);
        _mirror.Toggled+=mirror=>
        {
            _side.Disabled=mirror;
            if(!mirror)return;
            var selected=_group.Values;_left=selected.ToArray();_right=selected.ToArray();
            Changed?.Invoke();
        };
        _group.Changed+=()=>
        {
            var values=_group.Values;
            if(_mirror.ButtonPressed||_side.GetSelectedId()==0)_left=values.ToArray();
            if(_mirror.ButtonPressed||_side.GetSelectedId()==1)_right=values.ToArray();
            Changed?.Invoke();
        };
    }

    public void Set(float[] left,float[] right)
    {
        if(left.Length!=_group.Count||right.Length!=_group.Count)
            throw new ArgumentException("Paired slider count differs.");
        _left=left.ToArray();_right=right.ToArray();
        // Presets can intentionally be asymmetric.
        if(!_left.SequenceEqual(_right))_mirror.SetPressedNoSignal(false);
        _side.Disabled=_mirror.ButtonPressed;
        _group.Set(_side.GetSelectedId()==0?_left:_right);
    }
}
