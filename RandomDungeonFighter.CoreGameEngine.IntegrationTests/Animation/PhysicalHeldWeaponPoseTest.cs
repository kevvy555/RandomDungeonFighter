using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class PhysicalHeldWeaponPoseTest
{
    private static ItemPartComponent Part(Transform3D t,double durability=1)
        =>new(EntityId.New(),new("part"),new("mat_iron"),50,50,t,
            new DurabilityState(durability),new InstabilityState(0),15,60,4);

    private static (Character Actor,ItemInstance Item,PhysicalRigSnapshot Snapshot,BodyPartComponent Hand) Setup()
    {
        var species=InitialSpeciesData.Human.Definition;
        var actor=new Character();actor.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var root=Part(new(4,7,9,20,1,1,1));
        var blade=Part(new(8,-50,14,45,2,1,1));
        var destroyed=Part(Transform3D.Identity,0);
        var item=new ItemInstance(default,default,EntityId.New(),root.PartId);
        foreach(var p in new[]{root,blade,destroyed})item.Parts.Add(p.PartId,p);
        var layout=CreatureRigLayout.Build(actor.BodyParts);
        var hand=layout.Parts.First(p=>p.Part.PartType==BodyPartType.Hand);
        hand.Part.HeldItemId=item.ItemId;
        var pose=new NativeCreaturePose();
        pose.Set(BodyPartType.UpperArm,hand.PoseIndex,new(.9f,-.2f));
        pose.Set(BodyPartType.LowerArm,hand.PoseIndex,new(.65f));
        pose.Set(BodyPartType.Hand,hand.PoseIndex,new(.2f));
        var snapshot=PhysicalRigSnapshot.Create(actor,layout,species,null,nativePose:pose,
            calibration:new PhysicalAnatomyCalibration(3));
        return(actor,item,snapshot,hand.Part);
    }

    [Test]
    public void HeldBoxesMatchEveryRenderedCornerAndRootGrip()
    {
        var (_,item,snapshot,hand)=Setup();
        var held=PhysicalHeldWeaponPose.Create(snapshot,item)!;
        var joint=snapshot.Joints.Single(j=>j.Layout.Part==hand);
        Assert.That(held.HandId,Is.EqualTo(hand.ComponentId));
        Assert.That(held.Palm,Is.EqualTo(PhysicalGripGeometry.PalmPoint(joint)));
        Assert.That(held.Parts.Count,Is.EqualTo(2));
        foreach(var geometry in PhysicalItemGeometry.ForHeldItem(item,PhysicalItemGeometry.EquippedAssemblyScale))
        {
            var box=held.Parts.Single(p=>p.PartId==geometry.PartId);
            for(var x=-1;x<=1;x+=2)
            for(var y=-1;y<=1;y+=2)
            for(var z=-1;z<=1;z+=2)
            {
                var unit=new Vector3(x,y,z)*.5f;
                var expected=Vector3.Transform(Vector3.Transform(unit*geometry.Size,geometry.Orientation)+
                    geometry.Center+PhysicalGripGeometry.PalmAnchor(joint.Layout),joint.JointTransform);
                Assert.That(Vector3.Distance(Vector3.Transform(unit,box.MeshTransform),expected),Is.LessThan(.00001f));
            }
        }
        Assert.That(Vector3.Distance(Vector3.Transform(Vector3.Zero,held.Parts.Single(p=>p.PartId==item.RootPartId).MeshTransform),
            held.Palm),Is.LessThan(.00001f));
    }

    [Test]
    public void WorldContactPointsRetainCanonicalPositionAcrossSegmentBoundary()
    {
        var (_,item,snapshot,_)=Setup();
        var held=PhysicalHeldWeaponPose.Create(snapshot,item)!;
        const int size=8;
        var center=new SpatialCoordinate(100000000,0,-2,7.99f,.5f,.5f);
        var frame=PhysicalRigFrame.Underground(.8f);
        var part=held.Parts.Last();
        var point=Vector3.Transform(new Vector3(.5f,.5f,.5f),part.MeshTransform);
        var world=held.WorldPoint(snapshot,frame,center,size,point);
        Assert.That(Vector3.Distance(PhysicalSight.Difference(world,center,size),frame.ToWorld(point)*snapshot.Scale),
            Is.LessThan(.00001f));
    }

    [Test]
    public void StalePoseLostGripAndDestroyedRootCannotProduceHeldWeaponGeometry()
    {
        var (_,item,snapshot,hand)=Setup();
        Assert.That(PhysicalHeldWeaponPose.Create(snapshot,item),Is.Not.Null);
        var other=snapshot.Joints.First(j=>j.Layout.Part.PartType==BodyPartType.Hand&&j.Layout.Part!=hand);
        Assert.That(PhysicalHeldWeaponPose.Create(snapshot,item,new EquippedGripAssessment(GripStyle.OneHandMedium,
            new[]{other.Layout.Part.ComponentId})),Is.Null);
        hand.IsSevered=true;
        Assert.That(PhysicalHeldWeaponPose.Create(snapshot,item),Is.Null);
        hand.IsSevered=false;
        hand.HeldItemId=null;
        Assert.That(PhysicalHeldWeaponPose.Create(snapshot,item),Is.Null);
        hand.HeldItemId=item.ItemId;
        item.Parts.Remove(item.RootPartId);
        Assert.That(PhysicalHeldWeaponPose.Create(snapshot,item),Is.Null);
    }
}
