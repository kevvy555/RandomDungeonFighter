using Godot;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Terrain;
using WorldEngine.Spatial;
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
                p=>p.X>=min.X&&p.X<=min.X+size&&p.Z>=min.Z&&p.Z<=min.Z+size,
                new LabSurfaceProjection(geometry,Transform3D.Identity).Project);
        }
        root.AddChild(SolidVolume(native.Seam,materials.Rock));
        return root;
    }

    public static Node3D SparseBody(BodyVolumeSceneBuild build,string planetId,double radius,WorldLabMaterials materials,bool showWater)
    {
        var root=new Node3D();
        foreach(var part in SparseParts(build,planetId,radius,materials,showWater))root.AddChild(part);
        return root;
    }

    public static string SparseVolumeName(BodyVolumeChunk key)=>$"Volume_{key.X}_{key.Y}_{key.Z}";

    public static IEnumerable<Node3D> SparseParts(BodyVolumeSceneBuild build,string planetId,double radius,WorldLabMaterials materials,bool showWater,Func<string,bool>? include=null)
    {
        var frame=new LocalPlanetFrame(planetId,radius,build.Surface.Anchor);
        var tangent=SurfaceTangentFrame.Create(build.Surface.Anchor,radius);
        // The clipped height geometry already carries the source biome weights,
        // masks and UVs in the active render frame. Use those attributes for the
        // replacement mesh instead of an unrelated flat rock material.
        var origin=BodyVolumeChunk.At(frame.Anchor).Origin;
        var sourceVertices=build.Join.Clips.SelectMany(c=>c.OriginalBody).Select(v=>
        {
            v.Position=Render(frame.ToLocal(origin.Translate(new(v.Position.X,v.Position.Y,v.Position.Z))));
            return v;
        }).ToArray();
        foreach(var pair in build.Chunks)
        {
            var key=pair.Key;var name=SparseVolumeName(key);
            if(include is not null&&!include(name))continue;
            var node=new Node3D {Name=name};
            Vector3 Axis(Vector3D axis)=>new((float)Vector3D.Dot(axis,frame.East),(float)Vector3D.Dot(axis,frame.Up),(float)Vector3D.Dot(axis,frame.North));
            node.Transform=new(new Basis(Axis(new(1,0,0)),Axis(new(0,1,0)),Axis(new(0,0,1))),Render(frame.ToLocal(key.Origin)));
            foreach(var mesh in new[]{pair.Value}.Concat(build.Join.Seams[key]))
            {
                var labels=build.GeologicalFaces[mesh];
                if(sourceVertices.Length==0)
                {
                    var fallback=labels.Select(n=>n=="surface"?"weathered_rock":n).ToArray();
                    var geology=LabGeologyAppearance.MeshFor(mesh,fallback,materials.Geology);
                    AddCollision(geology);node.AddChild(geology);
                    continue;
                }
                var template=sourceVertices.MinBy(v=>v.Position.DistanceSquaredTo(node.Position));
                var top=mesh.Indices.Where((_,i)=>labels[i/3]=="surface").ToArray();
                if(top.Length>0)node.AddChild(SparseTerrainMesh(mesh with {Indices=top},node.Transform,template,materials.Surface));
                var exposed=LabGeologyAppearance.MeshFor(mesh,labels,materials.Geology);
                if(exposed.Mesh!.GetSurfaceCount()>0){AddCollision(exposed);node.AddChild(exposed);}
                else exposed.Free();
            }
            yield return node;
        }
        for(int i=0;i<build.Surface.Chunks.Count;i++)
        {
            var name=$"Surface_{i}";
            if(include is not null&&!include(name))continue;
            var root=new Node3D {Name=name};
            var chunk=build.Surface.Chunks[i];var geometry=build.Join.Outside[i];
            if(geometry.Indices.Length>0)
            {
                var terrain=new MeshInstance3D {Mesh=TerrainMeshUpload.Upload(geometry),MaterialOverride=materials.Surface};
                AddCollision(terrain);root.AddChild(terrain);
            }
            var water=SurfaceWaterMeshFactory.CreateWaterEntity(chunk.Data.Coordinate,chunk.Water,chunk.Centre,tangent,radius,materials.Water);
            if(water is not null){water.AddToGroup("world-lab-water");water.Visible=showWater;root.AddChild(water);}
            WorldLabDecoration.Add(root,chunk.Decoration,tangent,radius,
                p=>build.Join.Clips[i].Owners.Contains(BodyVolumeChunk.At(frame.ToWorld(new(p.X,p.Y,p.Z)))),
                new LabSurfaceProjection(geometry,Transform3D.Identity).Project);
            yield return root;
        }
    }

    private static MeshInstance3D SparseTerrainMesh(DensityMesh density,Transform3D transform,
        TerrainSurfaceVertex template,Material material)
    {
        if(density.Indices.Length==0)return new MeshInstance3D();
        var vertices=new TerrainSurfaceVertex[density.Vertices.Length];
        for(int i=0;i<vertices.Length;i++)
        {
            var vertex=NativeHybridSurface.Lerp(template,template,0);
            vertex.Position=Render(density.Vertices[i]);
            vertex.Normal=Render(density.Normals[i]);
            var offset=transform*vertex.Position-template.Position;
            vertex.TextureCoordinate=template.TextureCoordinate+new Vector2(offset.X,offset.Z)/48f;
            vertices[i]=vertex;
        }
        var indices=(int[])density.Indices.Clone();
        for(int i=0;i<indices.Length;i+=3)(indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
        var instance=new MeshInstance3D {Mesh=TerrainMeshUpload.Upload(new SurfaceChunkMeshFactory.TerrainGeometry(vertices,indices)),
            MaterialOverride=material};
        AddCollision(instance);return instance;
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
        WorldLabDecoration.Add(root,chunk.Decoration,frame,radius,project:new LabSurfaceProjection(chunk.Mesh,terrain.Transform).Project);
        return root;
    }
}
