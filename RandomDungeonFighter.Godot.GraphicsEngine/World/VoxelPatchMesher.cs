using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Combined exposed-face geometry. Coordinates are relative to the patch origin.</summary>
public sealed record VoxelMeshData(Vector3[] Vertices, Vector3[] Normals, Color[] Colors, int[] Indices)
{
    public int FaceCount => Indices.Length / 6;
}

/// <summary>Presentation filters for exposed rock faces. No terrain is removed.</summary>
public readonly record struct VoxelFaceVisibility(bool Floor,bool InteriorWalls,bool ExteriorWalls)
{
    public static VoxelFaceVisibility All=>new(true,true,true);
    public bool Includes(SegmentTileKind neighbor,int normalZ)=>neighbor switch
    {
        SegmentTileKind.Rock=>false,
        SegmentTileKind.Space=>ExteriorWalls,
        _=>normalZ==1?Floor:InteriorWalls
    };
}

public static class VoxelPatchMesher
{
    private static readonly (int X, int Y, int Z)[] Directions =
        [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)];

    public static VoxelMeshData Build(VoxelPatch patch, int segmentSize,
        Func<SegmentAddress, ISegmentVolume> getVolume, Func<DefinitionId?, Color> getColor,
        VoxelFaceVisibility? visibility=null, (long Segment,int Local)? upperLayer=null)
    {
        ArgumentNullException.ThrowIfNull(getVolume);
        ArgumentNullException.ThrowIfNull(getColor);
        var cache = new Dictionary<SegmentAddress, ISegmentVolume>();
        ISegmentVolume Volume(VoxelAddress cell)
        {
            if (!cache.TryGetValue(cell.Segment, out var volume))
            {
                volume = getVolume(cell.Segment);
                if (volume.Address != cell.Segment || volume.Size != segmentSize)
                    throw new InvalidOperationException("Mismatched physical volume.");
                cache.Add(cell.Segment, volume);
            }
            return volume;
        }
        SegmentTileKind Kind(VoxelAddress cell)=>Volume(cell).GetKind(cell.X,cell.Y,cell.Z);
        var faces=visibility??VoxelFaceVisibility.All;

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color>();
        var indices = new List<int>();
        for (var z = 0; z < VoxelPatch.Size; z++)
        for (var y = 0; y < VoxelPatch.Size; y++)
        for (var x = 0; x < VoxelPatch.Size; x++)
        {
            var cell = patch.Minimum.Offset(x, y, z, segmentSize);
            // Only presentation is cut away; neighbor queries still see the real rock.
            if (upperLayer is { } limit && (cell.Segment.SegZ > limit.Segment ||
                cell.Segment.SegZ == limit.Segment && cell.Z > limit.Local)) continue;
            if (Kind(cell)!=SegmentTileKind.Rock) continue;
            Color? color = null;
            foreach (var (dx,dy,dz) in Directions)
            {
                var neighbor = cell.Offset(dx,dy,dz,segmentSize);
                if (!faces.Includes(Kind(neighbor),dz)) continue;
                color ??= getColor(Volume(cell).GetSolidMaterial(cell.X,cell.Y,cell.Z));
                var center = RenderCoordinateMapper.DirectionToRender(new Vector3(x+.5f,y+.5f,z+.5f));
                var normal = RenderCoordinateMapper.DirectionToRender(new Vector3(dx,dy,dz));
                AddFace(center, normal, color.Value, vertices, normals, colors, indices);
            }
        }
        return new(vertices.ToArray(), normals.ToArray(), colors.ToArray(), indices.ToArray());
    }

    private static void AddFace(Vector3 center, Vector3 normal, Color color,
        List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<int> indices)
    {
        var u = Math.Abs(normal.Y) > .5f ? Vector3.Right : Vector3.Up;
        var v = normal.Cross(u);
        var p = center + normal * .5f;
        var start = vertices.Count;
        vertices.Add(p + (-u-v)*.5f);
        vertices.Add(p + ( u-v)*.5f);
        vertices.Add(p + ( u+v)*.5f);
        vertices.Add(p + (-u+v)*.5f);
        for (var i = 0; i < 4; i++)
        {
            normals.Add(normal);
            colors.Add(color);
        }
        // Godot uses clockwise front-face winding. Explicit outward normals are independent of winding.
        indices.AddRange([start,start+2,start+1,start,start+3,start+2]);
    }
}
