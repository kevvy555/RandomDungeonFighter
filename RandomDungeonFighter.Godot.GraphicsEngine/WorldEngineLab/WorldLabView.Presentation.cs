using Godot;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Generation;
using WorldEngine.Spatial;
using WorldEngine.Streaming;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class WorldLabView
{
    private LabPlanetLodView? _farPlanet;
    private WorldLaboratorySession? _visualDestination;
    private bool _localFlightView;
    private double _fogElapsed;
    private bool _undergroundView;
    private static readonly Color SpaceColour=new("#080d18");
    public string FarDiagnostics=>_farPlanet?.Diagnostics??"Far globe inactive";
    private static Color ToColour(MineIT.WorldGeneration.Sky.RgbColor c)=>new(c.Red,c.Green,c.Blue);
    private void TickPlanetPresentation(double delta)
    {
        if(_session is null||(!FlightActive&&_mode is not ("Surface" or "Excavation" or "Sparse excavation")))
        {
            if(_farPlanet is not null)_farPlanet.Visible=false;
            return;
        }
        var session=_visualDestination??_session;
        Vector3D observer;Basis axes;
        if(!FlightActive||_localFlightView)
        {
            session=_session;
            var frame=ActorFrame();
            observer=frame.ToWorld(Physical(_camera.Position)).ToMetres();
            Vector3 Axis(Vector3D a)=>new((float)Vector3D.Dot(a,frame.East),(float)Vector3D.Dot(a,frame.Up),(float)Vector3D.Dot(a,frame.North));
            axes=new(Axis(new(1,0,0)),Axis(new(0,1,0)),Axis(new(0,0,1)));
        }
        else
        {
            var ship=session.Frames.Convert(_flight!.Motion,session.World.Planet.PlanetId,_flight.Epoch).Position;
            observer=ship.ToMetres();
            var pose=PlanetaryFrameFactory.Pose(session.World.HomeSystem.StarSystemId,session.World.ActivePlanetHeader,_flight.Epoch);
            axes=new(WorldLabMesh.Render(pose.Rotation.X),WorldLabMesh.Render(pose.Rotation.Y),WorldLabMesh.Render(pose.Rotation.Z));
        }
        var planet=session.World.Planet;
        var altitude=observer.Length()-planet.RadiusMeters;
        if(ReferenceEquals(session,_session)&&_surface is not null)altitude-=_anchor.ElevationMeters;
        var density=planet.AtmosphereType==MineIT.WorldGeneration.Planet.Types.AtmosphereType.None?0:planet.ArchetypeAttributes.Atmosphere.AtmosphericDensity;
        var weight=(float)AtmospherePresentation.SkyWeight(altitude,planet.RadiusMeters,density);
        var colour=SpaceColour.Lerp(ToColour(planet.Sky.HorizonColor),weight);
        _labEnvironment.BackgroundColor=colour;
        _farPlanet??=CreateFarPlanet();
        // The camera-relative globe is a distant visual proxy, not local
        // terrain. Do not draw it through an excavation or below ground.
        bool localView=!FlightActive||_localFlightView;
        if(!localView||_character is null||_sparseVolume is null)_undergroundView=false;
        else if(!Busy&&_fogElapsed+delta>=.5)
            _undergroundView=_session.Density.BaseDensity(ActorFrame().ToWorld(Physical(_camera.Position)))<-.25;
        _farPlanet.Visible=!_undergroundView;
        if(!_undergroundView)_farPlanet.Tick(session,observer,axes,localView?_camera.Position:Vector3.Zero,delta,!Busy,localView,localView?_surface:null);
        _fogElapsed+=delta;
        if(_fogElapsed>=.5)
        {
            _fogElapsed=0;
            _materials?.UpdateFog(colour,Math.Max(1000,_windowRadius*1000),weight>.02f);
        }
    }
    private LabPlanetLodView CreateFarPlanet(){var view=new LabPlanetLodView();_scene.AddChild(view);return view;}
}
