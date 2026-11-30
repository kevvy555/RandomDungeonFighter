using Godot;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Render sampled Core inspection in world coordinates, then map to the
/// current origin. Bounded native meshes/labels; no simulation authority.</summary>
internal sealed class PhysicalDiagnosticsRenderer
{
    private readonly MeshInstance3D _collisionNode=new(){Name="CollisionInspection"};
    private readonly MeshInstance3D _visionNode=new(){Name="VisionInspection"};
    private readonly Node3D _labelsRoot=new(){Name="CombatInspection"};
    private readonly ImmediateMesh _collision=new(),_vision=new();
    private readonly StandardMaterial3D _collisionMaterial=Material(),_visionMaterial=Material();
    private readonly List<Label3D> _labels=new();
    private PhysicalDiagnosticSnapshot? _snapshot;
    private SpatialCoordinate? _origin;
    private (ComponentRenderMode Collision,ComponentRenderMode Los,ComponentRenderMode Combat)? _previousModes;
    private double _elapsed;
    public PhysicalDiagnosticsRenderer(Node3D root)
    {
        _collisionNode.Mesh=_collision;_visionNode.Mesh=_vision;
        root.AddChild(_collisionNode);root.AddChild(_visionNode);root.AddChild(_labelsRoot);
    }

    public void Update(GameSessionController controller,WorldVolumeQueries queries,
        RenderCoordinateMapper mapper,PhysicalRenderState state,double seconds)
    {
        var modes=(state.Collision,state.Los,state.CombatDebug);
        _collisionNode.Visible=modes.Collision!=ComponentRenderMode.Invisible;
        _visionNode.Visible=modes.Los!=ComponentRenderMode.Invisible;
        _labelsRoot.Visible=modes.CombatDebug!=ComponentRenderMode.Invisible;
        _elapsed+=Math.Max(0,seconds);
        if(!_collisionNode.Visible&&!_visionNode.Visible&&!_labelsRoot.Visible)
        {
            _snapshot=null;return;
        }
        var changed=_previousModes!=modes;
        var sample=_snapshot is null||changed||_elapsed>=.2;
        if(sample)
        {
            _snapshot=PhysicalWorldDiagnostics.Capture(controller,queries,_visionNode.Visible);
            _elapsed=0;_previousModes=modes;
        }
        if(!sample&&_origin==mapper.Origin)return;
        _origin=mapper.Origin;
        _collisionMaterial.NoDepthTest=modes.Collision==ComponentRenderMode.Debug;
        _visionMaterial.NoDepthTest=modes.Los==ComponentRenderMode.Debug;
        if(_collisionNode.Visible)DrawCollision(_snapshot!,mapper,modes.Collision==ComponentRenderMode.Debug);
        if(_visionNode.Visible)DrawVision(_snapshot!,mapper);
        if(_labelsRoot.Visible)DrawCombat(_snapshot!,mapper,modes.CombatDebug==ComponentRenderMode.Debug);
    }

