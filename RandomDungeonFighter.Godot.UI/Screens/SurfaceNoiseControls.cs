using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

internal sealed class SurfaceNoiseControls
{
    internal VBoxContainer Root {get;}=GameControls.Stack(6);
    private readonly CheckBox _enabled=new(){Text="Enable baked surface displacement"};
    private readonly CheckBox _protect=new(){Text="Protect joints",ButtonPressed=true};
    private readonly CheckBox _layerEnabled=new(){Text="Layer enabled",ButtonPressed=true};
    private readonly OptionButton _layer=new(){Name="SurfaceNoiseLayer"},_region=new();
    private readonly OptionButton _algorithm,_fractal;
    private readonly SpinBox _seed,_octaves;
    private readonly BodySliderGroup _values=new(new[]{
        new BodySliderSpec("Amplitude (mm)",0,100,12,1),new BodySliderSpec("Frequency (cycles/m)",.01f,100,8,.1f),
        new BodySliderSpec("Domain warp",0,1,0,.01f)});
    private readonly VBoxContainer _editor=GameControls.Stack(5);
    private readonly List<SurfaceNoiseLayer> _layers=[];
    private IReadOnlyList<string> _regions=new[]{"*"};
    private bool _editing;
    internal event Action? Changed;

    internal SurfaceNoiseControls()
    {
        Root.AddChild(GameControls.Text("Baked surface noise",19,GameTheme.Gold));
        Root.AddChild(_enabled);Root.AddChild(_protect);Root.AddChild(_layer);
        var buttons=new HBoxContainer();
        buttons.AddChild(GameControls.ActionButton("Add layer",Add));
        buttons.AddChild(GameControls.ActionButton("Remove",Remove));
        buttons.AddChild(GameControls.ActionButton("Up",()=>Move(-1)));
        buttons.AddChild(GameControls.ActionButton("Down",()=>Move(1)));
        Root.AddChild(buttons);Root.AddChild(_editor);
        _editor.AddChild(_layerEnabled);_editor.AddChild(GameControls.Text("Region",14));_editor.AddChild(_region);
        _algorithm=CreatureControlChoices.EnumChoice<SurfaceNoiseAlgorithm>(_editor,"Noise algorithm");
        _fractal=CreatureControlChoices.EnumChoice<SurfaceNoiseFractal>(_editor,"Fractal profile");
        _seed=CreatureControlChoices.Number(_editor,"Layer seed",int.MinValue,int.MaxValue,42);
        _octaves=CreatureControlChoices.Number(_editor,"Octaves",1,8,3);
        _editor.AddChild(_values.Root);
        _editor.AddChild(GameControls.ActionButton("Randomise layer seed",()=>{_seed.Value=Random.Shared.Next();}));
        _enabled.Toggled+=_=>Publish();_protect.Toggled+=_=>Publish();_layer.ItemSelected+=_=>Load();
        _layerEnabled.Toggled+=_=>Save();_region.ItemSelected+=_=>Save();_algorithm.ItemSelected+=_=>Save();
        _fractal.ItemSelected+=_=>Save();_seed.ValueChanged+=_=>Save();_octaves.ValueChanged+=_=>Save();_values.Changed+=Save;
        Rebuild(-1);
    }

    internal SurfaceNoiseSettings Settings=>new(_enabled.ButtonPressed,_layers,_protect.ButtonPressed);
    internal void SetRegions(IReadOnlyList<string> regions){_regions=regions;Load();}
    internal void Set(SurfaceNoiseSettings settings)
    {
        _editing=true;
        try
        {
            _enabled.SetPressedNoSignal(settings.Enabled);_protect.SetPressedNoSignal(settings.ProtectJoints);
            _layers.Clear();_layers.AddRange(settings.Layers);Rebuild(0);
        }
        finally{_editing=false;}
    }
    private void Add()
    {
        if(_layers.Count>=16)return;
        _layers.Add(new("*",new SurfaceNoiseFieldSettings(42+_layers.Count)));
        _enabled.SetPressedNoSignal(true);Rebuild(_layers.Count-1);Publish();
    }
    private void Remove()
    {
        var i=_layer.Selected;if(i<0||i>=_layers.Count)return;
        _layers.RemoveAt(i);Rebuild(Math.Min(i,_layers.Count-1));Publish();
    }
    private void Move(int delta)
    {
        var i=_layer.Selected;var j=i+delta;
        if(i<0||j<0||j>=_layers.Count)return;
        (_layers[i],_layers[j])=(_layers[j],_layers[i]);Rebuild(j);Publish();
    }
    private void Rebuild(int index)
    {
        _layer.Clear();
        for(var i=0;i<_layers.Count;i++)_layer.AddItem(Label(i));
        _editor.Visible=_layers.Count>0;
        if(_layers.Count>0){_layer.Select(Math.Clamp(index,0,_layers.Count-1));Load();}
    }
    private string Label(int index)=>$"{index+1}: {_layers[index].Field.Algorithm} / {_layers[index].Region}";
    private void Load()
    {
        var i=_layer.Selected;if(i<0||i>=_layers.Count)return;
        var p=_layers[i];var prior=_editing;_editing=true;
        try
        {
            _layerEnabled.SetPressedNoSignal(p.Enabled);
            CreatureControlChoices.Regions(_region,_regions.Append(p.Region),p.Region);
            _algorithm.Select((int)p.Field.Algorithm);_fractal.Select((int)p.Field.Fractal);
            _seed.SetValueNoSignal(p.Field.Seed);_octaves.SetValueNoSignal(p.Field.Octaves);
            _values.Set([p.AmplitudeMetres*1000,p.Field.Frequency,p.Field.Warp]);
        }
        finally{_editing=prior;}
    }
    private void Save()
    {
        var i=_layer.Selected;if(_editing||i<0||i>=_layers.Count)return;
        var v=_values.Values;
        _layers[i]=new(CreatureControlChoices.Region(_region),new((int)_seed.Value,
            (SurfaceNoiseAlgorithm)_algorithm.GetSelectedId(),v[1],(int)_octaves.Value,
            (SurfaceNoiseFractal)_fractal.GetSelectedId(),v[2]),v[0]/1000,_layerEnabled.ButtonPressed);
        _layer.SetItemText(i,Label(i));Publish();
    }
    private void Publish(){if(!_editing)Changed?.Invoke();}
}
