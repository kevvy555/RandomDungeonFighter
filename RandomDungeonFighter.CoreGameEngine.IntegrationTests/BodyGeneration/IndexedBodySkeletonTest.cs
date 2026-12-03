using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class IndexedBodySkeletonTest
{
    [Test]
    public void VariableGraphSupportsMoreThanHumanoidBonesAndSharedWeights()
    {
        var bones=new List<IndexedBodyBone>{new(0,null,Vector3.Zero,"Root")};
        for(var i=1;i<=40;i++)
            bones.Add(new(i,0,new Vector3(i*.02f,0,0),"LegJoint"+i));
        var graph=new IndexedBodySkeleton(bones);
        var rotations=new Dictionary<int,Quaternion>{{40,Quaternion.CreateFromAxisAngle(Vector3.UnitY,MathF.PI/2)}};
        var skin=graph.SkinMatrices(rotations);
        var point=bones[40].Pivot+Vector3.UnitX;
        var w=BodySkinWeight.Rigid(40);
        Assert.That(w.Influences[0].BoneIndex,Is.EqualTo(40));
        Assert.That(Vector3.Distance(w.Position(point,skin),bones[40].Pivot-Vector3.UnitZ),Is.LessThan(1e-5f));
        Assert.That(Vector3.Distance(BodySkinWeight.Rigid(39).Position(point,skin),point),Is.LessThan(1e-5f));
        Assert.That(BodySkinWeight.Blend(w,BodySkinWeight.Rigid(39),.5f).Influences.Sum(i=>i.Weight),Is.EqualTo(1).Within(1e-6f));
    }

    [Test]
    public void InvalidGraphAndPoseAreRejected()
    {
        var root=new IndexedBodyBone(0,null,Vector3.Zero,"Root");
        Assert.Throws<ArgumentException>(()=>new IndexedBodySkeleton(Array.Empty<IndexedBodyBone>()));
        Assert.Throws<ArgumentException>(()=>new IndexedBodySkeleton(new[]{root,new IndexedBodyBone(1,1,Vector3.One,"Self")}));
        Assert.Throws<ArgumentException>(()=>new IndexedBodySkeleton(new[]{root,new IndexedBodyBone(1,null,Vector3.One,"SecondRoot")}));
        Assert.Throws<ArgumentException>(()=>new IndexedBodySkeleton(new[]{root,new IndexedBodyBone(1,0,Vector3.One,"Root")}));
        var graph=new IndexedBodySkeleton(new[]{root});
        Assert.Throws<ArgumentException>(()=>graph.SkinMatrices(new Dictionary<int,Quaternion>{{1,Quaternion.Identity}}));
    }

    [Test]
    public void ExistingHumanoidAdapterPreservesOrdinalNamesRestAndPose()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral});
        var typed=body.Skeleton;
        Assert.That(typed.Indexed.Bones.Count,Is.EqualTo(25));
        foreach(var bone in typed.Bones)
        {
            var i=(int)bone.Id;
            Assert.That(typed.Indexed.Bones[i].Name,Is.EqualTo(bone.Id.ToString()));
            Assert.That(typed.Indexed.LocalRest(i),Is.EqualTo(typed.LocalRest(bone.Id)));
        }
        var rotations=LowerBodyPoses.Sample(LowerBodyMotion.Walking,.25f).Rotations(typed);
        Assert.That(typed.SkinMatrices(rotations),Is.EqualTo(typed.Indexed.SkinMatrices(rotations.ToDictionary(r=>(int)r.Key,r=>r.Value))));
    }
}
