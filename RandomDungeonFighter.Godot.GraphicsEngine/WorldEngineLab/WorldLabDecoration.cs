using Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Chunks;
using MineIT.Godot.GraphicsEngine.World.Coordinates;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Source placement records rendered with bounded primitive instances until the asset transfer is complete.</summary>
public static class WorldLabDecoration
{
    public static void Add(Node3D root,DecorationChunkResult data,SurfaceTangentFrame frame,double radius,Func<Vector3,bool>? exclude=null,Func<Vector3,Vector3?>? project=null)
    {
        Vector3? Place(Vector3 p)
        {
            Vector3? position=project is null?p:project(p);
            return position is { } ground&&(exclude is null||!exclude(ground))?ground:null;
        }
        var trees=data.Vegetation.Select(t=>(Item:t,Position:Place(frame.ToLocalRenderPosition(t.SurfaceAddress,radius))))
            .Where(t=>t.Position.HasValue).Take(2500).ToArray();
        var rocks=data.Rocks.Select(t=>(Item:t,Position:Place(frame.ToLocalRenderPosition(t.SurfaceAddress,radius))))
            .Where(t=>t.Position.HasValue).Take(1500).ToArray();
        var trunk=new CylinderMesh {TopRadius=.65f,BottomRadius=1f,Height=1f,RadialSegments=6};
        var crown=new SphereMesh {Radius=.5f,Height=1f,RadialSegments=6,Rings=4};
        var stone=new SphereMesh {Radius=.5f,Height=1f,RadialSegments=6,Rings=4};
        trunk.Material=new StandardMaterial3D {AlbedoColor=new Color("#71563b")};
        crown.Material=new StandardMaterial3D {AlbedoColor=new Color("#365b35")};
        stone.Material=new StandardMaterial3D {AlbedoColor=new Color("#79776f")};
        var trunks=Instances(trunk,trees.Length);
        var crowns=Instances(crown,trees.Length);
        var stones=Instances(stone,rocks.Length);
        for(int i=0;i<trees.Length;i++)
        {
            var tree=trees[i].Item;
            var p=trees[i].Position!.Value;
            var height=(float)tree.TrunkHeightMeters;
            var width=(float)tree.TrunkRadiusMeters;
            trunks.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(new Vector3(width,height,width)),
                p+Vector3.Up*height*.5f));
            var crownHeight=(float)Math.Max(tree.CrownHeightMeters,tree.CrownRadiusMeters*2);
            crowns.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(new Vector3((float)tree.CrownRadiusMeters*2,
                crownHeight,(float)tree.CrownRadiusMeters*2)),p+Vector3.Up*(height+crownHeight*.25f)));
        }
        for(int i=0;i<rocks.Length;i++)
        {
            var rock=rocks[i].Item;
            var size=(float)rock.SizeMeters;
            var p=rocks[i].Position!.Value;
            stones.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(new Vector3(size,size*.65f,size)),
                p+Vector3.Up*size*(.325f-(float)rock.EmbedFraction)));
        }
        if(trees.Length>0)
        {
            var trunkNode=new MultiMeshInstance3D {Multimesh=trunks};trunkNode.AddToGroup("world-lab-trees");root.AddChild(trunkNode);
            var crownNode=new MultiMeshInstance3D {Multimesh=crowns};crownNode.AddToGroup("world-lab-trees");root.AddChild(crownNode);
        }
        if(rocks.Length>0){var rockNode=new MultiMeshInstance3D {Multimesh=stones};rockNode.AddToGroup("world-lab-rocks");root.AddChild(rockNode);}
    }

    private static MultiMesh Instances(Mesh mesh,int count) =>
        new() {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,InstanceCount=count};
}
