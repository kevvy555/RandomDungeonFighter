using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

internal sealed class MonsterAttachmentControls
{
    internal VBoxContainer Root {get;}=GameControls.Stack(6);
    private readonly CurveAttachmentControls _leftHorn=new("Left horn",true),_rightHorn=new("Right horn",true);
    private readonly CurveAttachmentControls _leftClaw=new("Left claws"),_rightClaw=new("Right claws");
    private readonly CurveAttachmentControls _leftFang=new("Left fang"),_rightFang=new("Right fang");
    private readonly CurveAttachmentControls _leftTusk=new("Left tusk"),_rightTusk=new("Right tusk");
    private readonly SurfaceAttachmentControls _spikes=new("Surface spikes"),_plates=new("Anatomical plates");
    private readonly CheckBox _tail=new(){Text="Articulated tail"};
    private readonly SpinBox _tailSegments;
    private readonly BodySliderGroup _tailShape=new(new[]{"Length","Thickness","Bend"}.Select(n=>new BodySliderSpec(n)));
    private bool _editing;
    internal event Action? Changed;

    internal MonsterAttachmentControls()
    {
        foreach(var item in new[]{_leftHorn,_rightHorn,_leftClaw,_rightClaw,_leftFang,_rightFang,_leftTusk,_rightTusk})
        {Root.AddChild(item.Root);item.Changed+=Publish;}
        Root.AddChild(GameControls.ActionButton("Mirror left attachments to right",()=>
        {
            _rightHorn.Set(_leftHorn.Horn);_rightClaw.Set(_leftClaw.Value);_rightFang.Set(_leftFang.Value);_rightTusk.Set(_leftTusk.Value);Publish();
        }));
        Root.AddChild(_tail);_tailSegments=CreatureControlChoices.Number(Root,"Tail segments",3,20,8);
        Root.AddChild(_tailShape.Root);Root.AddChild(_spikes.Root);Root.AddChild(_plates.Root);
        _tail.Toggled+=_=>Publish();_tailSegments.ValueChanged+=_=>Publish();_tailShape.Changed+=Publish;
        _spikes.Changed+=Publish;_plates.Changed+=Publish;
        Root.AddChild(GameControls.ActionButton("Remove all attachments",()=>{Set(HumanoidAttachments.None);Publish();}));
    }

    internal HumanoidAttachments Value
    {
        get
        {
            var t=_tailShape.Values;
            return new(_leftHorn.Horn,_rightHorn.Horn,new(_tail.ButtonPressed,(int)_tailSegments.Value,t[0],t[1],t[2]),
                _leftClaw.Value,_rightClaw.Value,_leftFang.Value,_rightFang.Value,_leftTusk.Value,_rightTusk.Value,_spikes.Value,_plates.Value);
        }
    }
    internal void Set(HumanoidAttachments p)
    {
        _editing=true;
        try
        {
            _leftHorn.Set(p.LeftHorn);_rightHorn.Set(p.RightHorn);_leftClaw.Set(p.LeftClaws);_rightClaw.Set(p.RightClaws);
            _leftFang.Set(p.LeftFangs);_rightFang.Set(p.RightFangs);_leftTusk.Set(p.LeftTusks);_rightTusk.Set(p.RightTusks);
            _tail.SetPressedNoSignal(p.Tail.Enabled);_tailSegments.SetValueNoSignal(p.Tail.Segments);
            _tailShape.Set([p.Tail.Length,p.Tail.Thickness,p.Tail.Bend]);_spikes.Set(p.Spikes);_plates.Set(p.Plates);
        }
        finally{_editing=false;}
    }
    private void Publish(){if(!_editing)Changed?.Invoke();}
}
