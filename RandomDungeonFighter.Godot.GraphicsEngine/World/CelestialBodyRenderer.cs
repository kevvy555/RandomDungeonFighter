using Godot;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>One coarse sphere and label per existing celestial body. Near patches replace only a local shell window.</summary>
public sealed class CelestialBodyRenderer
{
    private sealed record BodyNode(CelestialBodyVisual Data, Node3D Node, Label3D Label, ShaderMaterial Material);
    private readonly Dictionary<Guid, BodyNode> _nodes = new();

    public CelestialBodyRenderer(Node3D root, SpatialManager spatial, RenderCoordinateMapper mapper)
    {
        ArgumentNullException.ThrowIfNull(root);
        var shader = new Shader { Code = """
            shader_type spatial;
            uniform vec4 body_color : source_color;
            uniform bool cut_enabled = false;
            uniform bool debug_enabled = false;
            uniform vec3 cut_center;
            uniform vec3 cut_half;
            varying vec3 local_point;
            void vertex() { local_point = VERTEX; }
            void fragment() {
                vec3 d = abs(local_point - cut_center);
                if (cut_enabled && all(lessThanEqual(d, cut_half))) { discard; }
                ALBEDO = debug_enabled ? vec3(0.0) : body_color.rgb;
                EMISSION = debug_enabled ? body_color.rgb : vec3(0.0);
                ROUGHNESS = 1.0;
            }
            """ };
        foreach (var (region, sphere) in spatial.FindAllSphereRegions())
        {
            var data = CelestialBodyVisual.FromRegion(region, sphere, mapper.SegmentSize);
            var radius = data.RadiusTiles * mapper.UnitsPerTile;
            var node = new Node3D { Name = $"Body_{data.Id:N}" };
            var material = new ShaderMaterial { Shader = shader };
            material.SetShaderParameter("body_color", data.Color);
            node.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = radius, Height = radius * 2, RadialSegments = 48, Rings = 24 },
                MaterialOverride = material
            });
            var label = new Label3D
            {
                Text = data.Name, Position = Vector3.Up * (radius * 1.08f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                PixelSize = Math.Max(0.01f, radius / 500f), FontSize = 32
            };
            node.AddChild(label);
            root.AddChild(node);
            _nodes.Add(data.Id, new(data,node,label,material));
        }
        UpdateOrigin(mapper);
    }

    public IEnumerable<CelestialBodyVisual> Bodies => _nodes.Values.Select(x => x.Data);

    public void SetExteriorVisible(bool visible)
    {
        foreach(var body in _nodes.Values)body.Node.Visible=visible;
    }

    public void SetDebug(bool debug)
    {
        foreach(var body in _nodes.Values)body.Material.SetShaderParameter("debug_enabled",debug);
    }

    public void UpdateOrigin(RenderCoordinateMapper mapper)
    {
        foreach (var body in _nodes.Values)
            body.Node.Position = body.Data.RenderCenter(mapper);
    }

    public void SetLocalWindow(RenderCoordinateMapper mapper, SpatialCoordinate? center, float halfTiles)
    {
        foreach (var body in _nodes.Values)
        {
            body.Material.SetShaderParameter("cut_enabled", center.HasValue);
            if (center is { } position)
            {
                var cut = mapper.ToRender(position) - body.Node.Position;
                body.Material.SetShaderParameter("cut_center", cut);
                body.Material.SetShaderParameter("cut_half", Vector3.One * (halfTiles * mapper.UnitsPerTile));
                body.Label.Visible = body.Data.SurfaceDistance(position, mapper.SegmentSize) > halfTiles;
            }
            else body.Label.Visible = true;
        }
    }
}
