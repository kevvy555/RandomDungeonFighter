using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

internal static class CreatureControlChoices
{
    internal static OptionButton EnumChoice<T>(VBoxContainer root,string title) where T:struct,Enum
    {
        var choice=new OptionButton();
        foreach(var item in Enum.GetValues<T>())choice.AddItem(item.ToString(),Convert.ToInt32(item));
        root.AddChild(GameControls.Text(title,14));root.AddChild(choice);return choice;
    }
    internal static SpinBox Number(VBoxContainer root,string title,double min,double max,double value,double step=1)
    {
        var box=new SpinBox{MinValue=min,MaxValue=max,Value=value,Step=step};
        root.AddChild(GameControls.Text(title,14));root.AddChild(box);return box;
    }
    internal static void Regions(OptionButton choice,IEnumerable<string> regions,string selected)
    {
        choice.Clear();
        var values=regions.Distinct(StringComparer.Ordinal).ToArray();
        foreach(var value in values)choice.AddItem(value=="*"?"Entire body":value);
        choice.Select(Math.Max(0,Array.IndexOf(values,selected)));
    }
    internal static string Region(OptionButton choice)
    {
        var value=choice.GetItemText(choice.Selected);
        return value=="Entire body"?"*":value;
    }
}

internal sealed class LimbTopologyControls
{
    internal VBoxContainer Root {get;}=GameControls.Stack(5);
    private readonly SpinBox _digits;
    private readonly OptionButton _stance,_foot;
    internal event Action? Changed;
    internal LimbTopologyControls(string name)
    {
        Root.AddChild(GameControls.Text(name,16,GameTheme.Gold));
        _digits=CreatureControlChoices.Number(Root,"Hand digits (including thumb)",3,5,5);
        _stance=CreatureControlChoices.EnumChoice<HumanoidStance>(Root,"Stance");
        _foot=CreatureControlChoices.EnumChoice<HumanoidFootForm>(Root,"Foot form");
        _digits.ValueChanged+=_=>Changed?.Invoke();_stance.ItemSelected+=_=>Changed?.Invoke();_foot.ItemSelected+=_=>Changed?.Invoke();
    }
    internal HumanoidLimbTopology Value=>new((int)_digits.Value,(HumanoidStance)_stance.GetSelectedId(),(HumanoidFootForm)_foot.GetSelectedId());
    internal void Set(HumanoidLimbTopology p){_digits.Value=p.HandDigits;_stance.Select((int)p.Stance);_foot.Select((int)p.Foot);}
}

internal sealed class CurveAttachmentControls
{
    internal VBoxContainer Root {get;}=GameControls.Stack(5);
    private readonly CheckBox _enabled=new(){Text="Enabled"};
    private readonly BodySliderGroup _shape=new(new[]{"Length","Thickness","Curvature","Ridges"}.Select(n=>new BodySliderSpec(n)));
    private readonly OptionButton? _horn;
    internal event Action? Changed;
    internal CurveAttachmentControls(string title,bool horn=false)
    {
        Root.AddChild(GameControls.Text(title,16,GameTheme.Gold));Root.AddChild(_enabled);
        if(horn){_horn=CreatureControlChoices.EnumChoice<HornForm>(Root,"Horn profile");_horn.Select((int)HornForm.Ram);_horn.ItemSelected+=_=>Changed?.Invoke();}
        Root.AddChild(_shape.Root);_shape.Root.Visible=false;
        _enabled.Toggled+=v=>{_shape.Root.Visible=v;Changed?.Invoke();};_shape.Changed+=()=>Changed?.Invoke();
    }
    internal CurvedAttachmentSettings Value
    {
        get{var v=_shape.Values;return new(_enabled.ButtonPressed,v[0],v[1],v[2],v[3]);}
    }
    internal HornSettings Horn=>new(Value,(HornForm)(_horn?.GetSelectedId()??(int)HornForm.Ram));
    internal void Set(CurvedAttachmentSettings p){_enabled.SetPressedNoSignal(p.Enabled);_shape.Root.Visible=p.Enabled;_shape.Set([p.Length,p.Thickness,p.Curvature,p.Ridge]);}
    internal void Set(HornSettings p){Set(p.Shape);_horn?.Select((int)p.Form);}
}

internal sealed class SurfaceAttachmentControls
{
    internal VBoxContainer Root {get;}=GameControls.Stack(5);
    private readonly CheckBox _enabled=new(){Text="Enabled"};
    private readonly SpinBox _count;
    private readonly OptionButton _region=new();
    private readonly BodySliderGroup _shape=new(new[]{new BodySliderSpec("Size"),new BodySliderSpec("Thickness")});
    internal event Action? Changed;
    internal SurfaceAttachmentControls(string title)
    {
        Root.AddChild(GameControls.Text(title,16,GameTheme.Gold));Root.AddChild(_enabled);
        _count=CreatureControlChoices.Number(Root,"Maximum count",0,128,24);
        CreatureControlChoices.Regions(_region,CreatureSurfaceRegions.For(CreatureTopology.Humanoid).Where(r=>
            r=="*"||Enum.GetNames<BodySectionId>().Contains(r)),"*");
        Root.AddChild(_region);Root.AddChild(_shape.Root);
        _enabled.Toggled+=_=>Changed?.Invoke();_count.ValueChanged+=_=>Changed?.Invoke();
        _region.ItemSelected+=_=>Changed?.Invoke();_shape.Changed+=()=>Changed?.Invoke();
    }
    internal SurfaceAttachmentSettings Value
    {
        get{var v=_shape.Values;return new(_enabled.ButtonPressed,(int)_count.Value,v[0],v[1],CreatureControlChoices.Region(_region));}
    }
    internal void Set(SurfaceAttachmentSettings p)
    {
        _enabled.SetPressedNoSignal(p.Enabled);_count.SetValueNoSignal(p.Count);_shape.Set([p.Size,p.Thickness]);
        for(var i=0;i<_region.ItemCount;i++)if(_region.GetItemText(i)==(p.Region=="*"?"Entire body":p.Region)){_region.Select(i);break;}
    }
}
