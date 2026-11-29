using Godot;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>One sphere and optional label per existing celestial body, not a new universe catalogue.</summary>
public sealed class CelestialBodyRenderer
{
    private readonly Node3D _root;
    private readonly Dictionary<Guid, (CelestialBodyVisual Data, Node3D Node)> _nodes = new();

    public CelestialBodyRenderer(Node3D root, SpatialManager spatial, RenderCoordinateMapper mapper)
    {
        _root = root ?? throw new ArgumentNullException(nameof(root));
        foreach (var (region, sphere) in spatial.FindAllSphereRegions())
        {
            var data = CelestialBodyVisual.FromRegion(region, sphere, mapper.SegmentSize);
            var radius = data.RadiusTiles * mapper.UnitsPerTile;
            var node = new Node3D { Name = $"Body_{data.Id:N}" };
            var mesh = new SphereMesh { Radius = radius, Height = radius * 2, RadialSegments = 48, Rings = 24 };
            node.AddChild(new MeshInstance3D
            {
                Mesh = mesh,
                MaterialOverride = new StandardMaterial3D { AlbedoColor = data.Color, Roughness = 1 }
            });
            node.AddChild(new Label3D
            {
                Text = data.Name, Position = Vector3.Up * (radius * 1.08f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                PixelSize = Math.Max(0.01f, radius / 500f),
                FontSize = 32
            });
            _root.AddChild(node);
            _nodes.Add(data.Id, (data, node));
        }
        UpdateOrigin(mapper);
    }

    public IEnumerable<CelestialBodyVisual> Bodies => _nodes.Values.Select(x => x.Data);

    public void UpdateOrigin(RenderCoordinateMapper mapper)
    {
        foreach (var (data, node) in _nodes.Values)
            node.Position = data.RenderCenter(mapper);
    }

    /// <summary>Local physical geometry can replace the coarse representation without changing body identity.</summary>
    public void SetLocalBody(Guid? localBody)
    {
        foreach (var (data, node) in _nodes.Values)
            node.Visible = data.Id != localBody;
    }
}
