using Godot;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Legacy multiplayer synchronizes position and identity only. Use a blue
/// primitive actor, not fabricated remote anatomy/equipment or a second simulation.</summary>
public sealed class RemotePlayerRenderer(Node3D root)
{
    private readonly Dictionary<Guid, MeshInstance3D> _nodes = new();
    private const double DrawRadius = 64;

    public void Refresh(SpatialCoordinate player, RenderCoordinateMapper mapper,
        IEnumerable<PlayerState> states)
    {
        var visible = new HashSet<Guid>();
        foreach (var state in states)
        {
            if (!state.TryGetPhysicalCoordinate(mapper.SegmentSize, out var position)) continue;
            var (x, y, z) = SpatialCoordinateMath.RelativeTo(position, player, mapper.SegmentSize);
            if (x*x + y*y + z*z > DrawRadius*DrawRadius || !visible.Add(state.PlayerId)) continue;
            if (!_nodes.TryGetValue(state.PlayerId, out var node))
            {
                node = new MeshInstance3D
                {
                    Mesh = new CapsuleMesh { Radius = .28f, Height = .7f },
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#79aee8"), Roughness = .8f }
                };
                root.AddChild(node);
                _nodes.Add(state.PlayerId, node);
            }
            node.Position = mapper.ToRender(position);
            node.Scale = Vector3.One * mapper.UnitsPerTile;
        }
        foreach (var id in _nodes.Keys.Where(id => !visible.Contains(id)).ToArray())
        {
            var node = _nodes[id];
            root.RemoveChild(node);
            node.QueueFree();
            _nodes.Remove(id);
        }
    }

    public void Clear()
    {
        foreach (var node in _nodes.Values)
        {
            root.RemoveChild(node);
            node.QueueFree();
        }
        _nodes.Clear();
    }
}
