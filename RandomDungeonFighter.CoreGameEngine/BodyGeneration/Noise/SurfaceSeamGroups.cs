using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

/// <summary>Union-find over declared section seams and same-section exact
/// duplicate positions. Groups are ordered by section/vertex index so floating
/// summation is deterministic. Different regional offsets are averaged, and
/// a protected or inactive boundary sample locks that group to the base mesh.</summary>
internal static class SurfaceSeamGroups
{
    internal static void Reconcile(CreatureGeometry geometry,Dictionary<int,Vector3[]> offsets,
        Dictionary<int,float[]> cracks)
    {
        var sections=geometry.Sections.OrderBy(s=>s.Index).ToArray();
        var starts=new Dictionary<int,int>();var count=0;
        foreach(var s in sections){starts.Add(s.Index,count);count+=s.Mesh.Vertices.Count;}
        var parents=Enumerable.Range(0,count).ToArray();
        int Root(int i)
        {
            while(parents[i]!=i){parents[i]=parents[parents[i]];i=parents[i];}
            return i;
        }
        void Join(int a,int b)
        {
            a=Root(a);b=Root(b);
            if(a!=b)parents[Math.Max(a,b)]=Math.Min(a,b);
        }
        foreach(var s in sections)
        {
            var seen=new Dictionary<Vector3,int>();var start=starts[s.Index];
            for(var i=0;i<s.Mesh.Vertices.Count;i++)
            {
                var p=s.Mesh.Vertices[i];
                if(seen.TryGetValue(p,out var other))Join(start+i,other);
                else seen.Add(p,start+i);
            }
        }
        foreach(var seam in geometry.Seams)
        for(var i=0;i<seam.FirstIndices.Count;i++)
            Join(starts[seam.First]+seam.FirstIndices[i],starts[seam.Second]+seam.SecondIndices[i]);
        var groups=new Dictionary<int,List<(int Section,int Vertex)>>();
        foreach(var s in sections)
        for(var i=0;i<s.Mesh.Vertices.Count;i++)
        {
            var root=Root(starts[s.Index]+i);
            if(!groups.TryGetValue(root,out var members))groups.Add(root,members=[]);
            members.Add((s.Index,i));
        }
        foreach(var group in groups.Values.Where(g=>g.Count>1))
        {
            var vectors=group.Select(v=>offsets[v.Section][v.Vertex]).ToArray();
            var offset=vectors.Any(v=>v==Vector3.Zero)?Vector3.Zero:
                vectors.Aggregate(Vector3.Zero,(a,b)=>a+b)/vectors.Length;
            // Keep the common displacement within the strictest local bound.
            var max=vectors.Min(v=>v.Length());
            if(offset.Length()>max&&max>0)offset=Vector3.Normalize(offset)*max;
            var crack=group.Average(v=>cracks[v.Section][v.Vertex]);
            foreach(var v in group){offsets[v.Section][v.Vertex]=offset;cracks[v.Section][v.Vertex]=crack;}
        }
    }
}
