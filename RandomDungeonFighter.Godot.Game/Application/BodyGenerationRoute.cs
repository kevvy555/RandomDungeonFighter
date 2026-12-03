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
        var extendedHair=false;
        void RefreshHumanoidHair()
        {
            if(spiderActive)return;
            var active=preview.MonsterActive;
            foreach(var child in hair.Root.GetChildren().OfType<Control>())
                if(child!=bodyHair.Root)child.Visible=!active;
            if(extendedHair!=active){extendedHair=active;bodyHair.SetTopology(CreatureTopology.Humanoid,active);}
        }
        var surface=new SurfaceGenerationControls(settings=>
        {
            var result=preview.ConfigureSurface(settings);RefreshHumanoidHair();return result;
        });
        var monster=new MonsterGenerationControls(options=>
        {
            var result=preview.ConfigureMonster(options with {Surface=surface.Settings});RefreshHumanoidHair();return result;
        },preview.ConfigureMonsterPose);
        monster.PresetApplied+=p=>
        {
            surface.SetSettings(p.Surface,false);
            bodyHair.SetSeed(p.Identity.Seed(CreatureSeedStream.Hair));
        };
        var arachnid=new ArachnidGenerationControls(preview.ConfigureArachnid,
            (motion,time,left,right)=>preview.Arachnid.Pose(motion,time,left,right),preview.ShowSkeleton);
        arachnid.TopologyChanged+=topology=>{bodyHair.SetTopology(topology);surface.SetTopology(topology);};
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
                if(child!=bodyHair.Root)child.Visible=!active&&!preview.MonsterActive;
            crowdMode.Select(active?1:0);
            if(!active){extendedHair=preview.MonsterActive;bodyHair.SetTopology(CreatureTopology.Humanoid,extendedHair);surface.SetTopology(CreatureTopology.Humanoid);}
        },monster,surface).Root;
    }
}
