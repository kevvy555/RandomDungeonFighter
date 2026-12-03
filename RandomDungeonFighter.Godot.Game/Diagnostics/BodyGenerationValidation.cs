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
            var expectedTabs=new[]{"General","Head","Torso","Arms","Hands","Pelvis","Legs","Feet","Hair","Pose","Diagnostics","Arachnid","Anatomy","Attachments","Surface","Snake Body","Snake Head","Snake Skin","Snake Extras","Snake Pose"};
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
            VerifySerpentineSwitch(screen,tabs);
            VerifyMonsterSwitch(screen,tabs);
            RemoveChild(screen);screen.Free();
            await VerifyUpperBodyRig(false);
            await VerifyUpperBodyRig(true);
            await VerifyArachnidRig();
            await VerifyMonsterRig();
            await VerifySerpentineRig();
            await VerifySerpentineCrowd();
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

    private static void VerifySerpentineSwitch(Control screen,TabContainer tabs)
    {
        var plan=screen.FindChild("BodyPlanSelector",true,false) as OptionButton
            ??throw new InvalidOperationException("Body plan selector missing.");
        void Select(OptionButton b,int i){b.Select(i);b.EmitSignal(OptionButton.SignalName.ItemSelected,i);}
        Select(plan,2);
        var snake=screen.FindChild("SerpentinePreview",true,false) as Node3D
            ??throw new InvalidOperationException("Snake preview missing.");
        if(!snake.Visible||Enumerable.Range(15,5).Any(tabs.IsTabHidden)||!tabs.IsTabHidden(11)||!tabs.IsTabHidden(1))
            throw new InvalidOperationException("Snake tabs did not adapt.");
        var skeleton=snake.FindChild("BodySkeleton",true,false) as Skeleton3D
            ??throw new InvalidOperationException("Snake skeleton missing.");
        if(skeleton.GetBoneCount()!=34)throw new InvalidOperationException("Default snake spine or face missing.");
        var length=Descendants<HSlider>(tabs.GetChild(15)).First();
        length.Value=6;
        if(ReferenceEquals(skeleton,snake.FindChild("BodySkeleton",true,false)))
            throw new InvalidOperationException("Snake morphology did not rebuild.");
        Select(plan,0);Select(plan,2);
        if(Math.Abs(length.Value-6)>.001)throw new InvalidOperationException("Snake settings were not retained.");
        var species=screen.FindChild("SerpentineSpeciesPreset",true,false) as OptionButton
            ??throw new InvalidOperationException("Snake preset selector missing.");
        var cobra=Enumerable.Range(0,species.ItemCount).Single(i=>species.GetItemId(i)==(int)SerpentinePreset.Cobra);
        Select(species,cobra);
        skeleton=snake.FindChild("BodySkeleton",true,false) as Skeleton3D
            ??throw new InvalidOperationException("Cobra skeleton missing.");
        if(skeleton.GetBoneCount()<=34||skeleton.FindChild("Hood_L",true,false) is not MeshInstance3D)
            throw new InvalidOperationException("Cobra preset hood missing.");
        Select(plan,1);
        if(snake.Visible||!tabs.IsTabHidden(15)||tabs.IsTabHidden(11))
            throw new InvalidOperationException("Arachnid plan did not restore.");
        GD.Print("SERPENTINE_UI_PASS");
    }

    private async Task VerifySerpentineRig()
    {
        var resources=new SerpentinePreviewResources();
        var snake=new SerpentinePreview(new StandardMaterial3D(),resources);
        var other=new SerpentinePreview(new StandardMaterial3D(),resources);
        AddChild(snake.Root);AddChild(other.Root);
        try
        {
            var p=SerpentinePresets.Create(SerpentinePreset.Cobra);
            snake.Configure(p);other.Configure(p);
            if(resources.Metrics.Hits<1||!ReferenceEquals(snake.Binding!.Instances[0].Mesh,other.Binding!.Instances[0].Mesh))
                throw new InvalidOperationException("Shared snake rest meshes were not reused.");
            var g=snake.Geometry!;
            var arrays=snake.Binding.Instances[0].Mesh!.SurfaceGetArrays(0);
            var count=g.Geometry.Section(0).Mesh.Vertices.Count;
            if(arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array().Length!=count||
                arrays[(int)Mesh.ArrayType.Tangent].AsFloat32Array().Length!=count*4)
                throw new InvalidOperationException("Snake skin UV or tangent arrays missing.");
            var head=g.Geometry.Sections.Single(s=>s.Name=="Head");
            var headInstance=snake.Binding.Instances[head.Index];
            if(headInstance.MaterialOverride is not ShaderMaterial headMaterial||
                snake.Binding.Instances[0].MaterialOverride is not ShaderMaterial bodyMaterial||
                !ReferenceEquals(headMaterial.Shader,bodyMaterial.Shader))
                throw new InvalidOperationException("Snake head and body do not use the shared procedural skin shader.");
            if(headInstance.Mesh!.SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV2].AsVector2Array().Length!=head.Mesh.Vertices.Count)
                throw new InvalidOperationException("Snake head rest attributes are missing.");
            var restMesh=snake.Binding.Instances[0].Mesh;
            snake.Configure(p with {MaterialOverrides=new CreatureMaterialSettings(
                SurfaceMaterialStyle.Preset(CreatureSurfaceMaterial.Chitin),[],42)});
            if(!ReferenceEquals(restMesh,snake.Binding.Instances[0].Mesh)||
                snake.Binding.Instances[0].MaterialOverride is not ShaderMaterial overrideMaterial||
                !ReferenceEquals(overrideMaterial.Shader,bodyMaterial.Shader))
                throw new InvalidOperationException("Regional snake material override changed geometry or shader ownership.");
            snake.Configure(p);
            foreach(var motion in Enum.GetValues<SerpentineMotion>())
            {
                snake.Pose(motion,.37f,30,12,.4f);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var skin=g.Geometry.Skeleton.SkinMatrices(SerpentinePoses.Rotations(g,motion,.37f,30,12,.4f));
                foreach(var part in g.Geometry.Sections)
                {
                    var baked=snake.Binding.Instances[part.Index].BakeMeshFromCurrentSkeletonPose()
                        ??throw new InvalidOperationException("Snake native skin bake failed.");
                    var actual=baked.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    if(actual.Length!=part.Mesh.Vertices.Count)throw new InvalidOperationException("Snake skin count differs.");
                    for(var i=0;i<actual.Length;i++)
                    {
                        var expected=part.Weights[i].Position(part.Mesh.Vertices[i],skin);
                        if(actual[i].DistanceTo(new Vector3(expected.X,expected.Y,expected.Z))>.002f)
                            throw new InvalidOperationException($"Snake native skin parity failed: {part.Name} {i}.");
                    }
                }
            }
            GD.Print("SERPENTINE_RIG_PASS");
        }
        finally{RemoveChild(snake.Root);snake.Root.Free();RemoveChild(other.Root);other.Root.Free();}
    }

    private async Task VerifySerpentineCrowd()
    {
        var crowd=new UpperBodyCrowdPreview();AddChild(crowd.Root);
        crowd.Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        try
        {
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("SERPENTINE_CROWD_PREPARE "+crowd.Prepare(10,42,HairDetail.Medium,true,CreatureCrowdKind.Serpentine));
            var report=await crowd.Compare();
            if(!report.Contains("Static serpentine")||!report.Contains("Animated serpentine"))
                throw new InvalidOperationException("Snake crowd phases missing.");
            GD.Print("SERPENTINE_CROWD_PASS "+report);
        }
        finally{RemoveChild(crowd.Root);crowd.Root.Free();}
    }

    private static void VerifyMonsterSwitch(Control screen,TabContainer tabs)
    {
        var plan=screen.FindChild("BodyPlanSelector",true,false) as OptionButton
            ??throw new InvalidOperationException("Body plan selector missing.");
        var species=screen.FindChild("HumanoidSpeciesPreset",true,false) as OptionButton
            ??throw new InvalidOperationException("Species preset selector missing.");
        void Select(OptionButton button,int index)
        {button.Select(index);button.EmitSignal(OptionButton.SignalName.ItemSelected,index);}
        Select(plan,0);
        var lava=Enumerable.Range(0,species.ItemCount).Single(i=>species.GetItemText(i)=="Lava daemon");
        Select(species,lava);
        var monster=screen.FindChild("HumanoidMonsterPreview",true,false) as Node3D
            ??throw new InvalidOperationException("Extended humanoid preview missing.");
        var skeleton=monster.FindChild("BodySkeleton",true,false) as Skeleton3D
            ??throw new InvalidOperationException("Daemon native skeleton missing.");
        if(!monster.Visible||skeleton.FindChild("Horns",true,false) is not MeshInstance3D||
            skeleton.FindChild("Plates",true,false) is not MeshInstance3D)
            throw new InvalidOperationException("Daemon preset did not generate attached anatomy.");
        if(skeleton.FindChild("Torso",true,false) is not MeshInstance3D torso||torso.MaterialOverride is not ShaderMaterial)
            throw new InvalidOperationException("Daemon surface material not bound.");
        tabs.CurrentTab=14;
        var layer=screen.FindChild("SurfaceNoiseLayer",true,false) as OptionButton
            ??throw new InvalidOperationException("Noise layer selector missing.");
        var count=layer.ItemCount;
        var add=Descendants<Button>(tabs.GetChild(14)).Single(b=>b.Text=="Add layer");
        add.EmitSignal(Button.SignalName.Pressed);
        if(layer.ItemCount!=count+1||monster.FindChild("BodySkeleton",true,false)==skeleton)
            throw new InvalidOperationException("Adding noise layer did not rebuild the creature.");
        Select(plan,1);
        if(monster.Visible||!tabs.IsTabHidden(12)||!tabs.IsTabHidden(13)||tabs.IsTabHidden(14))
            throw new InvalidOperationException("Extended tabs did not adapt to arachnid.");
        Select(plan,0);
        if(!monster.Visible||layer.ItemCount!=count+1||tabs.IsTabHidden(12))
            throw new InvalidOperationException("Humanoid species and noise state was not retained.");
        Select(species,0);
        if(monster.Visible)throw new InvalidOperationException("Standard human preview did not restore.");
        GD.Print("MONSTER_UI_PASS");
    }

    private async Task VerifyMonsterRig()
    {
        var monster=new HumanoidMonsterPreview(new StandardMaterial3D());
        AddChild(monster.Root);
        try
        {
            var parameters=HumanoidMonsterPresets.Create("gargoyle",new CreatureGenerationIdentity(42));
            var anatomy=parameters.Anatomy with {Left=parameters.Anatomy.Left with {Stance=HumanoidStance.Digitigrade}};
            parameters=parameters with {Anatomy=anatomy,Surface=parameters.Surface with
            {
                Materials=new CreatureMaterialSettings(SurfaceMaterialStyle.Preset(CreatureSurfaceMaterial.MoltenRock),[],42)
            }};
            monster.Configure(parameters);
            var g=monster.Geometry!;
            monster.ConfigureHair(BodyHairSettings.Preset(true,42),HairDetail.Combat,false);
            if(monster.Hair.RootCount==0||!g.Geometry.Skeleton.Bones.Any(b=>b.Name.StartsWith("Tail_")))
                throw new InvalidOperationException("Tail or displaced hair missing.");
            foreach(var pose in new[]{UpperBodyPose.Neutral,LowerBodyPoses.Sample(LowerBodyMotion.Walking,.37f)})
            {
                monster.Pose(pose,25,12);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var skin=g.Geometry.Skeleton.SkinMatrices(g.Rotations(pose,25,12));
                foreach(var part in g.Geometry.Sections)
                {
                    var instance=monster.Binding!.Instances[part.Index];
                    var baked=instance.BakeMeshFromCurrentSkeletonPose()
                        ??throw new InvalidOperationException("Extended native skin bake failed.");
                    var actual=baked.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    if(actual.Length!=part.Mesh.Vertices.Count)throw new InvalidOperationException("Extended skin count differs.");
                    for(var i=0;i<actual.Length;i++)
                    {
                        var p=part.Weights[i].Position(part.Mesh.Vertices[i],skin);
                        if(actual[i].DistanceTo(new Vector3(p.X,p.Y,p.Z))>.002f)
                            throw new InvalidOperationException($"Extended native parity failed: {part.Name} {i}.");
                    }
                    var original=instance.Mesh!.SurfaceGetArrays(0);
                    var uv=original[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    var uv2=original[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                    var field=g.Surface.Fields[part.Index];
                    if(uv.Length!=actual.Length||uv2.Length!=actual.Length)
                        throw new InvalidOperationException("Rest material attributes missing.");
                    for(var i=0;i<actual.Length;i++)
                    {
                        var rest=field.RestCoordinates[i];
                        if(uv[i].DistanceTo(new Vector2(rest.X,rest.Y))>.001f||
                            uv2[i].DistanceTo(new Vector2(rest.Z,field.CellularCrackMask[i]))>.001f)
                            throw new InvalidOperationException("Baked material attributes differ.");
                    }
                }
            }
            GD.Print("MONSTER_RIG_PASS");
        }
        finally{RemoveChild(monster.Root);monster.Root.Free();}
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
