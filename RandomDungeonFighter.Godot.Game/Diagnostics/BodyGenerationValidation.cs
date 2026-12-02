using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;
using RandomDungeonFighter.Godot.Game.Application;

namespace RandomDungeonFighter.Godot.Game.Diagnostics;

/// <summary>Native test for actual mesh construction, baked blend parity, imported
/// geometry round-trip and screen lifecycle; isolated from saved game state.</summary>
public partial class BodyGenerationValidation : Node
{
    public override void _Ready()
    {
        string? path=null;
        try
        {
            var model=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
            var instance=new MeshInstance3D{Mesh=HeadMeshAdapter.Native(model)};
            AddChild(instance);
            if(instance.GetBlendShapeCount()!=5)throw new InvalidOperationException("Native targets missing.");
            foreach(var p in new[]{HeadParameters.Neutral,new HeadParameters(0,0,0,0,0,0),new HeadParameters(1,1,1,1,1,1),new HeadParameters(.4f,.3f,.8f,.2f,.9f,.6f)})
            {
                HeadMeshAdapter.ApplyNative(instance,p);
                var baked=instance.BakeMeshFromCurrentBlendShapeMix()??throw new InvalidOperationException("Unable to bake native morph.");
                var actual=baked.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var expected=model.Direct(p);
                if(actual.Length!=expected.Length||actual.Select((v,i)=>new System.Numerics.Vector3(v.X,v.Y,v.Z)-expected[i]).Any(v=>v.Length()>.001f))
                    throw new InvalidOperationException("Native morph position parity failed.");
            }
            var source=new Node3D();AddChild(source);
            source.AddChild(new MeshInstance3D{Mesh=HeadMeshAdapter.Direct(model,HeadParameters.Neutral)});
            var document=new GltfDocument();var state=new GltfState();
            path=Path.Combine(Path.GetTempPath(),"rdf-head-"+Guid.NewGuid().ToString("N")+".glb");
            if(document.AppendFromScene(source,state)!=Error.Ok||document.WriteToFilesystem(state,path)!=Error.Ok)
                throw new InvalidOperationException("Fixture GLB export failed.");
            var imported=HeadGlbImporter.Load(path,0).Mesh;
            var importedModel=new HeadMorphModel(imported,HeadLandmarks.Default,true);
            if(imported.TriangleCount!=model.Source.TriangleCount||importedModel.Blend(HeadParameters.Neutral).Zip(imported.Vertices).Any(v=>System.Numerics.Vector3.Distance(v.First,v.Second)>.00001f))
                throw new InvalidOperationException("GLB geometry roundtrip failed.");
            var screen=BodyGenerationRoute.Create(()=>{});AddChild(screen);
            var tabs=screen.FindChild("BodyGenerationTabs",true,false) as TabContainer
                ??throw new InvalidOperationException("Body Generation tabs missing.");
            var expectedTabs=new[]{"General","Head","Hair","Diagnostics"};
            if(tabs.GetTabCount()!=expectedTabs.Length||
                expectedTabs.Where((name,i)=>tabs.GetTabTitle(i)!=name).Any())
                throw new InvalidOperationException("Existing Body Generation controls not grouped correctly.");
            for(var i=0;i<tabs.GetTabCount();i++)tabs.CurrentTab=i;
            RemoveChild(screen);screen.Free();
            var metric=model.Benchmark(200,42);
            GD.Print($"BODY_GENERATION_METRIC count=200 cpu_ms={metric.Milliseconds:F3} allocated_bytes={metric.Bytes} checksum={metric.Checksum:F5}");
            GD.Print("BODY_GENERATION_PASS");GetTree().Quit(0);
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
        finally{if(path is not null&&System.IO.File.Exists(path))System.IO.File.Delete(path);}
    }
}
