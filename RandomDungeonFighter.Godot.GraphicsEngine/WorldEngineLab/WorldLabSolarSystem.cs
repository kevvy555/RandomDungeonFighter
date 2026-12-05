using Godot;
using MineIT.Godot.GraphicsEngine.Scenes.SolarSystemOverview;
using MineIT.WorldGeneration.SolarSystem;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Visual-only overview. Positions use the imported orbit math; sphere radii are explicitly exaggerated.</summary>
public static class WorldLabSolarSystem
{
    public static Node3D Create(StarSystemRecord system)
    {
        var root=new Node3D();
        var scale=(float)Math.Max(1,SolarSystemOrbitalMath.ComputeOuterExtentKm(system.Planets)/35);
        var star=new MeshInstance3D {Mesh=new SphereMesh {Radius=1.6f,Height=3.2f},
            MaterialOverride=new StandardMaterial3D {AlbedoColor=SolarSystemBodyColors.StarColor,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded}};
        root.AddChild(star);
        foreach(var planet in system.Planets)
        {
            var position=SolarSystemOrbitalMath.ComputeMapPositionSceneUnits(planet,scale);
            var size=(float)Math.Clamp(Math.Log10(Math.Max(1,planet.RadiusKm))*.13,.2,.85);
            root.AddChild(new MeshInstance3D {Position=position,Mesh=new SphereMesh {Radius=size,Height=size*2},
                MaterialOverride=new StandardMaterial3D {AlbedoColor=SolarSystemBodyColors.ResolvePlanetColor(planet.PlanetTypeHint)}});
            root.AddChild(new Label3D {Text=planet.DisplayName,Position=position+Vector3.Up*(size+.5f),FontSize=32,PixelSize=.018f});
            var line=new ImmediateMesh();
            var material=new StandardMaterial3D {AlbedoColor=SolarSystemBodyColors.OrbitLineColor,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
            line.SurfaceBegin(Mesh.PrimitiveType.LineStrip,material);
            for(int i=0;i<=128;i++)
            {
                var p=planet with {OrbitalPhaseRadians=2*Math.PI*i/128};
                line.SurfaceAddVertex(SolarSystemOrbitalMath.ComputeMapPositionSceneUnits(p,scale));
            }
            line.SurfaceEnd();
            root.AddChild(new MeshInstance3D {Mesh=line});
        }
        return root;
    }
}
