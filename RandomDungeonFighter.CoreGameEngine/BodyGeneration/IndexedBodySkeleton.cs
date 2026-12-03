using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Stable ordinal within one structural configuration. Names are
/// diagnostic/attachment identities and are not tied to a fixed anatomical enum.</summary>
public sealed record IndexedBodyBone(int Index,int? Parent,Vector3 Pivot,string Name);

/// <summary>Shared engine-independent rest graph for humanoid and variable
/// creature anatomy. Parents must precede children; rest rotations are identity.</summary>
public sealed class IndexedBodySkeleton
{
    public IReadOnlyList<IndexedBodyBone> Bones {get;}

    public IndexedBodySkeleton(IEnumerable<IndexedBodyBone> bones)
    {
        ArgumentNullException.ThrowIfNull(bones);
        var values=bones.ToArray();
        if(values.Length==0)throw new ArgumentException("A skeleton requires a root.",nameof(bones));
        var names=new HashSet<string>(StringComparer.Ordinal);
        for(var i=0;i<values.Length;i++)
        {
            var b=values[i];
            if(b is null||b.Index!=i||!MorphMesh.Finite(b.Pivot)||string.IsNullOrWhiteSpace(b.Name)||
                !names.Add(b.Name)|| (i==0?b.Parent is not null:b.Parent is null or <0||b.Parent>=i))
                throw new ArgumentException("Invalid parent-ordered anatomical skeleton.",nameof(bones));
        }
        Bones=Array.AsReadOnly(values);
    }

    public Vector3 LocalRest(int index)
    {
        var b=Bones[index];
        return b.Pivot-(b.Parent is { } p?Bones[p].Pivot:Vector3.Zero);
    }

    /// <summary>CPU reference transforms, matching native inverse binds.
    /// System.Numerics row-vector convention.</summary>
    public Matrix4x4[] SkinMatrices(IReadOnlyDictionary<int,Quaternion> rotations)
    {
        ArgumentNullException.ThrowIfNull(rotations);
        foreach(var (index,q) in rotations)
            if(index<0||index>=Bones.Count||!float.IsFinite(q.LengthSquared())||q.LengthSquared()<1e-12f)
                throw new ArgumentException("Invalid pose rotation.",nameof(rotations));
        var globals=new Matrix4x4[Bones.Count];
        var result=new Matrix4x4[Bones.Count];
        foreach(var b in Bones)
        {
            var i=b.Index;
            var q=Quaternion.Normalize(rotations.GetValueOrDefault(i,Quaternion.Identity));
            var local=Matrix4x4.CreateFromQuaternion(q)*Matrix4x4.CreateTranslation(LocalRest(i));
            globals[i]=b.Parent is { } p?local*globals[p]:local;
            result[i]=Matrix4x4.CreateTranslation(-b.Pivot)*globals[i];
        }
        return result;
    }
}
