using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Seeded silhouette details on selected skin regions. Reject joint
/// blends and seam samples, enforce global counts, and batch by feature family.</summary>
internal static class SurfaceDetailAttachments
{
    internal static void Append(CreatureGeometry source,CreatureAssembly a,SurfaceAttachmentSettings spikes,
        SurfaceAttachmentSettings plates,int seed)
    {
        Build(spikes,false,seed).Append(a,"Spikes");
        Build(plates,true,unchecked(seed+7919)).Append(a,"Plates");
        AttachmentMeshBatch Build(SurfaceAttachmentSettings settings,bool plate,int localSeed)
        {
            var batch=new AttachmentMeshBatch();
            if(!settings.Enabled||settings.Count==0)return batch;
            var choices=Candidates(source,settings.Region,plate).ToArray();
            if(choices.Length==0)return batch;
            var selected=new HashSet<int>();
            for(var i=0;i<settings.Count&&selected.Count<choices.Length;i++)
            {
                var random=HeadParameters.FromSeed(unchecked(localSeed+i*104729));
                var j=Math.Min(choices.Length-1,(int)(random.HeadSize*choices.Length));
                while(!selected.Add(j))j=(j+1)%choices.Length;
                var anchor=choices[j].Resolve(source);
                var size=(.025f+.13f*settings.Size)*(.65f+.7f*random.NoseSize);
                var radius=(.009f+.05f*settings.Thickness)*(.65f+.7f*random.EyeSize);
                var origin=anchor.Position-anchor.Normal*radius*.20f;
                var mesh=plate?Plate(origin,anchor.Normal,anchor.Tangent,size,radius,random):
                    CurvedAttachmentMesh.Create(origin,anchor.Normal,anchor.Tangent,size,radius,
                        .1f+random.EarSize*.35f,.15f,rows:6,sectors:8);
                batch.Add(mesh,anchor.Weight);
            }
            return batch;
        }
    }

    private static IEnumerable<SurfaceAttachmentAnchor> Candidates(CreatureGeometry source,string region,bool plate)
    {
        foreach(var section in source.Sections.OrderBy(s=>s.Index))
        {
            if(region!="*"&&region!=section.Name)continue;
            if(section.Name is "Neck" or "Head"||section.Name.StartsWith("Eye_",StringComparison.Ordinal)||
                section.Name.EndsWith("Hand",StringComparison.Ordinal))continue;
            var boundary=source.Seams.Where(s=>s.First==section.Index||s.Second==section.Index)
                .SelectMany(s=>s.First==section.Index?s.FirstIndices:s.SecondIndices).ToHashSet();
            for(var i=0;i<section.Mesh.Vertices.Count;i++)
            {
                if(boundary.Contains(i)||section.Weights[i].Influences.Max(w=>w.Weight)<.85f)continue;
                var normal=section.Normals[i];
                if(!plate&&normal.Z>.35f)continue;
                yield return new(section.Name,i);
            }
        }
    }

    private static MorphMesh Plate(Vector3 origin,Vector3 normal,Vector3 tangent,float size,float thickness,HeadParameters random)
    {
        var side=Vector3.Normalize(Vector3.Cross(normal,tangent));
        // Angular overlapping plate profile rather than thousands of small rocks.
        var length=size;var width=size*(.4f+.35f*random.MouthSize);
        var lift=thickness*.6f;
        var rings=new[]{
            new BodyMeshRing(origin,tangent*width,side*length),
            new BodyMeshRing(origin+normal*lift,tangent*width*.93f,side*length*.95f),
            new BodyMeshRing(origin+normal*lift*1.8f+side*length*.25f,tangent*width*.12f,side*length*.18f)};
        return BodySectionLoft.Build(rings,8,true,true).Mesh;
    }
}
