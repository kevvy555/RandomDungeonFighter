using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class NativeJointAnglesTest
{
    [TestCase(BodyPartType.LowerArm,-1)]
    [TestCase(BodyPartType.LowerLeg,1)]
    public void HingeOnlyBendsInAnatomicalDirection(BodyPartType type,int sign)
    {
        var limits=NativeJointLimits.For(type);
        var forbidden=limits.Resolve(type,0,new(-1,1,1));
        Assert.That(forbidden.Rotation,Is.EqualTo(Vector3.Zero));
        foreach(var side in new[]{0,1})
        {
            var allowed=limits.Resolve(type,side,new(1,1,1));
            Assert.That(allowed.Rotation.X,Is.EqualTo(sign));
            Assert.That(allowed.Rotation.Y,Is.Zero);
            Assert.That(allowed.Rotation.Z,Is.Zero);
            Assert.That(allowed.Translation,Is.EqualTo(Vector3.Zero));
        }
    }

    [Test]
    public void AbductionMirrorsAndBlendIsContinuous()
    {
        var angles=NativeJointAngles.Blend(default,new(1,.6f,.4f),.5f);
        var limits=NativeJointLimits.For(BodyPartType.UpperArm);
        var a=limits.Resolve(BodyPartType.UpperArm,0,angles);
        var b=limits.Resolve(BodyPartType.UpperArm,1,angles);
        Assert.That(a.Rotation.X,Is.EqualTo(b.Rotation.X));
        Assert.That(a.Rotation.Z,Is.EqualTo(-b.Rotation.Z));
        Assert.That(a.Rotation.Y,Is.EqualTo(-b.Rotation.Y));
        Assert.That(a.Rotation.Z,Is.EqualTo(.3f).Within(.00001f));
        Assert.That(limits.Resolve(BodyPartType.UpperArm,0,new(float.NaN,float.PositiveInfinity,float.NaN)).Rotation,Is.EqualTo(Vector3.Zero));
    }

    [Test]
    public void NativeSnapshotPreservesRigidJointLengthAndUsesSpeciesOverride()
    {
        var creature=new Character();
        var species=InitialSpeciesData.Human.Definition;
        var slots=species.BodyPartSlots.Select(s=>s.PartType==BodyPartType.LowerArm
            ?s with {NativeLimits=new NativeJointLimits(0,.4f)}:s).ToArray();
        species=species with {BodyPartSlots=slots};
        creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var pose=new NativeCreaturePose();
        pose.Set(BodyPartType.UpperArm,0,new(1,.3f,.2f));
        pose.Set(BodyPartType.LowerArm,0,new(2));
        var snap=PhysicalRigSnapshot.Create(creature,layout,species,null,bobScale:1.4f,nativePose:pose);
        var upper=snap.Joints.Single(j=>j.Layout.Part.PartType==BodyPartType.UpperArm&&j.Layout.PoseIndex==0);
        var lower=snap.Joints.Single(j=>j.Layout.ParentId==upper.Layout.Part.ComponentId&&j.Layout.Part.PartType==BodyPartType.LowerArm);
        Assert.That(lower.Local.Rotation.X,Is.EqualTo(-.4f).Within(.00001));
        Assert.That(snap.BobScale,Is.EqualTo(1));
        var proximal=Vector3.Transform(new Vector3(0,.5f,0),upper.MeshTransform);
        var distal=Vector3.Transform(new Vector3(0,-.5f,0),upper.MeshTransform);
        Assert.That(Vector3.Distance(proximal,distal),Is.EqualTo(upper.Layout.Size.Y).Within(.00001));
        var actual=Vector3.Transform(new Vector3(0,.5f,0),lower.MeshTransform);
        Assert.That(Vector3.Distance(proximal,actual),Is.EqualTo(lower.Layout.Pivot.Length()).Within(.00001));
    }
}
