using Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.Godot.GraphicsEngine.World.Coordinates;
using WorldEngine.Generation;
using WorldEngine.Spatial;
using WorldEngine.Streaming;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Adapts MineIT's incremental desired/retained/pending/retiring lifecycle.
/// Each native chunk root remembers its original canonical frame, so rebasing never rebuilds geometry.</summary>
public sealed class LabSurfaceStreamer : IDisposable
{
    private sealed record Resident(LabSurfaceChunk Chunk,Node3D Node,LocalPlanetFrame Source);
    private readonly Dictionary<CubeSphereChunkCoordinate,Resident> _resident=new();
    private readonly ResidencyQueue<CubeSphereChunkCoordinate,LabSurfaceChunk> _queue=new();
    private WorldLaboratorySession? _session;
    private Node3D? _root;
    private WorldLabMaterials? _materials;
    private CubeSphereChunkAddressing? _addressing;
    private LocalPlanetFrame? _frame;
    private CubeSphereSurfaceAddress _anchor;
    private int _resolution,_radius;
    private bool _decorations;
    public bool Active=>_root is not null;
    public int ResidentCount=>_resident.Count;
    public int Pending=>_queue.PendingCount;
    public int Retiring=>_queue.RetiringCount;
    public long Completed=>_queue.Completed;
    public long Cancelled=>_queue.Cancelled;
    public long Failed=>_queue.Failed;
    public double LastAttachMs {get;private set;}
    public int Requested {get;private set;}
    public void Adopt(WorldLaboratorySession session,LabSurfaceBuild surface,Node3D root,WorldLabMaterials materials)
    {
        Detach();
        if(root.GetChildCount()!=surface.Chunks.Count)throw new InvalidOperationException("Surface root/chunk mismatch.");
        _session=session;_root=root;_materials=materials;_anchor=surface.Anchor;
        _resolution=surface.Resolution;_radius=surface.WindowRadius;_decorations=surface.Decorations;
        _addressing=new(session.World.Planet.RadiusMeters,1000);
        _frame=new(session.World.Planet.PlanetId,session.World.Planet.RadiusMeters,_anchor);
        for(int i=0;i<surface.Chunks.Count;i++)
        {
            var chunk=surface.Chunks[i];
            _resident.Add(chunk.Data.Coordinate,new(chunk,(Node3D)root.GetChild(i),_frame));
        }
    }
    public void Detach(){_queue.CancelAll();_resident.Clear();_root=null;_session=null;_materials=null;_addressing=null;_frame=null;Requested=0;}
    public void Suspend(){_queue.CancelAll();_queue.Reap();}
    public void Reap()=>_queue.Reap();
    public void Dispose(){Detach();_queue.Dispose();}

    public Node3D? ResidentNode(CubeSphereChunkCoordinate key)=>_resident.TryGetValue(key,out var value)?value.Node:null;

    public bool Ready(MetricPosition position)=>_addressing is not null&&_resident.ContainsKey(
        _addressing.ToChunkCoordinate(PlanetCoordinates.ToSurface(position,_addressing.PlanetRadiusMeters)));

    public bool Tick(MetricPosition position,Vector3D velocity,int radius,double prediction,int workers,int attaches,
        bool showWater,Action<CubeSphereChunkCoordinate,Exception> failure)
    {
        if(_root is null||_session is null||_frame is null||_addressing is null)return false;
        var plan=SurfaceStreamingPlan.Create(_addressing,position,velocity,radius,prediction);
        Requested=plan.Desired.Count;_radius=radius;bool changed=false;
        // Keep predecessor chunks until the current centre and immediate neighbours are ready.
        var current=PlanetCoordinates.ToSurface(position,_addressing.PlanetRadiusMeters);
        bool centreReady=_addressing.EnumerateWindow(current,1).All(_resident.ContainsKey);
        if(centreReady)
            foreach(var key in _resident.Keys.Where(k=>!plan.Retained.Contains(k)).ToArray())
            {
                var node=_resident[key].Node;_resident.Remove(key);_root.RemoveChild(node);node.QueueFree();changed=true;
            }
        var session=_session;var addressing=_addressing;int resolution=_resolution;bool decorations=_decorations;
        _queue.Tick(plan.Desired,plan.Retained,_resident.ContainsKey,
            (key,token)=>WorldLabBuilds.BuildSurfaceChunk(session,addressing,key,resolution,decorations,token),
            (key,chunk)=>
            {
                // Bound attach work and avoid replacing existing nodes.
                var start=System.Diagnostics.Stopwatch.GetTimestamp();
                var frame=SurfaceTangentFrame.Create(_anchor,addressing.PlanetRadiusMeters);
                var node=WorldLabMesh.SurfaceChunk(chunk,frame,addressing.PlanetRadiusMeters,_materials!,showWater);
                _root.AddChild(node);_resident.Add(key,new(chunk,node,_frame));changed=true;
                LastAttachMs=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            },failure,workers,attaches);
        return changed;
    }

    public void Rebase(CubeSphereSurfaceAddress anchor)
    {
        if(_session is null)throw new InvalidOperationException("No surface stream.");
        _anchor=anchor;
        _frame=new(_session.World.Planet.PlanetId,_session.World.Planet.RadiusMeters,anchor);
        foreach(var item in _resident.Values)item.Node.Transform=Transform(item.Source,_frame);
    }

    public LabSurfaceBuild Snapshot()
    {
        var chunks=_resident.Values.Select(r=>r.Chunk).ToArray();
        return new(_anchor,chunks,0,_resolution,_decorations,_radius,chunks.Length,LabSurfaceDiagnostics.From(chunks));
    }

    public static Transform3D Transform(LocalPlanetFrame source,LocalPlanetFrame target)
    {
        Vector3 Axis(Vector3D axis)=>new((float)Vector3D.Dot(axis,target.East),(float)Vector3D.Dot(axis,target.Up),(float)Vector3D.Dot(axis,target.North));
        return new(new Basis(Axis(source.East),Axis(source.Up),Axis(source.North)),WorldLabMesh.Render(target.ToLocal(source.Anchor)));
    }
}
