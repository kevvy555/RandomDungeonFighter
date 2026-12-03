using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Bounded rest-space corrective geometry before native skinning.
/// Approximate elbow volume support and biceps flex; no physics or game state.
/// Both sides of an elbow seam use exactly the same radial correction.</summary>
public static class UpperBodyCorrectives
{
    public static UpperBodyGeometry Apply(UpperBodyGeometry geometry,UpperBodyPose pose)
    {
        ArgumentNullException.ThrowIfNull(geometry);ArgumentNullException.ThrowIfNull(pose);
        pose.Left.Validate();pose.Right.Validate();
        pose.LeftLeg.Validate();pose.RightLeg.Validate();
        if(pose.Left.ElbowBend==0&&pose.Right.ElbowBend==0&&!LowerBodyCorrectives.Active(pose))return geometry;
        var sections=geometry.Sections.Select(s=>LowerBodyCorrectives.Apply(geometry,Correct(geometry,s,pose),pose)).ToList();
        return geometry with {Sections=Array.AsReadOnly(UpperBodyModel.AlignNormals(sections,geometry.Seams))};
    }

    private static SkinnedBodySection Correct(UpperBodyGeometry geometry,SkinnedBodySection section,UpperBodyPose pose)
    {
        var left=section.Id is BodySectionId.LeftUpperArm or BodySectionId.LeftForearm;
        var upper=section.Id is BodySectionId.LeftUpperArm or BodySectionId.RightUpperArm;
        if(!upper&&section.Id is not (BodySectionId.LeftForearm or BodySectionId.RightForearm))return section;
        var degrees=left?pose.Left.ElbowBend:pose.Right.ElbowBend;
        if(degrees<=0)return section;
        var shoulder=geometry.Skeleton.Bones[(int)(left?BodyBoneId.LeftUpperArm:BodyBoneId.RightUpperArm)].Pivot;
        var elbow=geometry.Skeleton.Bones[(int)(left?BodyBoneId.LeftForearm:BodyBoneId.RightForearm)].Pivot;
        var wrist=geometry.Skeleton.Bones[(int)(left?BodyBoneId.LeftHand:BodyBoneId.RightHand)].Pivot;
        var axis=Vector3.Normalize(elbow-shoulder);
        var strength=MathF.Sin(degrees*MathF.PI/360);strength*=strength;
        var boundary=geometry.Seams.Where(s=>s.First==section.Id||s.Second==section.Id)
            .SelectMany(s=>s.First==section.Id?s.FirstIndices:s.SecondIndices).ToHashSet();
        var positions=section.Mesh.Vertices.Select((p,i)=>
        {
            var along=Vector3.Dot(p-elbow,axis);
            var radial=p-elbow-axis*along;
            var elbowMask=Smooth(1-MathF.Abs(along)/.065f);
            var elbowOffset=radial*(.32f*strength*elbowMask);
            // Do not deform the shared shoulder/wrist interfaces. Elbow
            // vertices are identical in both sections by construction.
            if(boundary.Contains(i)&&MathF.Abs(along)>.0001f)return p;
            if(!upper||boundary.Contains(i))return p+elbowOffset;
            var t=Math.Clamp(Vector3.Dot(p-shoulder,axis)/Vector3.Distance(shoulder,elbow),0,1);
            var front=Math.Clamp(radial.Z/.045f,0,1);
            var flex=MathF.Pow(MathF.Sin(MathF.PI*t),2)*front*.012f*strength;
            return p+elbowOffset+Vector3.UnitZ*flex;
        }).ToArray();
        var mesh=new MorphMesh(positions,section.Mesh.Indices,section.Mesh.Uvs);
        return section with {Mesh=mesh,Normals=Array.AsReadOnly(mesh.Normals(mesh.Vertices))};
    }

    private static float Smooth(float x){var t=Math.Clamp(x,0,1);return t*t*(3-2*t);}
}
