using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class NativeSupportGripTest
{
    private static ItemInstance Weapon(double height)
    {
        var root=new ItemPartComponent(EntityId.New(),new("handle"),new("mat_iron"),50,50,
            Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),15,height,1);
        var item=new ItemInstance(default,default,EntityId.New(),root.PartId);
        item.Parts.Add(root.PartId,root);return item;
    }

    [Test]
    public void SupportTargetsUseActualGripAndNeverExtendAShortHandle()
    {
        var species=InitialSpeciesData.Human.Definition;
        var c=new Character();c.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(c.BodyParts);
        var snapshot=PhysicalRigSnapshot.Create(c,layout,species,null,nativePose:new NativeCreaturePose());
        var hands=snapshot.Joints.Where(j=>j.Layout.Part.PartType==BodyPartType.Hand).ToArray();
        var root=PhysicalGripGeometry.PalmPoint(hands[0]);
        var targets=PhysicalGripGeometry.SupportTargets(Weapon(120),hands[0],hands[1].Layout).ToArray();
        Assert.That(targets,Has.Length.EqualTo(2));
        Assert.That((targets[0]+targets[1])*.5f,Is.EqualTo(root));
        Assert.That(Vector3.Distance(targets[0],root),Is.EqualTo((hands[0].Layout.Size.X+hands[1].Layout.Size.X)*.5f).Within(.00001));
        Assert.That(PhysicalGripGeometry.SupportTargets(Weapon(1),hands[0],hands[1].Layout),Is.Empty);
    }

    [Test]
    public void BoundedSupportIkFindsReachableSharedGripWithoutMovingPrimaryOrStretching()
    {
        var species=InitialSpeciesData.Human.Definition;
        var c=new Character();c.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(c.BodyParts);
        var hands=layout.Parts.Where(p=>p.Part.PartType==BodyPartType.Hand).OrderBy(p=>p.PoseIndex).ToArray();
        var weapon=Weapon(160);hands[0].Part.HeldItemId=weapon.ItemId;
        var grip=new EquippedGripAssessment(GripStyle.TwoHandHeavy,hands.Select(p=>p.Part.ComponentId).ToArray());
        // Exercise a set of physically plausible aiming positions; each
        // successful solve must reproduce the actual rendered grip anchor.
        var successes=0;
        foreach(var flex in new[]{.35f,.65f,1f,1.25f})
        foreach(var inward in new[]{-.2f,-.4f,-.6f,-.8f})
        {
            var pose=new NativeCreaturePose();
            foreach(var hand in hands)
            {
                var side=hand.PoseIndex;
                pose.Set(BodyPartType.UpperArm,side,new(flex,inward));
                pose.Set(BodyPartType.LowerArm,side,new(.6f));
                pose.Set(BodyPartType.Hand,side,new(.1f));
            }
            var before=PhysicalRigSnapshot.Create(c,layout,species,null,nativePose:pose);
            var primary=before.Joints.Single(j=>j.Layout.Part==hands[0].Part);
            var targets=PhysicalGripGeometry.SupportTargets(weapon,primary,hands[1]).ToArray();
            if(!NativeSupportGrip.Apply(before,pose,grip,weapon,species))continue;
            successes++;
            var after=PhysicalRigSnapshot.Create(c,layout,species,null,nativePose:pose,resolvedCenter:before.CenterOffset);
            var main=after.Joints.Single(j=>j.Layout.Part==hands[0].Part);
            var support=after.Joints.Single(j=>j.Layout.Part==hands[1].Part);
            Assert.That(main.JointTransform,Is.EqualTo(primary.JointTransform));
            Assert.That(targets.Min(t=>Vector3.Distance(t,PhysicalGripGeometry.PalmPoint(support))),Is.LessThan(NativeSupportGrip.ToleranceMetres));
            foreach(var j in after.Joints.Where(j=>j.Layout.Part.PartType is BodyPartType.UpperArm or BodyPartType.LowerArm or BodyPartType.Hand))
                Assert.That(j.Local.Translation,Is.EqualTo(Vector3.Zero));
            Assert.That(hands[1].Part.HeldItemId,Is.Null);
        }
        Assert.That(successes,Is.GreaterThan(0),"At least one reachable native two-handed pose must solve");
    }

    [Test]
    public void MissingSupportOrOccupiedUnrelatedHandCannotBeReassigned()
    {
        var species=InitialSpeciesData.Human.Definition;
        var c=new Character();c.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(c.BodyParts);
        var hands=layout.Parts.Where(p=>p.Part.PartType==BodyPartType.Hand).ToArray();
        var weapon=Weapon(120);hands[0].Part.HeldItemId=weapon.ItemId;
        var grip=new EquippedGripAssessment(GripStyle.TwoHandHeavy,hands.Select(p=>p.Part.ComponentId).ToArray());
        var pose=new NativeCreaturePose();
        hands[1].Part.HeldItemId=EntityId.New();
        var snap=PhysicalRigSnapshot.Create(c,layout,species,null,nativePose:pose);
        Assert.That(NativeSupportGrip.Apply(snap,pose,grip,weapon,species),Is.False);
        hands[1].Part.HeldItemId=null;hands[1].Part.IsSevered=true;
        snap=PhysicalRigSnapshot.Create(c,layout,species,null,nativePose:pose);
        Assert.That(NativeSupportGrip.Apply(snap,pose,grip,weapon,species),Is.False);
    }
}
