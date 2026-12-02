using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;
using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Local presentation of existing physical drops; no independent loot state.</summary>
internal sealed class PhysicalDropRenderer(Node3D parent,TerrainMaterialPalette palette,
    Func<EntityId,ItemInstance?>? resolveItem)
{
    private readonly Dictionary<Guid,MeshInstance3D> _meshes=new();
    private readonly Dictionary<Guid,(Node3D Node,DetachedAnatomyShape Shape)> _limbs=new();

    public void Refresh(CelestialBodyState? body,SpatialCoordinate player,RenderCoordinateMapper mapper,(long Segment,int Local)? upperLayer=null)
    {
        var visible=new HashSet<Guid>();
        var limbs=new HashSet<Guid>();
        if(body is not null)
        {
            foreach(var obj in body.PlacedObjects)
                if(obj.IsActive&&obj.PhysicalPosition is { } pos)
                {
                    if(obj.DetachedAnatomy is { } shape)AddLimb(obj.ObjectId,pos,shape,player,mapper,limbs,upperLayer);
                    else Add(obj.ObjectId,PhysicalObjectBox.FromPlaced(obj),obj.MaterialId,player,mapper,visible,upperLayer);
                }
            foreach(var chunk in body.ResourceChunks)
                if(chunk.IsActive&&chunk.Position.IsValid)
                    Add(chunk.Id.Value,PhysicalObjectBox.FromDimensions(chunk.Position,chunk.Width,chunk.Height,chunk.Depth),chunk.MaterialId,player,mapper,visible,upperLayer);
            foreach(var drop in body.DroppedItems)
                if(drop.IsActive&&drop.UsesPhysicalPosition&&drop.Position.IsValid)
                {
                    var item=resolveItem?.Invoke(drop.ItemId);
                    if(item is null||!item.Parts.TryGetValue(item.RootPartId,out var part))continue;
                    Add(drop.Id.Value,PhysicalObjectBox.FromDimensions(drop.Position,part.Width,part.Height,part.Depth),part.MaterialId,player,mapper,visible,upperLayer);
                }
        }
        foreach(var id in _meshes.Keys.Where(id=>!visible.Contains(id)).ToArray())Remove(id);
        foreach(var id in _limbs.Keys.Where(id=>!limbs.Contains(id)).ToArray())RemoveLimb(id);
    }

    private void AddLimb(Guid id,SpatialCoordinate position,DetachedAnatomyShape shape,SpatialCoordinate player,
        RenderCoordinateMapper mapper,HashSet<Guid> visible,(long Segment,int Local)? upperLayer)
    {
        if(!position.IsValid||!WorldCutaway.Includes(position,mapper.SegmentSize,upperLayer))return;
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(position,player,mapper.SegmentSize);
        if(x*x+y*y+z*z>24*24||!visible.Add(id))return;
        if(!_limbs.TryGetValue(id,out var limb)||!ReferenceEquals(limb.Shape,shape))
        {
            RemoveLimb(id);
            var node=DetachedLimbVisual.Build(shape,palette);
            parent.AddChild(node);limb=(node,shape);_limbs.Add(id,limb);
        }
        limb.Node.Position=mapper.ToRender(position);
        limb.Node.Rotation=new Vector3(MathF.PI/2,0,0);
        limb.Node.Scale=Vector3.One*(shape.TilesPerMetre*mapper.UnitsPerTile);
    }

    private void RemoveLimb(Guid id)
    {
        if(!_limbs.Remove(id,out var limb))return;
        limb.Node.GetParent()?.RemoveChild(limb.Node);limb.Node.QueueFree();
    }

    private void Add(Guid id,PhysicalObjectBox box,DefinitionId material,SpatialCoordinate player,
        RenderCoordinateMapper mapper,HashSet<Guid> visible,(long Segment,int Local)? upperLayer)
    {
        if(!box.Center.IsValid||!WorldCutaway.Includes(box.Center,mapper.SegmentSize,upperLayer))return;
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(box.Center,player,mapper.SegmentSize);
        if(x*x+y*y+z*z>24*24||!visible.Add(id))return;
        if(!_meshes.TryGetValue(id,out var mesh))
        {
            mesh=new MeshInstance3D{Mesh=new BoxMesh{Size=Vector3.One},
                MaterialOverride=new StandardMaterial3D{AlbedoColor=palette.GetColor(material)}};
            parent.AddChild(mesh);_meshes.Add(id,mesh);
        }
        mesh.Position=mapper.ToRender(box.Center);
        mesh.Scale=new Vector3(box.Size.X,box.Size.Z,box.Size.Y)*mapper.UnitsPerTile;
    }

    private void Remove(Guid id)
    {
        if(!_meshes.Remove(id,out var mesh))return;
        mesh.GetParent()?.RemoveChild(mesh);mesh.QueueFree();
    }
    public void Clear()
    {
        foreach(var id in _meshes.Keys.ToArray())Remove(id);
        foreach(var id in _limbs.Keys.ToArray())RemoveLimb(id);
    }
}
