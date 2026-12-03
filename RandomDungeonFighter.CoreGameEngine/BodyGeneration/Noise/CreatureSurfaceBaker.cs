using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

/// <summary>Immutable result with baked field samples in the original rest
/// coordinate system. A renderer can interpolate the cellular boundary mask
/// without re-evaluating noise on a moving vertex.</summary>
public sealed record BakedSurfaceSection(IReadOnlyList<Vector3> RestCoordinates,
    IReadOnlyList<float> CellularCrackMask);

public sealed record BakedCreatureSurface(CreatureGeometry Geometry,
    IReadOnlyDictionary<int,BakedSurfaceSection> Fields,float DisplacementScale);

/// <summary>One generation-time pass over immutable skinned geometry. All
/// vertices in a declared seam (and exact UV duplicates within a section)
/// receive the same displacement. No per-frame evaluation.</summary>
public static class CreatureSurfaceBaker
{
    private sealed record Layer(SurfaceNoiseLayer Settings,SurfaceNoiseSampler Sampler);
    private sealed record Samples(Vector3[] Positions,Vector3[] Offsets,float[] Cracks);

    public static BakedCreatureSurface Bake(CreatureGeometry source,SurfaceNoiseSettings settings)
    {
        ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(settings);
        var fields=new Dictionary<int,BakedSurfaceSection>();
        if(!settings.Active)
        {
            foreach(var s in source.Sections)
                fields.Add(s.Index,new(s.Mesh.Vertices,Array.AsReadOnly(new float[s.Mesh.Vertices.Count])));
            return new(source,new System.Collections.ObjectModel.ReadOnlyDictionary<int,BakedSurfaceSection>(fields),0);
        }
        var layers=settings.Layers.Where(l=>l.Enabled&&l.AmplitudeMetres>0)
            .Select(l=>new Layer(l,new SurfaceNoiseSampler(l.Field))).ToArray();
        var samples=source.Sections.ToDictionary(s=>s.Index,s=>Sample(source.Skeleton,s,layers,settings.ProtectJoints));
        SurfaceSeamGroups.Reconcile(source,samples.ToDictionary(p=>p.Key,p=>p.Value.Offsets),
            samples.ToDictionary(p=>p.Key,p=>p.Value.Cracks));
        // Deterministically reduce the whole displacement if local triangles
        // invert or collapse. This is not a global self-intersection solver.
        var scale=1f;
        for(var attempt=0;attempt<9;attempt++)
        {
            var parts=source.Sections.Select(s=>Displace(s,samples[s.Index],scale)).ToArray();
            if(parts.Zip(source.Sections).All(p=>ValidTriangles(p.Second.Mesh,p.First.Mesh)))
            {
                foreach(var s in source.Sections)
                    fields.Add(s.Index,new(s.Mesh.Vertices,Array.AsReadOnly(samples[s.Index].Cracks)));
                return new(new CreatureGeometry(source.Skeleton,parts,source.Seams),
                    new System.Collections.ObjectModel.ReadOnlyDictionary<int,BakedSurfaceSection>(fields),scale);
            }
            scale*=.5f;
        }
        throw new InvalidOperationException("Surface displacement would invert or collapse local triangles.");
    }

    private static Samples Sample(IndexedBodySkeleton skeleton,IndexedBodySection s,Layer[] layers,bool protect)
    {
        var positions=s.Mesh.Vertices.ToArray();var offsets=new Vector3[positions.Length];var cracks=new float[positions.Length];
        var selected=layers.Where(l=>l.Settings.Matches(s.Name)).ToArray();
        if(selected.Length==0||s.Name.StartsWith("Eye_",StringComparison.Ordinal))return new(positions,offsets,cracks);
        var limit=LocalLimits(s.Mesh);
        var min=positions.Aggregate(Vector3.Min);var max=positions.Aggregate(Vector3.Max);
        for(var i=0;i<positions.Length;i++)
        {
            var p=positions[i];float displacement=0,crack=0;
            foreach(var layer in selected)
            {
                var value=layer.Sampler.Sample(p);
                displacement+=value*layer.Settings.AmplitudeMetres;
                if(layer.Settings.Field.Algorithm==SurfaceNoiseAlgorithm.Cellular)
                    crack=Math.Max(crack,Math.Clamp(1-(value+1)*6,0,1));
            }
            var mask=protect?Protection(skeleton,s,i):1;
            if(protect&&s.Name=="Head")mask*=FaceProtection(p,min,max);
            offsets[i]=s.Normals[i]*Math.Clamp(displacement,-limit[i],limit[i])*mask;
            cracks[i]=crack*mask;
        }
        return new(positions,offsets,cracks);
    }

