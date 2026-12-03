using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

/// <summary>Keep embedded face attachments registered to their original carapace
/// vertex after rest displacement. Translate each entire chain and its pivots
/// together, preserving its existing local shape, skin weights and internal seams.</summary>
public static class ArachnidSurfaceAnchors
{
    public static BakedCreatureSurface Follow(ArachnidGeometry original,BakedCreatureSurface baked)
    {
        ArgumentNullException.ThrowIfNull(original);ArgumentNullException.ThrowIfNull(baked);
        if(ReferenceEquals(original.Geometry,baked.Geometry)||original.FaceAnchors.Count==0)return baked;
        var before=original.Geometry.Sections.Single(s=>s.Name=="Carapace");
        var after=baked.Geometry.Section(before.Index);
        var sectionOffsets=new Dictionary<int,Vector3>();
        var boneOffsets=new Dictionary<int,Vector3>();
        foreach(var anchor in original.FaceAnchors)
        {
            var index=anchor.CarapaceVertex;
            var delta=after.Mesh.Vertices[index]-before.Mesh.Vertices[index];
            if(delta==Vector3.Zero)continue;
            foreach(var section in anchor.Sections)sectionOffsets.Add(section,delta);
            foreach(var bone in anchor.Bones)boneOffsets.Add(bone,delta);
        }
        if(sectionOffsets.Count==0)return baked;
        var sections=baked.Geometry.Sections.Select(s=>sectionOffsets.TryGetValue(s.Index,out var delta)?
            s with {Mesh=new MorphMesh(s.Mesh.Vertices.Select(v=>v+delta),s.Mesh.Indices,s.Mesh.Uvs)}:s);
        var skeleton=new IndexedBodySkeleton(baked.Geometry.Skeleton.Bones.Select(b=>
            boneOffsets.TryGetValue(b.Index,out var delta)?b with {Pivot=b.Pivot+delta}:b));
        // The material field is intentionally retained in its sampled rest domain.
        return baked with {Geometry=new CreatureGeometry(skeleton,sections,baked.Geometry.Seams)};
    }
}
