using Godot;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Visible door leaves follow the same physical panel as Core collision.</summary>
public sealed class DoorPanelRenderer(Node3D root,GameSession session,TerrainMaterialPalette palette)
{
    private readonly Dictionary<(Guid,EntityId),MeshInstance3D> _nodes=new();
    private const double ViewRadius=32;

    public void Update(SpatialCoordinate player,RenderCoordinateMapper mapper,(long Segment,int Local)? upperLayer=null)
    {
        var visible=new HashSet<(Guid,EntityId)>();
        foreach(var (bodyId,body) in session.SphereDigStates)
        foreach(var door in body.Doors.AllDoors)
        {
            if(!door.IsAlive)continue;
            var panel=PhysicalDoorPanel.FromDoor(door,mapper.SegmentSize);
            if(!WorldCutaway.Includes(panel.Hinge,mapper.SegmentSize,upperLayer))continue;
            var d=SpatialCoordinateMath.RelativeTo(panel.Hinge,player,mapper.SegmentSize);
            if(Math.Abs(d.X)>ViewRadius+panel.Width||Math.Abs(d.Y)>ViewRadius+panel.Width||Math.Abs(d.Z)>ViewRadius)continue;
            var key=(bodyId,door.DoorId);
            visible.Add(key);
            if(!_nodes.TryGetValue(key,out var node))
            {
                node=new MeshInstance3D
                {
                    Mesh=new BoxMesh {Size=new Vector3(panel.Width,1,(float)(2*PhysicalDoorPanel.HalfThickness))},
                    MaterialOverride=new StandardMaterial3D {AlbedoColor=palette.GetColor(door.MaterialId),Roughness=1}
                };
                root.AddChild(node);
                _nodes.Add(key,node);
            }
            var middle=SpatialCoordinateMath.Translate(panel.Hinge,mapper.SegmentSize,
                panel.DirectionX*panel.Width/2,panel.DirectionY*panel.Width/2,.5);
            node.Position=mapper.ToRender(middle);
            node.Rotation=new Vector3(0,(float)Math.Atan2(panel.DirectionY,panel.DirectionX),0);
            node.Scale=Vector3.One*mapper.UnitsPerTile;
        }
        foreach(var key in _nodes.Keys.Where(k=>!visible.Contains(k)).ToArray())
        {
            var node=_nodes[key];root.RemoveChild(node);node.QueueFree();_nodes.Remove(key);
        }
    }
}
