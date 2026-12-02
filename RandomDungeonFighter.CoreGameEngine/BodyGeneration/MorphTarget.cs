using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct VertexDelta(int Index,Vector3 Offset);

/// <summary>Sparse displacement from a fixed reference, never from the previous slider state.</summary>
public sealed class MorphTarget
{
    public string Name {get;}
    public IReadOnlyList<VertexDelta> Deltas {get;}
    public MorphTarget(string name,IEnumerable<VertexDelta> deltas)
    {
        Name=name;
        var values=deltas.ToArray();
        if(string.IsNullOrWhiteSpace(name)||values.Any(d=>d.Index<0||!MorphMesh.Finite(d.Offset))||
           values.Select(d=>d.Index).Distinct().Count()!=values.Length)
            throw new ArgumentException("Invalid morph target.");
        Deltas=Array.AsReadOnly(values);
    }

    public static MorphTarget Between(string name,IReadOnlyList<Vector3> from,IReadOnlyList<Vector3> to)
    {
        if(from.Count!=to.Count)throw new ArgumentException("Morph topology mismatch.");
        return new(name,Enumerable.Range(0,from.Count).Select(i=>new VertexDelta(i,to[i]-from[i]))
            .Where(d=>d.Offset!=Vector3.Zero));
    }

    public static Vector3[] Blend(MorphMesh basis,IEnumerable<(MorphTarget Target,float Weight)> targets)
    {
        var result=basis.Vertices.ToArray();
        foreach(var (target,weight) in targets)
        {
            if(!float.IsFinite(weight)||weight<0||weight>1)throw new ArgumentOutOfRangeException(nameof(targets));
            foreach(var d in target.Deltas)
            {
                if(d.Index>=result.Length)throw new ArgumentException("Morph topology mismatch.");
                result[d.Index]+=d.Offset*weight;
            }
        }
        return result;
    }
}
