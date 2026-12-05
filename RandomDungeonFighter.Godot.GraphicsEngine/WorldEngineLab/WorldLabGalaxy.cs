using Godot;
using WorldEngine.Generation;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Catalogue region visualization, not a physical star-position map.</summary>
public static class WorldLabGalaxy
{
    public static Node3D Create(WorldLaboratorySession session,IReadOnlyList<GalaxyLabRegion> regions)
    {
        var root=new Node3D();
        var home=session.World.HomeSystem;
        var ordinary=new StandardMaterial3D {AlbedoColor=new Color("#4b719e")};
        var selected=new StandardMaterial3D {AlbedoColor=new Color("#f7c15e")};
        foreach(var region in regions)
        {
            var p=new Vector3((region.X-home.RegionX)*7,(region.Y-home.RegionY)*7,(region.Z-home.RegionZ)*7);
            var size=(float)Math.Clamp(1+Math.Sqrt(region.Systems)*.7,1,3.5);
            root.AddChild(new MeshInstance3D {Position=p,Mesh=new BoxMesh {Size=Vector3.One*size},
                MaterialOverride=region.Home?selected:ordinary});
            root.AddChild(new Label3D {Position=p+Vector3.Up*(size*.5f+.7f),
                Text=$"{region.X},{region.Y},{region.Z}: {region.Systems}"+(region.Home?" HOME":""),
                FontSize=32,PixelSize=.025f,Billboard=BaseMaterial3D.BillboardModeEnum.Enabled});
        }
        return root;
    }
}
