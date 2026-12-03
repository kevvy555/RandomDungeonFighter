using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

internal static class UpperBodyWeights
{
    internal static BodySkinWeight[] Torso(TorsoMesh torso,NeckMesh neck,ArmMesh left,ArmMesh right)
    {
        var height=neck.Base.Y;
        var root=BodySkinWeight.Rigid(BodyBoneId.Root);
        var lumbar=BodySkinWeight.Rigid(BodyBoneId.Lumbar);
        var thoracic=BodySkinWeight.Rigid(BodyBoneId.Thoracic);
        var chest=BodySkinWeight.Rigid(BodyBoneId.Chest);
        var lc=BodySkinWeight.Rigid(BodyBoneId.LeftClavicle);
        var rc=BodySkinWeight.Rigid(BodyBoneId.RightClavicle);
        return torso.Mesh.Vertices.Select(p=>
        {
            var y=Math.Clamp(p.Y/height,0,1);
            var spine=y<.25f?BodySkinWeight.Blend(root,lumbar,y/.25f):
                y<.52f?BodySkinWeight.Blend(lumbar,thoracic,(y-.25f)/.27f):
                BodySkinWeight.Blend(thoracic,chest,Math.Clamp((y-.52f)/.21f,0,1));
            var arm=p.X>=0?left:right;
            var amount=.65f*Smooth(1-Vector3.Distance(p,arm.Shoulder)/.14f);
            return BodySkinWeight.Blend(spine,p.X>=0?lc:rc,amount);
        }).ToArray();
    }

    internal static BodySkinWeight[] Neck(NeckMesh neck,BodySkinWeight[] socket)
    {
        var mesh=neck.Section.Mesh;
        var n=socket.Length;
        var rigid=BodySkinWeight.Rigid(BodyBoneId.Neck);
        var head=BodySkinWeight.Rigid(BodyBoneId.Head);
        return mesh.Vertices.Select((_,i)=>
        {
            var t=(i/n)/(float)(mesh.Vertices.Count/n-1);
            if(t<.5f)return BodySkinWeight.Blend(socket[i%n],rigid,Smooth(t*2));
            return BodySkinWeight.Blend(rigid,head,Smooth((t-.5f)*2));
        }).ToArray();
    }

    internal static (BodySkinWeight[] Upper,BodySkinWeight[] Forearm,BodySkinWeight[] Hand)
        Arm(ArmMesh arm,HandMesh hand,BodySkinWeight[] socket)
    {
        var left=arm.Side>0;
        var upper=BodySkinWeight.Rigid(left?BodyBoneId.LeftUpperArm:BodyBoneId.RightUpperArm);
        var lower=BodySkinWeight.Rigid(left?BodyBoneId.LeftForearm:BodyBoneId.RightForearm);
        var twist=BodySkinWeight.Rigid(left?BodyBoneId.LeftForearmTwist:BodyBoneId.RightForearmTwist);
        var palm=BodySkinWeight.Rigid(left?BodyBoneId.LeftHand:BodyBoneId.RightHand);
        var elbow=BodySkinWeight.Blend(upper,lower,.5f);
        var wrist=BodySkinWeight.Blend(twist,palm,.5f);
        var n=socket.Length;
        var upperWeights=arm.Upper.Mesh.Vertices.Select((_,i)=>
        {
            var t=(i/n)/(float)(arm.Upper.Mesh.Vertices.Count/n-1);
            if(t<.30f)return BodySkinWeight.Blend(socket[i%n],upper,Smooth(t/.30f));
            return BodySkinWeight.Blend(upper,elbow,Smooth((t-.72f)/.28f));
        }).ToArray();
        var lowerWeights=arm.Forearm.Mesh.Vertices.Select((_,i)=>
        {
            var t=(i/n)/(float)(arm.Forearm.Mesh.Vertices.Count/n-1);
            if(t<.25f)return BodySkinWeight.Blend(elbow,lower,Smooth(t/.25f));
            if(t<.75f)return BodySkinWeight.Blend(lower,twist,Smooth((t-.25f)/.50f));
            return BodySkinWeight.Blend(twist,wrist,Smooth((t-.75f)/.25f));
        }).ToArray();
        for(var j=0;j<n;j++)
        {
            upperWeights[arm.Upper.Start[j]]=socket[j];
            upperWeights[arm.Upper.End[j]]=elbow;
            lowerWeights[arm.Forearm.Start[j]]=elbow;
            lowerWeights[arm.Forearm.End[j]]=wrist;
        }
        var handWeights=hand.Mesh.Vertices.Select(p=>
            BodySkinWeight.Blend(wrist,palm,Smooth(Vector3.Dot(p-arm.Wrist,arm.Axis)/.035f))).ToArray();
        foreach(var i in hand.Wrist)handWeights[i]=wrist;
        return (upperWeights,lowerWeights,handWeights);
    }

    private static float Smooth(float value)
    {
        var t=Math.Clamp(value,0,1);return t*t*(3-2*t);
    }
}
