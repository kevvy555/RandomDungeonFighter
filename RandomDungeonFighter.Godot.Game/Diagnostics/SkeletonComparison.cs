using Godot;
using System.Diagnostics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using EntityId=RandomDungeonFighter.CoreGameEngine.Items.Common.EntityId;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.Game.Diagnostics;

/// <summary>Isolated native runtime experiment. Never registered in gameplay.</summary>
public partial class SkeletonComparison : Node3D
{
    private sealed class Pair
    {
        public Node3D Hierarchy {get;}=new();
        public Skeleton3D Skeleton {get;}=new();
        public Node3D SkeletonRoot {get;}=new();
        public Dictionary<EntityId,(Node3D Joint,MeshInstance3D Mesh,int Bone,BoneAttachment3D Attachment,MeshInstance3D BoneMesh)> Parts {get;}=new();
        public List<(Node3D JointAnchor,Node3D BoneAnchor)> GripAnchors {get;}=new();
    }

    public override async void _Ready()
    {
        try
        {
            var store=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(store);
            foreach(var species in store.AllSpecies)
                await CompareSpecies(species);
            await CompareCrowd(store.AllSpecies.Single(s=>s.SpeciesId=="human"),32);
            GD.Print("SKELETON_COMPARISON_PASS");
            GetTree().Quit(0);
        }
        catch(Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task CompareSpecies(SpeciesDefinition species)
    {
        var creature=new Character {SpeciesId=species.SpeciesId};
        creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var pair=Build(layout);
        var snapshots=SampleSequence(creature,layout,species);
        foreach(var snapshot in snapshots)await Compare(pair,snapshot);
        var severed=creature.BodyParts.FirstOrDefault(p=>p.PartType==BodyPartType.UpperArm);
        if(severed is not null)
        {
            severed.IsSevered=true;
            await Compare(pair,Sample(creature,layout,species,4));
            severed.IsSevered=false;
        }
        var nodeCost=await Measure(i=>ApplyHierarchy(pair,snapshots[i%snapshots.Length]));
        var boneCost=await Measure(i=>ApplySkeleton(pair,snapshots[i%snapshots.Length]));
        GD.Print($"SKELETON_METRIC {species.SpeciesId} parts={layout.Parts.Count} hierarchy_nodes={2*layout.Parts.Count+1+pair.GripAnchors.Count} skeleton_nodes={2*layout.Parts.Count+2+pair.GripAnchors.Count} hierarchy_submit_ms={nodeCost.SubmitMilliseconds:F3} skeleton_submit_ms={boneCost.SubmitMilliseconds:F3} hierarchy_frame_wall_ms={nodeCost.FrameMilliseconds:F3} skeleton_frame_wall_ms={boneCost.FrameMilliseconds:F3} hierarchy_submit_alloc={nodeCost.Bytes} skeleton_submit_alloc={boneCost.Bytes}");
        Destroy(pair);
    }

    private void Destroy(Pair pair)
    {
        RemoveChild(pair.Hierarchy);pair.Hierarchy.Free();
        RemoveChild(pair.SkeletonRoot);pair.SkeletonRoot.Free();
    }

    private async Task CompareCrowd(SpeciesDefinition species,int count)
    {
        var creature=new Character{SpeciesId=species.SpeciesId};
        creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var samples=SampleSequence(creature,layout,species);
        var pairs=Enumerable.Range(0,count).Select(_=>Build(layout)).ToArray();
        var node=await Measure(phase=>{
            for(var i=0;i<pairs.Length;i++)ApplyHierarchy(pairs[i],samples[(phase+i)%samples.Length]);
        });
        var bone=await Measure(phase=>{
            for(var i=0;i<pairs.Length;i++)ApplySkeleton(pairs[i],samples[(phase+i)%samples.Length]);
        });
        // Both adapters now hold the last measured pose for each actor.
        // Check the actual propagated crowd state without resubmitting poses.
        for(var i=0;i<pairs.Length;i++)Verify(pairs[i],samples[(BenchmarkIterations-1+i)%samples.Length]);
        GD.Print($"SKELETON_CROWD actors={count} hierarchy_submit_ms={node.SubmitMilliseconds:F3} skeleton_submit_ms={bone.SubmitMilliseconds:F3} hierarchy_frame_wall_ms={node.FrameMilliseconds:F3} skeleton_frame_wall_ms={bone.FrameMilliseconds:F3} hierarchy_submit_alloc={node.Bytes} skeleton_submit_alloc={bone.Bytes}");
        foreach(var pair in pairs)Destroy(pair);
    }

    private static PhysicalRigSnapshot[] SampleSequence(Character creature,CreatureRigLayout layout,SpeciesDefinition species)
    {
        var samples=new List<PhysicalRigSnapshot>
        {
            PhysicalRigSnapshot.Create(creature,layout,species,null,nativePose:new NativeCreaturePose())
        };
        var gait=new NativeGaitPlayer(layout,new WalkTuning());
        for(var i=0;i<16;i++)
        {
            var native=gait.Step(new CreatureMotionFrame(.0625f,9,true));
            samples.Add(PhysicalRigSnapshot.Create(creature,layout,species,null,gait.GroundContact,nativePose:native));
        }
        for(var i=0;i<8;i++)samples.Add(Sample(creature,layout,species,i));
        return samples.ToArray();
    }

    private Pair Build(CreatureRigLayout layout)
    {
        var pair=new Pair();
        AddChild(pair.Hierarchy);AddChild(pair.SkeletonRoot);
        pair.SkeletonRoot.AddChild(pair.Skeleton);
        var unitMesh=new BoxMesh{Size=Vector3.One};
        foreach(var part in layout.Parts)
        {
            var joint=new Node3D{Position=V(part.Pivot)};
            var parent=part.ParentId is { } id?pair.Parts[id].Joint:pair.Hierarchy;
            parent.AddChild(joint);
            var mesh=new MeshInstance3D{Mesh=unitMesh,Position=V(part.MeshCenter),Scale=V(part.Size)};
            joint.AddChild(mesh);
            var bone=pair.Skeleton.AddBone("part_"+part.Part.ComponentId.Value.ToString("N"));
            if(part.ParentId is { } p)pair.Skeleton.SetBoneParent(bone,pair.Parts[p].Bone);
            pair.Skeleton.SetBoneRest(bone,new Transform3D(Basis.Identity,V(part.Pivot)));
            var attachment=new BoneAttachment3D{BoneName=pair.Skeleton.GetBoneName(bone)};
            pair.Skeleton.AddChild(attachment);
            var boneMesh=new MeshInstance3D{Mesh=unitMesh,Position=V(part.MeshCenter),Scale=V(part.Size)};
            attachment.AddChild(boneMesh);
            pair.Parts.Add(part.Part.ComponentId,(joint,mesh,bone,attachment,boneMesh));
            if(part.Part.PartType==BodyPartType.Hand)
            {
                // Representative rigid equipment attachment using the same
                // hand-local grip point on both adapters, with no new asset.
                var local=V(part.MeshCenter)+new Vector3(0,0,part.Size.Z*.5f);
                var a=new Node3D{Position=local};var b=new Node3D{Position=local};
                joint.AddChild(a);attachment.AddChild(b);
                pair.GripAnchors.Add((a,b));
            }
        }
        return pair;
    }

    private static PhysicalRigSnapshot Sample(Character creature,CreatureRigLayout layout,SpeciesDefinition species,int frame)
    {
        var pose=new NativeCreaturePose();
        foreach(var part in layout.Parts)
        {
            var phase=frame*MathF.PI/8+part.PoseIndex*MathF.PI;
            var angle=part.Part.PartType switch
            {
                BodyPartType.UpperArm=>new NativeJointAngles(MathF.Sin(phase),.12f,.2f),
                BodyPartType.LowerArm=>new NativeJointAngles(.65f+.5f*MathF.Sin(phase)),
                BodyPartType.UpperLeg=>new NativeJointAngles(.5f*MathF.Sin(phase)),
                BodyPartType.LowerLeg=>new NativeJointAngles(.5f+.4f*MathF.Cos(phase)),
                _=>default
            };
            pose.Set(part.Part.PartType,part.PoseIndex,angle);
        }
        return PhysicalRigSnapshot.Create(creature,layout,species,null,nativePose:pose);
    }

    private static void ApplyHierarchy(Pair pair,PhysicalRigSnapshot sample)
    {
        pair.Hierarchy.Position=V(sample.CenterOffset);
        foreach(var joint in sample.Joints)
        {
            var part=pair.Parts[joint.Layout.Part.ComponentId];
            part.Joint.Transform=Local(joint);
            part.Joint.Visible=joint.Visible;
        }
    }

    private static void ApplySkeleton(Pair pair,PhysicalRigSnapshot sample)
    {
        pair.SkeletonRoot.Position=V(sample.CenterOffset);
        foreach(var joint in sample.Joints)
        {
            var part=pair.Parts[joint.Layout.Part.ComponentId];
            var local=Local(joint);
            pair.Skeleton.SetBonePosePosition(part.Bone,local.Origin);
            pair.Skeleton.SetBonePoseRotation(part.Bone,local.Basis.GetRotationQuaternion());
            part.Attachment.Visible=joint.Visible;
        }
    }

    // BoneAttachment3D consumes the skeleton_updated signal, emitted in
    // Godot's deferred skeleton notification, not the synchronous bone
    // matrix calculation. Give the engine a full process-frame interval.
    private async Task CompletePoseFrame()
    {
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }

    private async Task Compare(Pair pair,PhysicalRigSnapshot sample)
    {
        ApplyHierarchy(pair,sample);ApplySkeleton(pair,sample);
        await CompletePoseFrame();
        Verify(pair,sample);
    }

    private static void Verify(Pair pair,PhysicalRigSnapshot sample)
    {
        foreach(var joint in sample.Joints)
        {
            var part=pair.Parts[joint.Layout.Part.ComponentId];
            var bone=pair.Skeleton.GlobalTransform*pair.Skeleton.GetBoneGlobalPose(part.Bone);
            var mesh=bone*new Transform3D(Basis.Identity.Scaled(V(joint.Layout.Size)),V(joint.Layout.MeshCenter));
            foreach(var point in new[]{N.Zero,N.UnitX*.5f,N.UnitY*.5f,N.UnitZ*.5f})
            {
                var expected=V(N.Transform(point,joint.MeshTransform));
                Check(part.Mesh.GlobalTransform*V(point),expected,"node/core");
                Check(mesh*V(point),expected,"bone/core");
                Check(part.BoneMesh.GlobalTransform*V(point),expected,"attachment/core");
            }
            if(part.Attachment.Visible!=joint.Visible||part.Joint.Visible!=joint.Visible)
                throw new InvalidOperationException("Visibility mismatch.");
        }
        foreach(var (node,bone) in pair.GripAnchors)
        {
            Check(node.GlobalPosition,bone.GlobalPosition,"grip anchor");
            Check(node.GlobalTransform.Basis.X,bone.GlobalTransform.Basis.X,"grip direction");
            if(node.IsVisibleInTree()!=bone.IsVisibleInTree())
                throw new InvalidOperationException("Grip visibility mismatch.");
        }
    }

    private const int BenchmarkIterations=32;

    // Report submission cost separately from frame wall time: native
    // deferred updates and frame pacing are not synchronous managed work.
    // Never batch many skeleton poses into one deferred engine update.
    private async Task<(double SubmitMilliseconds,double FrameMilliseconds,long Bytes)> Measure(Action<int> action)
    {
        action(0);
        await CompletePoseFrame();
        double submission=0,frameWall=0;
        long bytes=0;
        for(var i=0;i<BenchmarkIterations;i++)
        {
            var start=Stopwatch.GetTimestamp();
            var before=GC.GetAllocatedBytesForCurrentThread();
            action(i);
            bytes+=GC.GetAllocatedBytesForCurrentThread()-before;
            submission+=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            await CompletePoseFrame();
            frameWall+=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        return(submission/BenchmarkIterations,frameWall/BenchmarkIterations,bytes/BenchmarkIterations);
    }

    private static Transform3D Local(PhysicalRigJoint joint)
        =>new(Basis.FromEuler(V(joint.Local.Rotation)),V(joint.Layout.Pivot+joint.Local.Translation));
    private static Vector3 V(N v)=>new(v.X,v.Y,v.Z);
    private static void Check(Vector3 actual,Vector3 expected,string contract)
    {
        if(!actual.IsFinite()||actual.DistanceTo(expected)>.0001f)
            throw new InvalidOperationException($"{contract}: actual {actual}, expected {expected}");
    }
}
