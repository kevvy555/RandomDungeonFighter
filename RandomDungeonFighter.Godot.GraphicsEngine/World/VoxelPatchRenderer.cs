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
    private readonly LegacyWorldTextures? _textures;
    private readonly int _worldSeed;
    private readonly ShaderMaterial? _texturedMaterial;
    private bool _debug;
    private readonly StandardMaterial3D _material = new() { VertexColorUseAsAlbedo = true, Roughness = 1 };
    private readonly StandardMaterial3D _contourMaterial=new()
    {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=new Color(.25f,.9f,1)};
    private VoxelFaceVisibility _visibility=VoxelFaceVisibility.All;
    private bool _contours;
    private (long Segment,int Local)? _upperLayer;
    private readonly Dictionary<VoxelPatch, MeshInstance3D?> _built = new();
    private readonly HashSet<VoxelPatch> _dirty = new();
    private IReadOnlyList<VoxelPatch> _desired = Array.Empty<VoxelPatch>();
    private VoxelPatch? _center;
    private int _radius = -1;

    public VoxelPatchRenderer(Node3D root, Func<SegmentAddress, ISegmentVolume> getVolume,
        Func<DefinitionId?, Color> getColor,LegacyWorldTextures? textures=null,int worldSeed=0)
    {
        _root = root;
        _getVolume = getVolume;
        _getColor = getColor;
        _textures=textures;
        _worldSeed=worldSeed;
        if(textures?.Array is { } array)
        {
            _texturedMaterial=new ShaderMaterial{Shader=new Shader{Code="""
                shader_type spatial;
                uniform sampler2DArray terrain_tiles : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
                uniform bool debug_enabled=false;
                void fragment() {
                    vec3 color = UV2.x > 0.5 ? texture(terrain_tiles,vec3(UV,UV2.x)).rgb : COLOR.rgb;
                    ALBEDO = debug_enabled ? vec3(0.0) : color;
                    EMISSION = debug_enabled ? COLOR.rgb : vec3(0.0);
                    ROUGHNESS = 1.0;
                }
                """}};
            _texturedMaterial.SetShaderParameter("terrain_tiles",array);
        }
    }

    public int BuiltCount => _built.Count;
    public void SetDebug(bool debug)
    {
        if(_debug==debug)return;
        _debug=debug;
        _material.ShadingMode=debug?BaseMaterial3D.ShadingModeEnum.Unshaded:BaseMaterial3D.ShadingModeEnum.PerPixel;
        _texturedMaterial?.SetShaderParameter("debug_enabled",debug);
    }

    public void SetOptions(VoxelFaceVisibility visibility,bool contours,(long Segment,int Local)? upperLayer=null)
    {
        if(_visibility==visibility&&_contours==contours&&_upperLayer==upperLayer)return;
        _visibility=visibility;_contours=contours;_upperLayer=upperLayer;InvalidateAll();
    }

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
        var geometry = VoxelPatchMesher.Build(patch, mapper.SegmentSize, _getVolume, _getColor,_visibility,_upperLayer,_textures is null?null:(cell,material,neighbor,floor,structure)=>_textures.Resolve(cell,material,neighbor,floor,structure,_worldSeed));
        Remove(patch);
        if (geometry.FaceCount == 0)
        {
            _built[patch] = null;
            return;
        }
        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = geometry.Vertices;
        arrays[(int)Mesh.ArrayType.Normal] = geometry.Normals;
        arrays[(int)Mesh.ArrayType.Color] = geometry.Colors;
        arrays[(int)Mesh.ArrayType.Index] = geometry.Indices;
        arrays[(int)Mesh.ArrayType.TexUV]=geometry.UVs;
        arrays[(int)Mesh.ArrayType.TexUV2]=geometry.TextureLayers;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0,(Material?)_texturedMaterial??_material);
        if(_contours)AddContours(mesh,geometry);
        var node = new MeshInstance3D
        {
            Mesh = mesh,
            Position = mapper.ToRender(patch.Origin),
            Scale = Vector3.One * mapper.UnitsPerTile
        };
        _root.AddChild(node);
        _built[patch] = node;
    }

    private void AddContours(ArrayMesh mesh,VoxelMeshData geometry)
    {
        var vertices=new Vector3[geometry.FaceCount*8];
        for(var face=0;face<geometry.FaceCount;face++)
        for(var edge=0;edge<4;edge++)
        {
            var start=face*4;
            var offset=geometry.Normals[start]*.002f;
            vertices[face*8+edge*2]=geometry.Vertices[start+edge]+offset;
            vertices[face*8+edge*2+1]=geometry.Vertices[start+(edge+1)%4]+offset;
        }
        var lines=new global::Godot.Collections.Array();
        lines.Resize((int)Mesh.ArrayType.Max);lines[(int)Mesh.ArrayType.Vertex]=vertices;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines,lines);
        mesh.SurfaceSetMaterial(1,_contourMaterial);
    }
}
