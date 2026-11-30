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

    public void Refresh(CelestialBodyState? body,SpatialCoordinate player,RenderCoordinateMapper mapper)
    {
        var visible=new HashSet<Guid>();
        if(body is not null)
        {
            foreach(var obj in body.PlacedObjects)
                if(obj.IsActive&&obj.PhysicalPosition is { } pos)
                    Add(obj.ObjectId,pos,obj.MaterialId,new((float)obj.PhysicalWidth,(float)obj.PhysicalHeight,(float)obj.PhysicalDepth),player,mapper,visible);
            foreach(var chunk in body.ResourceChunks)
                if(chunk.IsActive&&chunk.Position.IsValid)
                    Add(chunk.Id.Value,chunk.Position,chunk.MaterialId,new((float)chunk.Width,(float)chunk.Height,(float)chunk.Depth),player,mapper,visible);
            foreach(var drop in body.DroppedItems)
                if(drop.IsActive&&drop.UsesPhysicalPosition&&drop.Position.IsValid)
                {
                    var item=resolveItem?.Invoke(drop.ItemId);
                    if(item is null||!item.Parts.TryGetValue(item.RootPartId,out var part))continue;
                    Add(drop.Id.Value,drop.Position,part.MaterialId,new((float)part.Width,(float)part.Height,(float)part.Depth),player,mapper,visible);
                }
        }
        foreach(var id in _meshes.Keys.Where(id=>!visible.Contains(id)).ToArray())Remove(id);
    }

    private void Add(Guid id,SpatialCoordinate position,DefinitionId material,Vector3 size,SpatialCoordinate player,
        RenderCoordinateMapper mapper,HashSet<Guid> visible)
    {
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(position,player,mapper.SegmentSize);
        if(x*x+y*y+z*z>24*24||!visible.Add(id))return;
        if(!_meshes.TryGetValue(id,out var mesh))
        {
            mesh=new MeshInstance3D{Mesh=new BoxMesh{Size=Vector3.One},
                MaterialOverride=new StandardMaterial3D{AlbedoColor=palette.GetColor(material)}};
            parent.AddChild(mesh);_meshes.Add(id,mesh);
        }
        mesh.Position=mapper.ToRender(position);
        mesh.Scale=new Vector3(Math.Clamp(size.X,.04f,.8f),Math.Clamp(size.Y,.04f,.8f),Math.Clamp(size.Z,.04f,.8f))*mapper.UnitsPerTile;
    }

    private void Remove(Guid id)
    {
        if(!_meshes.Remove(id,out var mesh))return;
        mesh.GetParent()?.RemoveChild(mesh);mesh.QueueFree();
    }
    public void Clear(){foreach(var id in _meshes.Keys.ToArray())Remove(id);}
}
