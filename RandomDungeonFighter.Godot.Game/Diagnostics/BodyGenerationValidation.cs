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
            var expectedTabs=new[]{"General","Head","Torso","Arms","Hands","Pelvis","Legs","Feet","Hair","Pose","Diagnostics","Arachnid"};
            if(tabs.GetTabCount()!=expectedTabs.Length||
                expectedTabs.Where((name,i)=>tabs.GetTabTitle(i)!=name).Any())
                throw new InvalidOperationException("Existing Body Generation controls not grouped correctly.");
            var skeleton=screen.FindChild("BodySkeleton",true,false) as Skeleton3D
                ??throw new InvalidOperationException("Upper-body preview did not create its native skeleton.");
            if(skeleton.GetBoneCount()!=25||skeleton.GetChildren().OfType<MeshInstance3D>().Count()!=15)
                throw new InvalidOperationException("Full-body preview geometry is missing.");
            tabs.CurrentTab=6;
            var legSlider=Descendants<HSlider>(tabs.GetChild(6)).FirstOrDefault()
                ??throw new InvalidOperationException("Leg morph controls missing.");
            var originalKnee=skeleton.GetBoneRest((int)BodyBoneId.LeftTibia).Origin.Y;
            legSlider.Value=.85;
            var changed=screen.FindChild("BodySkeleton",true,false) as Skeleton3D
                ??throw new InvalidOperationException("Leg morph did not rebuild native rig.");
            if(changed.GetBoneRest((int)BodyBoneId.LeftTibia).Origin.Y>=originalKnee-.01f)
                throw new InvalidOperationException("Leg length slider did not change native rest pivot.");
            for(var i=0;i<tabs.GetTabCount();i++)if(!tabs.IsTabHidden(i))tabs.CurrentTab=i;
            VerifyPlanSwitch(screen,tabs);
            RemoveChild(screen);screen.Free();
            await VerifyUpperBodyRig(false);
            await VerifyUpperBodyRig(true);
            await VerifyArachnidRig();
            await VerifyUpperBodyCrowd(false);
            await VerifyUpperBodyCrowd(true);
            var metric=model.Benchmark(200,42);
            GD.Print($"BODY_GENERATION_METRIC count=200 cpu_ms={metric.Milliseconds:F3} allocated_bytes={metric.Bytes} checksum={metric.Checksum:F5}");
            GD.Print("BODY_GENERATION_PASS");GetTree().Quit(0);
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
        finally{if(path is not null&&System.IO.File.Exists(path))System.IO.File.Delete(path);}
    }
    private static void VerifyPlanSwitch(Control screen,TabContainer tabs)
    {
        var selector=screen.FindChild("BodyPlanSelector",true,false) as OptionButton
            ??throw new InvalidOperationException("Body plan selector missing.");
        selector.Select(1);selector.EmitSignal(OptionButton.SignalName.ItemSelected,1);
        if(tabs.IsTabHidden(11)||!tabs.IsTabHidden(1)||!tabs.IsTabHidden(6))
            throw new InvalidOperationException("Arachnid tabs did not adapt.");
        var spider=screen.FindChild("ArachnidPreview",true,false) as Node3D
            ??throw new InvalidOperationException("Arachnid preview missing.");
        var skeleton=spider.FindChild("BodySkeleton",true,false) as Skeleton3D
            ??throw new InvalidOperationException("Arachnid native skeleton missing.");
        if(skeleton.GetBoneCount()!=70||!spider.Visible)
            throw new InvalidOperationException("Default arachnid native rig incomplete.");
        tabs.CurrentTab=11;
        var slider=Descendants<HSlider>(tabs.GetChild(11)).First();
        slider.Value=.8;
        var changed=spider.FindChild("BodySkeleton",true,false) as Skeleton3D;
        if(changed is null||ReferenceEquals(changed,skeleton))
            throw new InvalidOperationException("Arachnid morphology did not rebuild native rig.");
        selector.Select(0);selector.EmitSignal(OptionButton.SignalName.ItemSelected,0);
        if(spider.Visible||!tabs.IsTabHidden(11)||tabs.IsTabHidden(6))
            throw new InvalidOperationException("Humanoid plan did not restore.");
        selector.Select(1);selector.EmitSignal(OptionButton.SignalName.ItemSelected,1);
        if(Math.Abs(slider.Value-.8)>.001)
            throw new InvalidOperationException("Arachnid settings were not retained.");
    }

    private async Task VerifyArachnidRig()
    {
        var spider=new ArachnidPreview(new StandardMaterial3D());
        AddChild(spider.Root);
        try
        {
            spider.Configure(ArachnidParameters.Neutral);
            var g=spider.Geometry!;
            foreach(var motion in Enum.GetValues<ArachnidMotion>())
            {
                spider.Pose(motion,.37f);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var skin=g.Geometry.Skeleton.SkinMatrices(ArachnidPoses.Rotations(g,motion,.37f));
                foreach(var s in g.Geometry.Sections)
                {
                    var baked=spider.Binding!.Instances[s.Index].BakeMeshFromCurrentSkeletonPose()
                        ??throw new InvalidOperationException("Arachnid native skin bake failed.");
                    var actual=baked.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    if(actual.Length!=s.Mesh.Vertices.Count)throw new InvalidOperationException("Arachnid skin count differs.");
                    for(var i=0;i<actual.Length;i++)
                    {
                        var p=s.Weights[i].Position(s.Mesh.Vertices[i],skin);
                        if(actual[i].DistanceTo(new Vector3(p.X,p.Y,p.Z))>.002f)
                            throw new InvalidOperationException($"Arachnid native parity failed: {s.Name} {i}.");
                    }
                }
            }
            GD.Print("ARACHNID_RIG_PASS");
        }
        finally{RemoveChild(spider.Root);spider.Root.Free();}
    }

    private static IEnumerable<T> Descendants<T>(Node node) where T:Node
    {
        foreach(var child in node.GetChildren())
        {
            if(child is T match)yield return match;
            foreach(var descendant in Descendants<T>(child))yield return descendant;
        }
    }

    private async Task VerifyUpperBodyRig(bool fullBody)
    {
        var geometry=new UpperBodyModel().Generate(UpperBodyParameters.Neutral with
            {Lower=fullBody?LowerBodyParameters.Neutral:null});
        var rig=new UpperBodyNativeRig(new StandardMaterial3D());
        AddChild(rig.Root);
        try
        {
            rig.Rebuild(geometry);
            var poses=new[]{UpperBodyPosePreset.Neutral,UpperBodyPosePreset.Flex,UpperBodyPosePreset.Reach}
                .Select(UpperBodyPose.Preset).ToList();
            if(fullBody)poses.AddRange(Enum.GetValues<LowerBodyMotion>().Select(m=>LowerBodyPoses.Sample(m,.37f)));
            foreach(var pose in poses)
            {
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

    private async Task VerifyUpperBodyCrowd(bool fullBody)
    {
        var crowd=new UpperBodyCrowdPreview();
        AddChild(crowd.Root);
        crowd.Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        try
        {
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("BODY_CROWD_PREPARE "+crowd.Prepare(1,42,HairDetail.Combat,fullBody));
            var report=await crowd.Compare();
            GD.Print("BODY_CROWD_METRIC "+report);
        }
        finally{RemoveChild(crowd.Root);crowd.Root.Free();}
    }

}