    private void DrawCollision(PhysicalDiagnosticSnapshot data,RenderCoordinateMapper mapper,bool detailed)
    {
        _collision.ClearSurfaces();
        _collision.SurfaceBegin(Mesh.PrimitiveType.Lines,_collisionMaterial);
        var units=mapper.UnitsPerTile;
        Actor(data.Player,data.PlayerRadius,Colors.Green);
        foreach(var actor in data.Actors)
            Actor(actor.Position,actor.Radius,actor.IsCorpse?Colors.Gray:Colors.Red);
        foreach(var stack in data.BlockingStacks)
            Box(_collision,mapper.ToRender(stack.Center),Vector3.Right,Vector3.Up,Vector3.Back,
                Vector3.One*units*.5f,Colors.Orange);
        foreach(var panel in data.Doors)
        {
            var center=SpatialCoordinateMath.Translate(panel.Hinge,mapper.SegmentSize,
                panel.DirectionX*panel.Width/2,panel.DirectionY*panel.Width/2,.5);
            var along=new Vector3((float)panel.DirectionX,0,-(float)panel.DirectionY);
            Box(_collision,mapper.ToRender(center),along,Vector3.Up,along.Cross(Vector3.Up),
                new Vector3(panel.Width*.5f,.5f,(float)RandomDungeonFighter.CoreGameEngine.Doors.PhysicalDoorPanel.HalfThickness)*units,Colors.CornflowerBlue);
        }
        _collision.SurfaceEnd();

        void Actor(SpatialCoordinate p,float radius,Color color)
        {
            var center=mapper.ToRender(p);var r=radius*units;
            // Terrain sweeps use a clearance cube. The actor overlap query
            // uses radius; debug adds three great circles for that envelope.
            Box(_collision,center,Vector3.Right,Vector3.Up,Vector3.Back,Vector3.One*r,color);
            if(detailed)
            {
                Circle(center,r,Vector3.Right,Vector3.Up,color);
                Circle(center,r,Vector3.Right,Vector3.Back,color);
                Circle(center,r,Vector3.Up,Vector3.Back,color);
            }
        }
    }

    private void Circle(Vector3 center,float radius,Vector3 u,Vector3 v,Color color)
    {
        for(var i=0;i<24;i++)
        {
            Vector3 Point(int j)=>center+radius*(u*MathF.Cos(j*MathF.Tau/24)+v*MathF.Sin(j*MathF.Tau/24));
            Line(_collision,Point(i),Point(i+1),color);
        }
    }

    private void DrawVision(PhysicalDiagnosticSnapshot data,RenderCoordinateMapper mapper)
    {
        _vision.ClearSurfaces();
        if(!data.Actors.Any(a=>a.CanSeePlayer.HasValue))return;
        _vision.SurfaceBegin(Mesh.PrimitiveType.Lines,_visionMaterial);
        var player=mapper.ToRender(data.Player);
        foreach(var actor in data.Actors)
            if(actor.CanSeePlayer is { } see)
                Line(_vision,mapper.ToRender(actor.Position),player,see?Colors.Green:Colors.Red);
        _vision.SurfaceEnd();
    }

    private void DrawCombat(PhysicalDiagnosticSnapshot data,RenderCoordinateMapper mapper,bool detailed)
    {
        var live=data.Actors.Where(a=>!a.IsCorpse).ToArray();
        while(_labels.Count<live.Length)
        {
            var label=new Label3D{Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize=24,PixelSize=.004f,OutlineSize=4,Modulate=Colors.White};
            _labelsRoot.AddChild(label);_labels.Add(label);
        }
        for(var i=0;i<_labels.Count;i++)
        {
            var label=_labels[i];label.Visible=i<live.Length;
            if(!label.Visible)continue;
            var actor=live[i];
            label.Position=mapper.ToRender(actor.Position)+Vector3.Up*(actor.Radius+.15f)*mapper.UnitsPerTile;
            label.NoDepthTest=detailed;
            label.Text=detailed?$"{actor.Id.Value:N}\n{actor.CombatStatus}":actor.CombatStatus;
        }
    }

    private static void Box(ImmediateMesh mesh,Vector3 center,Vector3 x,Vector3 y,Vector3 z,Vector3 extents,Color color)
    {
        for(var i=0;i<8;i++)
        {
            Vector3 Point(int j)=>center+x*((j&1)==0?-extents.X:extents.X)
                +y*((j&2)==0?-extents.Y:extents.Y)+z*((j&4)==0?-extents.Z:extents.Z);
            for(var axis=1;axis<=4;axis*=2)
                if((i&axis)==0)Line(mesh,Point(i),Point(i|axis),color);
        }
    }

    private static void Line(ImmediateMesh mesh,Vector3 from,Vector3 to,Color color)
    {
        mesh.SurfaceSetColor(color);mesh.SurfaceAddVertex(from);mesh.SurfaceAddVertex(to);
    }
    private static StandardMaterial3D Material()=>new()
    { ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true };
}
