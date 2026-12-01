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
    }

    public override void _Ready()
    {
        try
        {
            var store=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(store);
            foreach(var species in store.AllSpecies)
                CompareSpecies(species);
            GD.Print("SKELETON_COMPARISON_PASS");
            GetTree().Quit(0);
        }
        catch(Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private void CompareSpecies(SpeciesDefinition species)
    {
        var creature=new Character {SpeciesId=species.SpeciesId};
        creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var pair=Build(layout);
        var snapshots=Enumerable.Range(0,16).Select(i=>Sample(creature,layout,species,i)).ToArray();
        foreach(var snapshot in snapshots)Compare(pair,snapshot);
        var severed=creature.BodyParts.FirstOrDefault(p=>p.PartType==BodyPartType.UpperArm);
        if(severed is not null)
        {
            severed.IsSevered=true;
            Compare(pair,Sample(creature,layout,species,4));
            severed.IsSevered=false;
        }
        var nodeCost=Measure(()=>{foreach(var sample in snapshots)ApplyHierarchy(pair,sample);});
        var boneCost=Measure(()=>{foreach(var sample in snapshots)ApplySkeleton(pair,sample);});
        GD.Print($"SKELETON_METRIC {species.SpeciesId} parts={layout.Parts.Count} hierarchy_nodes={2*layout.Parts.Count+1} skeleton_nodes={2*layout.Parts.Count+2} hierarchy_ms={nodeCost.Milliseconds:F3} skeleton_ms={boneCost.Milliseconds:F3} hierarchy_alloc={nodeCost.Bytes} skeleton_alloc={boneCost.Bytes}");
        RemoveChild(pair.Hierarchy);pair.Hierarchy.Free();
        RemoveChild(pair.SkeletonRoot);pair.SkeletonRoot.Free();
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
        pair.Skeleton.ForceUpdateAllBoneTransforms();
    }

    private static void Compare(Pair pair,PhysicalRigSnapshot sample)
    {
        ApplyHierarchy(pair,sample);ApplySkeleton(pair,sample);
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
            }
            if(part.Attachment.Visible!=joint.Visible||part.Joint.Visible!=joint.Visible)
                throw new InvalidOperationException("Visibility mismatch.");
        }
    }

    private static (double Milliseconds,long Bytes) Measure(Action action)
    {
        action();
        var before=GC.GetAllocatedBytesForCurrentThread();
        var timer=Stopwatch.StartNew();
        for(var i=0;i<32;i++)action();
        timer.Stop();
        return(timer.Elapsed.TotalMilliseconds/32,GC.GetAllocatedBytesForCurrentThread()-before);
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
