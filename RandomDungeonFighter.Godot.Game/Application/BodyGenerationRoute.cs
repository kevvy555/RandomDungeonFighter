using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using Godot;
using RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Screens;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Composition boundary for the isolated POC.</summary>
public static class BodyGenerationRoute
{
    public static Control Create(Action back)
    {
        var preview=new HeadGenerationPreview();
        var crowd=new HairCrowdPreview();
        var bodies=new UpperBodyCrowdPreview();
        var views=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        views.AddChild(preview.Root);views.AddChild(crowd.Root);crowd.Root.Hide();
        views.AddChild(bodies.Root);bodies.Root.Hide();
        var hair=new HairGenerationControls(preview.ConfigureHair,(count,seed,detail,settings)=>{
            bodies.Clear();bodies.Root.Hide();
            var result=crowd.Prepare(count,seed,detail,settings);
            preview.Root.Hide();crowd.Root.Show();return result;
        },crowd.Compare,()=>{crowd.Clear();crowd.Root.Hide();preview.Root.Show();},crowd.SetHairVisible);
        var spiderActive=false;
        var bodyHair=new BodyHairGenerationControls((settings,detail,moving)=>spiderActive?
            preview.Arachnid.ConfigureHair(settings,detail,moving):preview.ConfigureBodyHair(settings,detail,moving));
        hair.Root.AddChild(bodyHair.Root);
        var upper=new UpperBodyGenerationControls(preview.ConfigureBody,preview.ConfigurePose,preview.ShowSkeleton,preview.SetBodyView);
        var arachnid=new ArachnidGenerationControls(preview.ConfigureArachnid,
            (motion,time,left,right)=>preview.Arachnid.Pose(motion,time,left,right),preview.ShowSkeleton);
        arachnid.TopologyChanged+=bodyHair.SetTopology;
        arachnid.FurPreset+=bodyHair.SetFurPreset;
        var crowdMode=new OptionButton();
        foreach(var kind in Enum.GetValues<CreatureCrowdKind>())crowdMode.AddItem(kind.ToString(),(int)kind);
        upper.Diagnostics.AddChild(crowdMode);
        var bodyCrowd=new UpperBodyCrowdControls((count,seed,detail)=>
        {
            crowd.Clear();crowd.Root.Hide();
            var result=bodies.Prepare(count,seed,detail,true,(CreatureCrowdKind)crowdMode.GetSelectedId());
            preview.Root.Hide();bodies.Root.Show();return result;
        },bodies.Compare,()=>{bodies.Clear();bodies.Root.Hide();preview.Root.Show();});
        upper.Diagnostics.AddChild(bodyCrowd.Root);
        return new BodyGenerationScreen(views,preview.Refresh,preview.Load,preview.ResetSource,preview.Benchmark,back,hair.Root,upper,arachnid,active=>
        {
            bodies.Clear();crowd.Clear();bodies.Root.Hide();crowd.Root.Hide();preview.Root.Show();
            spiderActive=active;preview.SelectArachnid(active);
            foreach(var child in hair.Root.GetChildren().OfType<Control>())
                if(child!=bodyHair.Root)child.Visible=!active;
            crowdMode.Select(active?1:0);
            if(!active)bodyHair.SetTopology(CreatureTopology.Humanoid);
        }).Root;
    }
}
