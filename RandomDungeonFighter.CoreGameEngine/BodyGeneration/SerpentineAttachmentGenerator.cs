using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public sealed record SerpentineExtras(bool Horns=false,bool Spikes=false,bool Crest=false,bool Fins=false,
    bool Rattle=false,bool Hood=false,float Size=.5f,int SpikeCount=16)
{
    public void Validate()
    {
        LowerBodyMorphRange.Validate(Size);
        if(SpikeCount is <0 or >64)throw new ArgumentOutOfRangeException(nameof(SpikeCount));
    }
}

/// <summary>Body coordinates in longitudinal and angular fractions; snap to
/// actual surface vertices to inherit exact blend weights.</summary>
public readonly record struct SplineAttachmentCoordinate(float Along,float Around)
{
    public int Vertex(SplineAnatomyMesh loft,int sectors)
    {
        if(!float.IsFinite(Along)||Along<0||Along>1||!float.IsFinite(Around)||Around<0||Around>1)
            throw new ArgumentOutOfRangeException(nameof(Along));
        var row=(int)MathF.Round(Along*(loft.Rings.Count-1));
        var col=(int)MathF.Round(Around*sectors)%sectors;
        return row*sectors+col;
    }
}

internal static class SerpentineAttachmentGenerator
{
    internal static void Add(CreatureAssembly a,SerpentineParameters p,SplineAnatomyMesh loft,int sectors)
    {
        var e=p.Extras;var size=p.Width*(.12f+.3f*e.Size);
        if(e.Horns)
        {
            var horns=new AttachmentMeshBatch();
            foreach(var side in new[]{-1,1})
                horns.Add(CurvedAttachmentMesh.Create(new(side*p.Width*.22f,p.Height*.72f,-p.Width*.26f),
                    Vector3.Normalize(new(side*.4f,1,0)),Vector3.UnitZ,size*2,size*.3f,.75f,rows:10,sectors:12),BodySkinWeight.Rigid(0));
            horns.Append(a,"Horns");
        }
        if(e.Spikes)AddSpikes(a,p,loft,sectors,size);
        if(e.Crest)AddRidge(a,p,loft,sectors,size,"Crest",0.03f,.25f);
        if(e.Fins)AddRidge(a,p,loft,sectors,size,"Fins",.27f,.82f);
        if(e.Rattle)
        {
            var end=loft.Rings[^1].Center;
            var rings=Enumerable.Range(0,25).Select(i=>
            {
                var t=i/24f;var r=size*(.32f+.18f*MathF.Cos(MathF.Tau*t*4))*(1-.35f*t);
                return new BodyMeshRing(end+Vector3.UnitZ*size*2*t,Vector3.UnitX*r,Vector3.UnitY*r);
            }).ToArray();
            a.Rigid("Rattle",BodySectionLoft.Build(rings,12,true,true).Mesh,p.SpineBones-1);
        }
        if(e.Hood)AddHood(a,p,loft,sectors,size);
    }

    private static void AddSpikes(CreatureAssembly a,SerpentineParameters p,SplineAnatomyMesh loft,int sectors,float size)
    {
        var batch=new AttachmentMeshBatch();
        for(var i=0;i<p.Extras.SpikeCount;i++)
        {
            var t=.17f+.65f*(i+1)/(p.Extras.SpikeCount+1);
            var v=new SplineAttachmentCoordinate(t,0).Vertex(loft,sectors);
            var pos=loft.Mesh.Vertices[v];
            batch.Add(CurvedAttachmentMesh.Create(pos,Vector3.UnitY,Vector3.UnitZ,size,size*.22f,.4f,
                rows:6,sectors:8),SerpentineModel.Weight(p.SpineBones,loft.Longitudinal[v]));
        }
        batch.Append(a,"Spikes");
    }

    private static void AddRidge(CreatureAssembly a,SerpentineParameters p,SplineAnatomyMesh loft,int sectors,
        float size,string name,float start,float end)
    {
        var samples=Enumerable.Range(0,17).Select(i=>
        {
            var t=i/16f;var v=new SplineAttachmentCoordinate(start+(end-start)*t,0).Vertex(loft,sectors);
            var h=size*(.06f+.9f*MathF.Sin(MathF.PI*t));
            return new BodyMeshRing(loft.Mesh.Vertices[v]+Vector3.UnitY*h*.8f,Vector3.UnitX*size*.10f,Vector3.UnitY*h);
        }).DistinctBy(r=>r.Center.Z).ToArray();
        var mesh=BodySectionLoft.Build(samples,12,true,true).Mesh;
        a.Section(name,mesh,mesh.Vertices.Select(v=>SerpentineModel.Weight(p.SpineBones,v.Z/p.Length)).ToArray());
    }

    private static void AddHood(CreatureAssembly a,SerpentineParameters p,SplineAnatomyMesh loft,int sectors,float size)
    {
        foreach(var side in new[]{-1,1})
        {
            var angle=side>0?.25f:.75f;
            var points=Enumerable.Range(0,13).Select(i=>
            {
                var t=i/12f;var v=new SplineAttachmentCoordinate(.025f+.23f*t,angle).Vertex(loft,sectors);
                var r=Math.Max(.002f,size*(.06f+MathF.Sin(MathF.PI*t)*1.3f));
                return new SplineCrossSection(loft.Mesh.Vertices[v]+Vector3.UnitX*side*r*.6f,r,r*.2f);
            }).ToArray();
            // Low detail may map multiple coordinates to the same ring; retain distinct samples.
            var unique=points.DistinctBy(v=>v.Center.Z).ToArray();
            var mesh=SplineAnatomy.Build(unique,12);
            var label="Hood_"+(side<0?"L":"R");
            var bones=new int[unique.Length];
            for(var i=0;i<unique.Length;i++)
            {
                var sample=unique[i];
                var t=sample.Center.Z/p.Length;
                var parent=Math.Clamp((int)MathF.Round(t*(p.SpineBones-1)),0,p.SpineBones-1);
                var row=Math.Clamp((int)MathF.Round(t*(loft.Rings.Count-1)),0,loft.Rings.Count-1);
                var anchor=loft.Mesh.Vertices[row*sectors+(int)MathF.Round(angle*sectors)%sectors];
                bones[i]=a.Bone(label+"_"+i,parent,anchor);
            }
            var weights=mesh.Mesh.Vertices.Select(v=>
            {
                var row=0;
                while(row<unique.Length-2&&v.Z>unique[row+1].Center.Z)row++;
                var t=Math.Clamp((v.Z-unique[row].Center.Z)/(unique[row+1].Center.Z-unique[row].Center.Z),0,1);
                return BodySkinWeight.Blend(BodySkinWeight.Rigid(bones[row]),BodySkinWeight.Rigid(bones[row+1]),t);
            }).ToArray();
            a.Section(label,mesh.Mesh,weights);
        }
    }
}
