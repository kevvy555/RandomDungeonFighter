using Godot;
using WorldEngine.Generation;
using WorldEngine.Motion;
using WorldEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Ship-relative physical positions with one common render scale.
/// Ship and minimum-size body markers are exaggerated for diagnostic visibility.</summary>
public partial class LabSpaceView : Node3D
{
    private readonly Dictionary<string,MeshInstance3D> _bodies=new();
    private readonly Dictionary<string,Label3D> _labels=new();
    public void Refresh(WorldLaboratorySession session,LabFlight flight,string? excludePlanet=null)
    {
        var system=session.World.HomeSystem.StarSystemId;
        var origin=session.Frames.Convert(flight.Motion,system,flight.Epoch).Position;
        var positions=session.Destinations.Select(p=>(Body:p,Offset:session.Frames.Convert(
            new FrameMotion(MetricPosition.Origin(p.PlanetId),default),system,flight.Epoch).Position.RelativeTo(origin))).ToArray();
        var scale=Math.Max(1,positions.Min(p=>p.Offset.Length())/18);
        foreach(var p in positions)
        {
            var pos=WorldLabMesh.Render(p.Offset/scale);
            if(!_bodies.TryGetValue(p.Body.PlanetId,out var mesh))
            {
                mesh=new MeshInstance3D {MaterialOverride=new StandardMaterial3D {AlbedoColor=new Color("#638ca8")}};
                AddChild(mesh);_bodies.Add(p.Body.PlanetId,mesh);
                var label=new Label3D {Text=p.Body.DisplayName,FontSize=32,PixelSize=.04f,Billboard=BaseMaterial3D.BillboardModeEnum.Enabled};
                AddChild(label);_labels.Add(p.Body.PlanetId,label);
            }
            bool visible=pos.Length()<16000&&p.Body.PlanetId!=excludePlanet;
            mesh.Visible=visible;_labels[p.Body.PlanetId].Visible=visible;
            if(!visible)continue;
            float radius=(float)Math.Max(.08,p.Body.RadiusKm*1000/scale);
            if(mesh.Mesh is null)mesh.Mesh=new SphereMesh {Radius=.5f,Height=1};
            mesh.Scale=Vector3.One*(radius*2);mesh.Position=pos;
            _labels[p.Body.PlanetId].Position=pos+Vector3.Up*(radius+.4f);
        }
    }
    public static Node3D CreateShip()
    {
        var root=new Node3D();
        var metal=new StandardMaterial3D {AlbedoColor=new Color("#a9bbc9"),Metallic=.5f};
        root.AddChild(new MeshInstance3D {Mesh=new BoxMesh {Size=new(1.2f,1.1f,3.3f)},MaterialOverride=metal});
        root.AddChild(new MeshInstance3D {Mesh=new BoxMesh {Size=new(2.6f,.22f,1.4f)},MaterialOverride=metal});
        root.AddChild(new MeshInstance3D {Position=new(0,.45f,-.8f),Mesh=new SphereMesh {Radius=.5f,Height=.65f},
            MaterialOverride=new StandardMaterial3D {AlbedoColor=new Color("#337896")}});
        return root;
    }
}
