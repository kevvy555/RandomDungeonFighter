using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Bounded local mesh window; dirty patches rebuild in nearest-first batches.</summary>
public sealed class VoxelPatchRenderer
{
    private readonly Node3D _root;
    private readonly Func<SegmentAddress, ISegmentVolume> _getVolume;
    private readonly Func<DefinitionId?, Color> _getColor;
    private readonly StandardMaterial3D _material = new() { VertexColorUseAsAlbedo = true, Roughness = 1 };
    private readonly Dictionary<VoxelPatch, MeshInstance3D?> _built = new();
    private readonly HashSet<VoxelPatch> _dirty = new();
    private IReadOnlyList<VoxelPatch> _desired = Array.Empty<VoxelPatch>();
    private VoxelPatch? _center;
    private int _radius = -1;

    public VoxelPatchRenderer(Node3D root, Func<SegmentAddress, ISegmentVolume> getVolume,
        Func<DefinitionId?, Color> getColor)
    {
        _root = root;
        _getVolume = getVolume;
        _getColor = getColor;
    }

    public int BuiltCount => _built.Count;
    public void SetDebug(bool debug)=>_material.ShadingMode=debug
        ?BaseMaterial3D.ShadingModeEnum.Unshaded:BaseMaterial3D.ShadingModeEnum.PerPixel;

    public void Update(SpatialCoordinate focus, RenderCoordinateMapper mapper, int radius = 2, int buildsPerFrame = 4)
    {
        if (buildsPerFrame < 1) throw new ArgumentOutOfRangeException(nameof(buildsPerFrame));
        var center = VoxelPatch.Containing(VoxelAddress.FromPosition(focus, mapper.SegmentSize), mapper.SegmentSize);
        if (_center != center || _radius != radius)
        {
            _center = center;
            _radius = radius;
            _desired = VoxelPatch.Around(focus, mapper.SegmentSize, radius);
            var desired = _desired.ToHashSet();
            foreach (var patch in _built.Keys.Where(p => !desired.Contains(p)).ToArray())
                Remove(patch);
            _dirty.IntersectWith(desired);
        }

        foreach (var patch in _desired)
        {
            if (_built.ContainsKey(patch) && !_dirty.Contains(patch)) continue;
            Rebuild(patch, mapper);
            if (--buildsPerFrame == 0) break;
        }
        UpdateOrigin(mapper);
    }

    public void Invalidate(VoxelAddress voxel, int segmentSize)
    {
        foreach (var patch in VoxelPatch.Affected(voxel, segmentSize))
            if (_built.ContainsKey(patch))
                _dirty.Add(patch);
    }

    public void UpdateOrigin(RenderCoordinateMapper mapper)
    {
        foreach (var (patch, node) in _built)
            if (node is not null)
                node.Position = mapper.ToRender(patch.Origin);
    }

    public void InvalidateAll()
    {
        _dirty.UnionWith(_built.Keys);
    }

    public bool IsWindowBuilt => _desired.Count > 0 && _desired.All(p => _built.ContainsKey(p));

    public void Clear()
    {
        foreach (var patch in _built.Keys.ToArray()) Remove(patch);
        _dirty.Clear();
        _desired = Array.Empty<VoxelPatch>();
        _center = null;
    }

    private void Remove(VoxelPatch patch)
    {
        if (_built.Remove(patch, out var node) && node is not null)
        {
            _root.RemoveChild(node);
            node.QueueFree();
        }
        _dirty.Remove(patch);
    }

    private void Rebuild(VoxelPatch patch, RenderCoordinateMapper mapper)
    {
        var geometry = VoxelPatchMesher.Build(patch, mapper.SegmentSize, _getVolume, _getColor);
        Remove(patch);
        if (geometry.FaceCount == 0)
        {
            _built[patch] = null;
            return;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = geometry.Vertices;
        arrays[(int)Mesh.ArrayType.Normal] = geometry.Normals;
        arrays[(int)Mesh.ArrayType.Color] = geometry.Colors;
        arrays[(int)Mesh.ArrayType.Index] = geometry.Indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var node = new MeshInstance3D
        {
            Mesh = mesh, MaterialOverride = _material,
            Position = mapper.ToRender(patch.Origin),
            Scale = Vector3.One * mapper.UnitsPerTile
        };
        _root.AddChild(node);
        _built[patch] = node;
    }
}
