using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public sealed class UpperBodyCrowdControls
{
    public VBoxContainer Root {get;}=GameControls.Stack(6);
    private readonly Label _status=GameControls.Text("",14);
    private readonly OptionButton _count=new(),_detail=new();
    private readonly SpinBox _seed=new(){MinValue=0,MaxValue=int.MaxValue,Step=1,Value=42};
    private bool _busy;

    public UpperBodyCrowdControls(Func<int,int,HairDetail,string> prepare,Func<Task<string>> compare,Action back)
    {
        Root.AddChild(GameControls.Text("Upper-body crowd benchmark",19,GameTheme.Gold));
        foreach(var n in new[]{1,10,50,100,200})_count.AddItem($"{n} upper bodies",n);
        _count.Select(2);Root.AddChild(_count);
        foreach(var detail in Enum.GetValues<HairDetail>())_detail.AddItem(detail.ToString(),(int)detail);
        _detail.Select((int)HairDetail.Combat);Root.AddChild(_detail);
        Root.AddChild(GameControls.Text("Seed",14));Root.AddChild(_seed);
        Root.AddChild(GameControls.ActionButton("Prepare upper-body crowd",()=>
        {
            if(_busy)return;
            try{_status.Text=prepare(_count.GetSelectedId(),(int)_seed.Value,(HairDetail)_detail.GetSelectedId());}
            catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
        }));
        Root.AddChild(GameControls.ActionButton("Compare static / posed and hair off / on",async ()=>
        {
            if(_busy)return;_busy=true;
            try
            {
                _status.Text="Measuring visible crowd...";
                var result=await compare();
                if(GodotObject.IsInstanceValid(Root)&&Root.IsInsideTree())_status.Text=result;
            }
            catch(Exception ex)
            {
                if(GodotObject.IsInstanceValid(Root)&&Root.IsInsideTree())_status.Text=ex.Message;
                GD.PushWarning(ex.ToString());
            }
            finally{_busy=false;}
        }));
        Root.AddChild(GameControls.ActionButton("Return to single body",()=>
        {
            if(_busy)return;
            try{back();}catch(Exception ex){_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
        }));
        _status.AutowrapMode=TextServer.AutowrapMode.WordSmart;Root.AddChild(_status);
    }
}
