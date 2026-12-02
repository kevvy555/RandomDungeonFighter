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
        var views=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        views.AddChild(preview.Root);views.AddChild(crowd.Root);crowd.Root.Hide();
        var hair=new HairGenerationControls(preview.ConfigureHair,(count,seed,detail,settings)=>{
            var result=crowd.Prepare(count,seed,detail,settings);
            preview.Root.Hide();crowd.Root.Show();return result;
        },crowd.Compare,()=>{crowd.Clear();crowd.Root.Hide();preview.Root.Show();},crowd.SetHairVisible);
        var bodyHair=new BodyHairGenerationControls(preview.ConfigureBodyHair);
        hair.Root.AddChild(bodyHair.Root);
        var upper=new UpperBodyGenerationControls(preview.ConfigureBody,preview.ConfigurePose,preview.ShowSkeleton,preview.SetBodyView);
        return new BodyGenerationScreen(views,preview.Refresh,preview.Load,preview.ResetSource,preview.Benchmark,back,hair.Root,upper).Root;
    }
}
