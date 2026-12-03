using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Compose the existing procedural head and full body in the same
/// metre-coordinate indexed geometry, with exact copied neck vertices/weights.</summary>
public static class HumanoidCreatureGeometry
{
    public static CreatureGeometry Create(UpperBodyGeometry body,HeadMorphModel head,HeadParameters parameters,bool eyes=true)
    {
        var fit=ProceduralHeadAttachment.Create(head,parameters,body);
        var geometry=CreatureGeometry.FromHumanoid(body);
        var a=new CreatureAssembly();a.Bones.AddRange(geometry.Skeleton.Bones);
        a.Sections.AddRange(geometry.Sections);a.Seams.AddRange(geometry.Seams);
        var neck=body.Section(BodySectionId.Neck);
        var positions=Enumerable.Range(0,fit.Mesh.Vertices.Count).Select(fit.RestPosition).ToArray();
        var weights=Enumerable.Repeat(BodySkinWeight.Rigid(BodyBoneId.Head),positions.Length).ToArray();
        for(var i=0;i<fit.NeckBoundary.Count;i++)
        {
            var x=fit.NeckBoundary[i];var y=body.Neck.Section.End[i];
            positions[x]=neck.Mesh.Vertices[y];weights[x]=neck.Weights[y];
        }
        var id=a.Section("Head",new MorphMesh(positions,fit.Mesh.Indices,fit.Mesh.Uvs),weights);
        a.Join((int)BodySectionId.Neck,body.Neck.Section.End,id,fit.NeckBoundary);
        if(eyes)
        foreach(var side in new[]{-1,1})
        {
            var eye=head.Eye(parameters,side);
            var centre=fit.RestCenter+eye.Center*fit.Scale;
            var radius=eye.Radius*fit.Scale;
            var rings=Enumerable.Range(0,13).Select(i=>
            {
                var t=i/12f;var r=radius*(.06f+.94f*MathF.Sin(MathF.PI*t));
                return new BodyMeshRing(centre+Vector3.UnitY*((t-.5f)*2*radius),Vector3.UnitX*r,Vector3.UnitZ*r);
            }).ToArray();
            a.Rigid("Eye_"+(side>0?"L":"R"),BodySectionLoft.Build(rings,20,true,true).Mesh,(int)BodyBoneId.Head);
        }
        return a.Build();
    }

    public static CreatureGeometry AddDigitigradeJoints(CreatureGeometry source,HumanoidAnatomy anatomy)
    {
        anatomy.Validate();
        var bones=source.Skeleton.Bones.ToList();
        var sections=source.Sections.ToArray();
        foreach(var side in new[]{true,false})
        {
            var topology=side?anatomy.Left:anatomy.Right;
            if(topology.Stance!=HumanoidStance.Digitigrade)continue;
            var foot=(int)(side?BodyBoneId.LeftFoot:BodyBoneId.RightFoot);
            var section=(int)(side?BodySectionId.LeftFoot:BodySectionId.RightFoot);
            var part=source.Section(section);
            var minY=part.Mesh.Vertices.Min(v=>v.Y);var maxZ=part.Mesh.Vertices.Max(v=>v.Z);
            var pivot=new Vector3(bones[foot].Pivot.X,minY+.045f,maxZ-.05f);
            var digit=bones.Count;bones.Add(new(digit,foot,pivot,side?"LeftToeSupport":"RightToeSupport"));
            var boundary=source.Seams.Where(s=>s.First==section||s.Second==section)
                .SelectMany(s=>s.First==section?s.FirstIndices:s.SecondIndices).ToHashSet();
            var weights=part.Weights.Select((w,i)=>
            {
                if(boundary.Contains(i))return w;
                var v=part.Mesh.Vertices[i];
                var t=Math.Clamp((pivot.Y+.055f-v.Y)/.08f,0,1);
                return BodySkinWeight.Blend(w,BodySkinWeight.Rigid(digit),t*t*(3-2*t));
            }).ToArray();
            var slot=Array.FindIndex(sections,s=>s.Index==section);
            sections[slot]=part with {Weights=Array.AsReadOnly(weights)};
        }
        return new(new IndexedBodySkeleton(bones),sections,source.Seams);
    }
}
