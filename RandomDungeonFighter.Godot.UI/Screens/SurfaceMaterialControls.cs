using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.UI.Screens;

internal sealed class SurfaceMaterialControls
{
    internal VBoxContainer Root {get;}=GameControls.Stack(6);
    private readonly OptionButton _region=new(),_kind;
    private readonly ColorPickerButton _colour=new(){EditAlpha=false},_emission=new(){EditAlpha=false};
    private readonly SpinBox _seed;
    private readonly BodySliderGroup _style=new(new[]{new BodySliderSpec("Roughness"),new BodySliderSpec("Metallic"),
        new BodySliderSpec("Detail frequency",.01f,100,12,.1f),new BodySliderSpec("Emission strength",0,12,0,.1f),
        new BodySliderSpec("Crack width",0,1,.18f,.01f),new BodySliderSpec("Surface relief",0,1,.35f,.01f)});
    private SurfaceMaterialStyle _default=SurfaceMaterialStyle.Clay;
    private readonly Dictionary<string,SurfaceMaterialStyle> _overrides=new(StringComparer.Ordinal);
    private IReadOnlyList<string> _regions=new[]{"*"};
    private bool _editing;
    internal event Action? Changed;

    internal SurfaceMaterialControls()
    {
        Root.AddChild(GameControls.Text("Regional surface material",19,GameTheme.Gold));
        CreatureControlChoices.Regions(_region,_regions,"*");Root.AddChild(_region);
        _kind=CreatureControlChoices.EnumChoice<CreatureSurfaceMaterial>(Root,"Material preset");
        Root.AddChild(GameControls.Text("Base colour",14));Root.AddChild(_colour);
        Root.AddChild(GameControls.Text("Emission colour",14));Root.AddChild(_emission);Root.AddChild(_style.Root);
        _seed=CreatureControlChoices.Number(Root,"Material seed",int.MinValue,int.MaxValue,42);
        Root.AddChild(GameControls.ActionButton("Use default material for region",()=>
        {
            var region=CreatureControlChoices.Region(_region);
            if(region=="*")_default=SurfaceMaterialStyle.Clay;else _overrides.Remove(region);
            Load();Publish();
        }));
        _region.ItemSelected+=_=>Load();
        _kind.ItemSelected+=_=>{if(!_editing){Store(SurfaceMaterialStyle.Preset((CreatureSurfaceMaterial)_kind.GetSelectedId()));Load();Publish();}};
        _colour.ColorChanged+=_=>Save();_emission.ColorChanged+=_=>Save();_style.Changed+=Save;_seed.ValueChanged+=_=>Publish();
        Load();
    }

    internal CreatureMaterialSettings Settings=>new(_default,_overrides.Select(p=>new RegionalSurfaceMaterial(p.Key,p.Value)),(int)_seed.Value);
    internal void SetRegions(IReadOnlyList<string> regions)
    {
        var current=CreatureControlChoices.Region(_region);_regions=regions;
        CreatureControlChoices.Regions(_region,_regions.Concat(_overrides.Keys),current);Load();
    }
    internal void Set(CreatureMaterialSettings settings)
    {
        _editing=true;
        try
        {
            _default=settings.Default;_overrides.Clear();
            foreach(var p in settings.Regions)_overrides.Add(p.Region,p.Style);
            _seed.SetValueNoSignal(settings.Seed);
            CreatureControlChoices.Regions(_region,_regions.Concat(_overrides.Keys),"*");Load();
        }
        finally{_editing=false;}
    }
    private void Store(SurfaceMaterialStyle style)
    {
        var region=CreatureControlChoices.Region(_region);
        if(region=="*")_default=style;else _overrides[region]=style;
    }
    private void Load()
    {
        var prior=_editing;_editing=true;
        try
        {
            var region=CreatureControlChoices.Region(_region);
            var p=_overrides.GetValueOrDefault(region,_default);
            _kind.Select((int)p.Kind);_colour.Color=Colour(p.Colour);_emission.Color=Colour(p.EmissionColour);
            _style.Set([p.Roughness,p.Metallic,p.DetailFrequency,p.EmissionStrength,p.CrackWidth,p.ReliefStrength]);
        }
        finally{_editing=prior;}
    }
    private void Save()
    {
        if(_editing)return;
        var v=_style.Values;
        Store(new((CreatureSurfaceMaterial)_kind.GetSelectedId(),Vector(_colour.Color),v[0],v[1],v[2],
            Vector(_emission.Color),v[3],v[4],v[5]));Publish();
    }
    private void Publish(){if(!_editing)Changed?.Invoke();}
    private static Color Colour(N c)=>new(c.X,c.Y,c.Z);
    private static N Vector(Color c)=>new(c.R,c.G,c.B);
}
