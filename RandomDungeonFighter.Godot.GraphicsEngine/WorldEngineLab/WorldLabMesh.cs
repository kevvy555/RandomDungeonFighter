using Godot;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Terrain;
using MineIT.Godot.GraphicsEngine.Rendering.Terrain;
using MineIT.Godot.GraphicsEngine.Rendering.Water;
using MineIT.Godot.GraphicsEngine.World.Coordinates;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public static class WorldLabMesh
{
    public static Vector3 Render(Vector3D p)=>new((float)p.X,(float)p.Y,(float)p.Z);

    public static MeshInstance3D Volume(DensityMesh density,Material material)
    {
        var mesh=new ArrayMesh();
        if(density.Indices.Length>0)
        {
            var arrays=new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=density.Vertices.Select(Render).ToArray();
            arrays[(int)Mesh.ArrayType.Normal]=density.Normals.Select(Render).ToArray();
            var indices=(int[])density.Indices.Clone();
            for(int i=0;i<indices.Length;i+=3)(indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
            arrays[(int)Mesh.ArrayType.Index]=indices;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        }
        return new MeshInstance3D {Mesh=mesh,MaterialOverride=material};
    }

    private static void AddCollision(MeshInstance3D instance)
    {
        if(instance.Mesh is not { } mesh||mesh.GetSurfaceCount()==0)return;
        instance.AddToGroup("world-lab-terrain");
        var shape=mesh.CreateTrimeshShape();
        shape.BackfaceCollision=true;
        var body=new StaticBody3D();
        body.AddChild(new CollisionShape3D {Shape=shape});
        instance.AddChild(body);
    }

    private static MeshInstance3D SolidVolume(DensityMesh density,Material material)
    {
        var instance=Volume(density,material);AddCollision(instance);return instance;
    }

    public static Node3D Hybrid(HybridDensityPatch patch,Material rock,Material shell)
    {
        var root=new Node3D();
        foreach(var chunk in patch.VolumeChunks??new[]{patch.Volume})root.AddChild(SolidVolume(chunk,rock));
        foreach(var chunk in patch.ShellChunks??new[]{patch.HeightShell})root.AddChild(SolidVolume(chunk,shell));
        return root;
    }

    public static Node3D NativeHybrid(LabSurfaceBuild surface,LabVolumeBuild volume,double radius,
        WorldLabMaterials materials,Material shell,bool showWater=true)
    {
        var native=volume.Native!;
        var root=Hybrid(volume.Patch,materials.Rock,shell);
        var frame=SurfaceTangentFrame.Create(surface.Anchor,radius);
        var min=volume.Grid.Min;var size=volume.Grid.Cells*volume.Grid.Spacing;
        for(int i=0;i<surface.Chunks.Count;i++)
        {
            var chunk=surface.Chunks[i];var geometry=native.Outside[i];
            if(geometry.Indices.Length>0)
            {
                var terrain=new MeshInstance3D {Mesh=TerrainMeshUpload.Upload(geometry),MaterialOverride=materials.Surface};
                AddCollision(terrain);root.AddChild(terrain);
            }
            var water=SurfaceWaterMeshFactory.CreateWaterEntity(chunk.Data.Coordinate,chunk.Water,chunk.Centre,
                frame,radius,materials.Water);
            if(water is not null){water.AddToGroup("world-lab-water");water.Visible=showWater;root.AddChild(water);}
            WorldLabDecoration.Add(root,chunk.Decoration,frame,radius,
                p=>p.X>=min.X&&p.X<=min.X+size&&p.Z>=min.Z&&p.Z<=min.Z+size);
        }
        root.AddChild(SolidVolume(native.Seam,materials.Rock));
        return root;
    }

    public static Node3D SurfaceChunk(LabSurfaceChunk chunk,SurfaceTangentFrame frame,double radius,WorldLabMaterials materials,bool showWater=true)
    {
        var root=new Node3D();
        var terrain=new MeshInstance3D {Mesh=TerrainMeshUpload.Upload(chunk.Mesh),MaterialOverride=materials.Surface};
        SurfaceChunkMeshFactory.ApplyChunkTransform(terrain,SurfaceTangentFrame.Create(chunk.Centre,radius),
            MineIT.WorldGeneration.Coordinates.CubeSphere.CubeSphereProjection.ToPlanetPosition(chunk.Centre,radius),frame,radius);
        AddCollision(terrain);root.AddChild(terrain);
        var water=SurfaceWaterMeshFactory.CreateWaterEntity(chunk.Data.Coordinate,chunk.Water,chunk.Centre,frame,radius,materials.Water);
        if(water is not null){water.AddToGroup("world-lab-water");water.Visible=showWater;root.AddChild(water);}
        WorldLabDecoration.Add(root,chunk.Decoration,frame,radius);
        return root;
    }
}
