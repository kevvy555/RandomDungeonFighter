using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;
using RandomDungeonFighter.Godot.Game.Application;

namespace RandomDungeonFighter.Godot.Game.Diagnostics;

/// <summary>Native test for actual mesh construction, baked blend parity, imported
/// geometry round-trip and screen lifecycle; isolated from saved game state.</summary>
public partial class BodyGenerationValidation : Node
{
    public override async void _Ready()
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
            var expectedTabs=new[]{"General","Head","Torso","Arms","Hands","Hair","Pose","Diagnostics"};
            if(tabs.GetTabCount()!=expectedTabs.Length||
                expectedTabs.Where((name,i)=>tabs.GetTabTitle(i)!=name).Any())
                throw new InvalidOperationException("Existing Body Generation controls not grouped correctly.");
            var skeleton=screen.FindChild("BodySkeleton",true,false) as Skeleton3D
                ??throw new InvalidOperationException("Upper-body preview did not create its native skeleton.");
            if(skeleton.GetBoneCount()!=16||skeleton.GetChildren().OfType<MeshInstance3D>().Count()!=8)
                throw new InvalidOperationException("Upper-body preview geometry is missing.");
            for(var i=0;i<tabs.GetTabCount();i++)tabs.CurrentTab=i;
            RemoveChild(screen);screen.Free();
            await VerifyUpperBodyRig();
            await VerifyUpperBodyCrowd();
            var metric=model.Benchmark(200,42);
            GD.Print($"BODY_GENERATION_METRIC count=200 cpu_ms={metric.Milliseconds:F3} allocated_bytes={metric.Bytes} checksum={metric.Checksum:F5}");
            GD.Print("BODY_GENERATION_PASS");GetTree().Quit(0);
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
        finally{if(path is not null&&System.IO.File.Exists(path))System.IO.File.Delete(path);}
    }
    private async Task VerifyUpperBodyRig()
    {
        var geometry=new UpperBodyModel().Generate(UpperBodyParameters.Neutral);
        var rig=new UpperBodyNativeRig(new StandardMaterial3D());
        AddChild(rig.Root);
        try
        {
            rig.Rebuild(geometry);
            foreach(var preset in new[]{UpperBodyPosePreset.Neutral,UpperBodyPosePreset.Flex,UpperBodyPosePreset.Reach})
            {
                var pose=UpperBodyPose.Preset(preset);
                rig.SetPose(pose);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var expected=geometry.Skeleton.SkinMatrices(pose.Rotations(geometry.Skeleton));
                foreach(var section in rig.CurrentGeometry.Sections)
                {
                    var baked=rig.Instances[section.Id].BakeMeshFromCurrentSkeletonPose()
                        ??throw new InvalidOperationException("Native body skin bake failed.");
                    var actual=baked.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    if(actual.Length!=section.Mesh.Vertices.Count)
                        throw new InvalidOperationException("Native body skin count differs.");
                    for(var i=0;i<actual.Length;i++)
                    {
                        var p=section.Weights[i].Position(section.Mesh.Vertices[i],expected);
                        if(actual[i].DistanceTo(new Vector3(p.X,p.Y,p.Z))>.002f)
                            throw new InvalidOperationException($"Native body skin parity failed: {section.Id} {i}.");
                    }
                }
            }
        }
        finally{RemoveChild(rig.Root);rig.Root.Free();}
    }

    private async Task VerifyUpperBodyCrowd()
    {
        var crowd=new UpperBodyCrowdPreview();
        AddChild(crowd.Root);
        crowd.Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        try
        {
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("BODY_CROWD_PREPARE "+crowd.Prepare(1,42,HairDetail.Combat));
            var report=await crowd.Compare();
            GD.Print("BODY_CROWD_METRIC "+report);
        }
        finally{RemoveChild(crowd.Root);crowd.Root.Free();}
    }

}