    private static float Protection(IndexedBodySkeleton skeleton,IndexedBodySection s,int i)
    {
        var p=s.Mesh.Vertices[i];var weights=s.Weights[i].Influences;
        // Blended weights identify flexible boundaries; nearby joint pivots
        // add a smooth protection radius, including rigid skin near a joint.
        var mask=weights.Count>1?Math.Clamp((weights.Max(w=>w.Weight)-.5f)*2,0,1):1;
        foreach(var w in weights)
        {
            var b=skeleton.Bones[w.BoneIndex];
            if(b.Parent is null)continue;
            var t=Math.Clamp(Vector3.Distance(p,b.Pivot)/.055f,0,1);
            mask=Math.Min(mask,t*t*(3-2*t));
        }
        if(s.Name.Contains("Hand",StringComparison.Ordinal)||s.Name.Contains("Foot",StringComparison.Ordinal)||
           s.Name=="Head"||s.Name.Contains("Fang",StringComparison.Ordinal))
            mask*=.35f;
        if(s.DigitTips.Contains(i))return 0;
        return mask;
    }

    private static float FaceProtection(Vector3 p,Vector3 min,Vector3 max)
    {
        // Protect front facial sockets and mouth with a smooth mask, rather
        // than trying to infer detailed eyelid topology from a generic mesh.
        var span=Vector3.Max(max-min,new Vector3(.0001f));
        var q=(p-min)/span;
        var front=Math.Clamp((q.Z-.55f)*3,0,1);
        var eye=Math.Clamp(1-Math.Abs(q.Y-.62f)/.16f,0,1);
        var mouth=Math.Clamp(1-Math.Abs(q.Y-.30f)/.15f,0,1);
        var protectedAmount=front*Math.Max(eye,mouth);
        return 1-protectedAmount*protectedAmount*(3-2*protectedAmount);
    }

    private static float[] LocalLimits(MorphMesh mesh)
    {
        var result=Enumerable.Repeat(.025f,mesh.Vertices.Count).ToArray();
        for(var i=0;i<mesh.Indices.Count;i+=3)
        {
            var a=mesh.Indices[i];var b=mesh.Indices[i+1];var c=mesh.Indices[i+2];
            Edge(a,b);Edge(b,c);Edge(c,a);
        }
        return result;
        void Edge(int a,int b)
        {
            var d=Vector3.Distance(mesh.Vertices[a],mesh.Vertices[b])*.35f;
            if(d<1e-8f)return;
            result[a]=Math.Min(result[a],d);result[b]=Math.Min(result[b],d);
        }
    }

    private static IndexedBodySection Displace(IndexedBodySection section,Samples samples,float scale)
    {
        if(samples.Offsets.All(v=>v==Vector3.Zero))return section;
        var mesh=new MorphMesh(samples.Positions.Select((p,i)=>p+samples.Offsets[i]*scale),
            section.Mesh.Indices,section.Mesh.Uvs);
        return section with {Mesh=mesh,Normals=Array.AsReadOnly(mesh.Normals(mesh.Vertices))};
    }

    private static bool ValidTriangles(MorphMesh before,MorphMesh after)
    {
        for(var i=0;i<before.Indices.Count;i+=3)
        {
            var a=before.Indices[i];var b=before.Indices[i+1];var c=before.Indices[i+2];
            var n=Vector3.Cross(before.Vertices[b]-before.Vertices[a],before.Vertices[c]-before.Vertices[a]);
            if(n.LengthSquared()<1e-20f)continue;
            var m=Vector3.Cross(after.Vertices[b]-after.Vertices[a],after.Vertices[c]-after.Vertices[a]);
            if(!MorphMesh.Finite(m)||Vector3.Dot(n,m)<=n.LengthSquared()*.05f)return false;
        }
        return true;
    }
}
