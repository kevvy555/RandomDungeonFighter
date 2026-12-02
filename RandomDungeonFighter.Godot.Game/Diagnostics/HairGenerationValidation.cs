using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

namespace RandomDungeonFighter.Godot.Game.Diagnostics;

public partial class HairGenerationValidation : Node
{
    public override async void _Ready()
    {
        try
        {
            var model=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
            var settings=HairSettings.Preset(HairPreset.FullFur);
            var roots=new HairFollicles(model.Source).Generate(model.Landmarks,settings,HairDetail.Combat);
            var cards=new HairCards(model.Basis,model.Blend(HeadParameters.Neutral),roots,settings,HairDetail.Combat);
            var data=cards.Build();var adapter=new HairMeshAdapter();var mesh=adapter.Upload(data);
            if(mesh is null||mesh.GetSurfaceCount()!=1||mesh.SurfaceGetArrayIndexLen(0)!=data.Indices.Length)
                throw new InvalidOperationException("Hair native upload failed.");
            var crowd=new HairCrowdPreview();
            AddChild(crowd.Root);
            crowd.Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("HAIR_CROWD_PREP "+crowd.Prepare(50,42,HairDetail.Combat,settings));
            GD.Print("HAIR_CROWD_STATIC "+await crowd.Compare(false));
            GD.Print("HAIR_CROWD_MOTION "+await crowd.Compare(true));
            GD.Print("HAIR_GENERATION_PASS");
            GetTree().Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
