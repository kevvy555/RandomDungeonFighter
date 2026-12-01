using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class TerrainFootPlacementTest
{
    [TestCase(BodyPartType.UpperLeg)]
    [TestCase(BodyPartType.UpperArm)]
    public void NativeIkConvertsReachableHingesWithoutChangingLengths(BodyPartType upperType)
    {
        var lowerType=upperType==BodyPartType.UpperLeg?BodyPartType.LowerLeg:BodyPartType.LowerArm;
        var target=new Vector3(.03f,-.62f,.12f);
        var pole=upperType==BodyPartType.UpperLeg?Vector3.UnitZ:-Vector3.UnitZ;
        var limits=NativeJointLimits.For(upperType);var lowerLimits=NativeJointLimits.For(lowerType);
        foreach(var side in new[]{0,1})
        {
            Assert.That(NativeLimbIk.TrySolve(target,pole,.4f,.35f,upperType,side,limits,lowerLimits,out var u,out var l),Is.True);
            var a=NativeLimbIk.Rotation(limits.Resolve(upperType,side,u).Rotation);
            var b=NativeLimbIk.Rotation(lowerLimits.Resolve(lowerType,side,l).Rotation);
            var middle=Vector3.TransformNormal(-Vector3.UnitY*.4f,a);
            var end=middle+Vector3.TransformNormal(-Vector3.UnitY*.35f,b*a);
            Assert.That(Vector3.Distance(end,target),Is.LessThan(.002f));
            Assert.That(middle.Length(),Is.EqualTo(.4f).Within(.00001));
            Assert.That(Vector3.Distance(middle,end),Is.EqualTo(.35f).Within(.00001));
        }
    }

    [Test]
    public void UndergroundFrameAndSurfacePoleUseCanonicalDirections()
    {
        var frame=PhysicalRigFrame.Underground(.8f);
        var v=new Vector3(.2f,.4f,-.3f);
        Assert.That(Vector3.Distance(frame.ToRig(frame.ToWorld(v)),v),Is.LessThan(.00001f));
        var sphere=new SphereRegionShape(0,0,0,1);
        var pole=PhysicalRigFrame.Surface(new SpatialCoordinate(0,0,1,0,0,0),sphere,8,0);
        Assert.That(pole.Up,Is.EqualTo(Vector3.UnitZ));
        Assert.That(pole.Right,Is.EqualTo(-Vector3.UnitY));
        Assert.That(pole.Forward,Is.EqualTo(-Vector3.UnitX));
    }

    [Test]
    public void FlatTerrainSupportsLockedFeetAndAirborneReleasesThem()
    {
        var species=InitialSpeciesData.Human.Definition;
        var creature=new Character();creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,a.SegZ<0?SegmentTileKind.Rock:SegmentTileKind.Open));
        var center=new SpatialCoordinate(0,0,0,2,2,.35f);
        var frame=PhysicalRigFrame.Underground(0);
        var contact=GroundContactInfo.FullyGrounded;
        // Slight crouch creates a reachable terrain target within both
        // hip and ankle limits; the collision anchor itself is unchanged.
        var pose=new NativeCreaturePose();
        foreach(var side in new[]{0,1})
        {
            pose.Set(BodyPartType.UpperLeg,side,new(.18f));
            pose.Set(BodyPartType.LowerLeg,side,new(.36f));
            // Hip X=-.18 and knee X=+.36; ankle X=-.18 cancels the sum.
            pose.Set(BodyPartType.Foot,side,new(.18f));
        }
        var snap=PhysicalRigSnapshot.Create(creature,layout,species,null,contact,nativePose:pose);
        foreach(var foot in snap.Joints.Where(j=>j.Visible&&j.Layout.Part.PartType==BodyPartType.Foot))
            Assert.That(Vector3.Distance(Vector3.TransformNormal(Vector3.UnitY,foot.JointTransform),Vector3.UnitY),Is.LessThan(.00001f),"Fixture must have level soles before IK");
        var feet=new TerrainFootPlacement();
        Assert.That(feet.Apply(world,center,frame,snap,pose,contact,species),Is.True);
        Assert.That(feet.LockedFeet,Is.EqualTo(2));
        var resolved=PhysicalRigSnapshot.Create(creature,layout,species,null,contact,nativePose:pose,resolvedCenter:snap.CenterOffset);
        Assert.That(resolved.CenterOffset,Is.EqualTo(snap.CenterOffset));
        foreach(var foot in resolved.Joints.Where(j=>j.Visible&&j.Layout.Part.PartType==BodyPartType.Foot))
        {
            var bottom=frame.Point(center,8,Vector3.Transform(new Vector3(0,-.5f,0),foot.MeshTransform),resolved.Scale);
            Assert.That(Math.Abs(PhysicalSight.Difference(bottom,new SpatialCoordinate(0,0,0,2,2,0),8).Z),Is.LessThan(.01f));
        }
        feet.Apply(world,center,frame,resolved,pose,GroundContactInfo.FullyAirborne,species);
        Assert.That(feet.LockedFeet,Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void PlantedTargetsStayFixedDuringSmallTravelAndReleaseOnTerrainRemoval(bool radial)
    {
        var species=InitialSpeciesData.Human.Definition;
        var creature=new Character();creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var floor=true;
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            floor&&(radial?a.SegX<0:a.SegZ<0)?SegmentTileKind.Rock:SegmentTileKind.Open));
        var center=radial?new SpatialCoordinate(0,0,0,.35f,2,2):new SpatialCoordinate(0,0,0,2,2,.35f);
        var frame=radial?PhysicalRigFrame.Surface(center,new SphereRegionShape(-1,.25,.25,1),8,0):PhysicalRigFrame.Underground(0);
        var feet=new TerrainFootPlacement();
        var contact=GroundContactInfo.FullyGrounded;
        NativeCreaturePose Crouch()
        {
            var pose=new NativeCreaturePose();
            foreach(var side in new[]{0,1})
            {
                pose.Set(BodyPartType.UpperLeg,side,new(.18f));
                pose.Set(BodyPartType.LowerLeg,side,new(.36f));
                pose.Set(BodyPartType.Foot,side,new(.18f));
            }
            return pose;
        }
        PhysicalRigSnapshot Sample(SpatialCoordinate position)
        {
            var pose=Crouch();
            var snap=PhysicalRigSnapshot.Create(creature,layout,species,null,contact,nativePose:pose);
            Assert.That(feet.Apply(world,position,frame,snap,pose,contact,species),Is.True);
            return PhysicalRigSnapshot.Create(creature,layout,species,null,contact,nativePose:pose,resolvedCenter:snap.CenterOffset);
        }
        var first=Sample(center);
        var locks=first.Joints.Where(j=>j.Layout.Part.PartType==BodyPartType.Foot).ToDictionary(
            j=>j.Layout.Part.ComponentId,j=>
            {
                Assert.That(feet.TryGetLockedTarget(j.Layout.Part.ComponentId,out var target),Is.True);
                return target;
            });
        var independent=feet.Copy();
        independent.Clear();
        Assert.That(feet.LockedFeet,Is.EqualTo(locks.Count));
        var d=frame.Forward*.002f;
        var moved=SpatialCoordinateMath.Translate(center,8,d.X,d.Y,d.Z);
        var next=Sample(moved);
        foreach(var joint in next.Joints.Where(j=>locks.ContainsKey(j.Layout.Part.ComponentId)))
        {
            var id=joint.Layout.Part.ComponentId;
            Assert.That(feet.TryGetLockedTarget(id,out var target),Is.True);
            Assert.That(target,Is.EqualTo(locks[id]));
            var sole=frame.Point(moved,8,Vector3.Transform(new Vector3(0,-.5f,0),joint.MeshTransform),next.Scale);
            Assert.That(PhysicalSight.Difference(sole,target,8).Length(),Is.LessThan(.002f));
        }
        floor=false;
        // A fresh canonical query observes the excavated floor; do not
        // depend on the previous volume cache's invalidation implementation.
        var empty=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Open));
        Assert.That(feet.Apply(empty,moved,frame,next,Crouch(),contact,species),Is.False);
        Assert.That(feet.LockedFeet,Is.Zero);
        floor=true;
        var restored=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            (radial?a.SegX<0:a.SegZ<0)?SegmentTileKind.Rock:SegmentTileKind.Open));
        Assert.That(feet.Apply(restored,moved,frame,next,Crouch(),contact,species),Is.False,
            "A released foot must not slide to a new target during the same stance.");
        feet.Apply(restored,moved,frame,next,Crouch(),GroundContactInfo.FullyAirborne,species);
        Assert.That(feet.Apply(restored,moved,frame,next,Crouch(),contact,species),Is.True);
        Assert.That(feet.LockedFeet,Is.EqualTo(2));
    }

    [Test]
    public void TrialPoseDoesNotMutateOriginal()
    {
        var pose=new NativeCreaturePose{RootTranslation=new Vector3(1,2,3)};
        pose.Set(BodyPartType.UpperLeg,0,new(.2f));
        var trial=pose.Copy();
        trial.RootTranslation=Vector3.Zero;trial.Set(BodyPartType.UpperLeg,0,new(.8f));
        Assert.That(pose.RootTranslation,Is.EqualTo(new Vector3(1,2,3)));
        Assert.That(pose.TryGet(BodyPartType.UpperLeg,0,out var angles),Is.True);
        Assert.That(angles.Flexion,Is.EqualTo(.2f));
    }

    [Test]
    public void CandidatePelvisTrialClearanceRejectsMeshPenetration()
    {
        var species=InitialSpeciesData.Human.Definition;
        var actor=new Character();actor.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(actor.BodyParts);
        var calibration=new PhysicalAnatomyCalibration(3);
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegZ<0?SegmentTileKind.Rock:SegmentTileKind.Open));
        var frame=PhysicalRigFrame.Underground(0);
        var snapshot=PhysicalRigSnapshot.Create(actor,layout,species,null,calibration:calibration);
        var clear=new SpatialCoordinate(0,0,0,2,2,1);
        Assert.That(PhysicalFootPoseSolver.FitsTerrain(world,clear,frame,snapshot),Is.True);
        var buried=new SpatialCoordinate(0,0,0,2,2,.05f);
        Assert.That(PhysicalFootPoseSolver.FitsTerrain(world,buried,frame,snapshot),Is.False);
    }
}
