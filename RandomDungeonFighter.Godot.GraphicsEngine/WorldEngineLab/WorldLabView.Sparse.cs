using Godot;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Generation;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class WorldLabView
{
    private BodyVolumeSceneBuild? _sparseVolume;
    private bool _sparseStreamingJob;
    private JobResult? _pendingSparse;
    private Node3D? _pendingSparseRoot;
    private IEnumerator<Node3D>? _pendingSparseParts;
    private int _sparseAttached,_sparseUploadTotal;
    private bool _incrementalSparseUpload;
    private string[] _sparseRetire=[];
    private Dictionary<string,Node3D>? _promotionNodes;
    private long _sparseStarted;
    private double _sparseAttachMs,_sparseWallMs;
    private int _sparseNativeReused;
    private double _sparseRadius=64,_sparseSpacing=.5;
    public void SetSparseSpacing(double spacing){_=MarchingCubes.BodyChunkCells(spacing);_sparseSpacing=spacing;}
    public bool CanApplySparseSpacing=>!Busy&&!FlightActive&&_sparseVolume is not null&&_sparseVolume.Spacing!=_sparseSpacing;
    public void ApplySparseSpacing(){if(CanApplySparseSpacing)QueueSparseBuild(null,SparseFocus(),true);}
    private int _sparseBudget=256;
    private double _sparseRetrySeconds;
    public int OriginRebaseCount=>_originRebases;
    public MetricPosition? CharacterWorldPosition=>_character is null?null:ActorFrame().ToWorld(Physical(_character.Position));
    public bool SparseActive=>_sparseVolume is not null;
    public bool CanCancelSparse=>Busy&&_sparseStreamingJob;
    public int SparseResidentChunks=>_sparseVolume?.Chunks.Count??0;
    public int LastSparseNativeReused=>_sparseNativeReused;
    public int LastSparseNativeStaged=>_sparseUploadTotal;
    public double LastSparseWallMilliseconds=>_sparseWallMs;
    public void SetSparseRadius(double radius)=>_sparseRadius=Math.Clamp(radius,32,128);
    public void SetSparseBudget(double budget)=>_sparseBudget=Math.Clamp((int)budget,64,1024);
    private MetricPosition SparseFocus()=>ActorFrame().ToWorld(Physical(_character?.Position??_focus));
    public bool CanWarmDensity=>!Busy&&!FlightActive&&_session is not null&&_surface is not null&&
        _mode is "Surface" or "Sparse excavation";
    public void WarmDensity()
    {
        if(!CanWarmDensity)return;
        var session=_session!;
        var centre=ActorFrame().ToWorld(Physical(_character is null?_focus:_character.Position+Aim*3));
        _sparseStreamingJob=true;
        Start("Warming original density near focus...",token=>new(session,null,null,
            Warmup:session.BodyMeshes.WarmBase(centre,session.Density.BaseDensity,token)));
    }

    private static string SparseDiagnostics(BodyVolumeSceneBuild sparse)=>
        $"Sparse revision {sparse.Revision} | resident {sparse.Chunks.Count}/{sparse.IndexedChunks}\n"+
        $"Radius {sparse.Radius:F0} m | 16 m chunks | {sparse.Spacing:F1} m samples\n"+
        $"Triangles {sparse.Chunks.Values.Sum(m=>m.Indices.Length/3):N0} | seams {sparse.Join.Seams.Values.Sum(s=>s.Count)}\n"+
        $"Mesh cache {sparse.CacheBytes/1048576d:F1} MiB | reused {sparse.CacheHits}/{sparse.CacheHits+sparse.CacheMisses}\n"+
        $"CPU volume {sparse.VolumeMilliseconds:F0} ms | join {sparse.JoinMilliseconds:F0} ms | geology {sparse.GeologyMilliseconds:F0} ms | reused height {sparse.ReusedHeightChunks} | seams {sparse.ReusedSeams}";

    private IReadOnlyList<Guid> SparseLocalIds()
    {
        if(_sparseVolume is null||_session is null)return [];
        var index=new BodyVolumeEditIndex(ActivePlanetId,_session.Edits.Snapshot());
        return _sparseVolume.Chunks.Keys.SelectMany(index.HaloOperations).Select(e=>e.Id).Distinct().ToArray();
    }

    private void QueueSparseBuild(TerrainEditSnapshot? candidate,MetricPosition centre,bool background,double? requiredRadius=null,Excavation? mining=null,MetricPosition? target=null)
    {
        if(Busy||_session is null||_surface is null)return;
        var session=_session;var surface=_surface;var expected=session.Edits.Revision;var previous=_sparseVolume;
        var committed=session.Edits.Snapshot();var snapshot=candidate??committed;
        var oldIds=committed.Operations.Select(e=>e.Id).ToHashSet();
        var added=snapshot.Operations.Where(e=>!oldIds.Contains(e.Id)).ToArray();
        var radius=Math.Clamp(requiredRadius??_sparseRadius,32,128);var budget=_sparseBudget;var resolution=_surfaceResolution;
        var decorate=_decorations;var window=_windowRadius;var spacing=_sparseSpacing;
        var frame=ActorFrame();var offset=frame.ToLocal(centre);
        bool rebase=offset.Length()>500;
        // Keep the existing colliders authoritative during character mining.
        _sparseStreamingJob=background||candidate is not null&&HasCharacter;

        Start(background?"Streaming sparse neighbourhood...":"Building sparse excavation...",token=>
        {
            var current=surface;
            if(rebase)
            {
                var address=PlanetCoordinates.ToSurface(centre,session.World.Planet.RadiusMeters);
                current=WorldLabBuilds.Surface(session,address,resolution,decorate,token,window,surface,_progress);
                // Anchor may be underground: surface geometry is still sampled at its
                // canonical location; only the derived render origin follows the actor.
                current=current with {Anchor=address};
            }
            var build=BodyVolumeSceneBuilder.Build(session,current,centre,snapshot,radius,budget,token,_progress,previous,spacing);
            if(added.SelectMany(BodyVolumeChunk.Affected).Any(key=>!build.Chunks.ContainsKey(key)))
                throw new InvalidOperationException("Edit exceeds resident neighbourhood; move nearer or increase resident radius.");
            string? report=null;
            if(mining is not null&&target is { } hit)
            {
                var sampler=new WorldEngine.Geology.GeologyVisualSampler(session.Geology,session.World.Planet.RadiusMeters);
                var material=session.Geology.Sample(hit);
                var removed=sampler.EstimateRemoved(mining,committed,p=>build.OriginalSurfaceDensity!.Sample(p,session.Density.BaseDensity),token);
                report="Target original material: "+(material.Material??"unclassified")+
                    $" | depth {material.OriginalDepthMetres:F1} m\nEstimated newly removed volume (m3): "+
                    (removed.Count==0?"none":string.Join(", ",removed.OrderByDescending(p=>p.Value).Select(p=>$"{p.Key} {p.Value:F1}")));
            }
            return new(session,current,null,Candidate:candidate,ExpectedRevision:expected,Sparse:build,MiningReport:report);
        });
    }

    private void ApplySparse(JobResult result)
    {
        var build=result.Sparse!;
        if(!ReferenceEquals(result.Session,_session)||result.ExpectedRevision!=_session!.Edits.Revision||
            build.Revision!=(result.Candidate?.Revision??_session.Edits.Revision))
            throw new InvalidOperationException("Sparse neighbourhood result is stale.");
        _pendingSparse=result;_pendingSparseRoot=new Node3D();_sparseAttached=0;_sparseAttachMs=0;
        // The render frame and source surface are the identity of native
        // height parts. Compare actual cached geometry, not just edit revision.
        var previous=_sparseVolume;
        _incrementalSparseUpload=previous is not null&&_display is not null&&
            ReferenceEquals(previous.Surface,build.Surface);
        HashSet<string>? dirty=null;_sparseRetire=[];_promotionNodes=null;
        if(_incrementalSparseUpload)
        {
            var before=SparsePartNames(previous!).ToHashSet();
            var after=SparsePartNames(build).ToHashSet();
            if(before.Any(name=>_display!.GetNodeOrNull<Node3D>(new NodePath(name)) is null))
                _incrementalSparseUpload=false;
            else
            {
                dirty=build.Chunks.Where(p=>!previous!.Chunks.TryGetValue(p.Key,out var old)||
                    !ReferenceEquals(old.Vertices,p.Value.Vertices)||
                    !ReferenceEquals(previous.Join.Seams[p.Key],build.Join.Seams[p.Key]))
                    .Select(p=>WorldLabMesh.SparseVolumeName(p.Key)).ToHashSet();
                for(int i=0;i<build.Join.Clips.Count;i++)
                    if(!ReferenceEquals(previous!.Join.Clips[i],build.Join.Clips[i]))dirty.Add($"Surface_{i}");
                var delta=TerrainPartDelta<string>.Create(before,after,dirty.Contains);
                dirty=delta.Stage.ToHashSet();_sparseRetire=delta.Retire.ToArray();
            }
        }
        if(!_incrementalSparseUpload&&previous is null&&_mode=="Surface"&&_surfaceStream.Active&&
            _display is not null&&ReferenceEquals(_surface,build.Surface))
        {
            var originals=new Dictionary<string,Node3D>();
            for(int i=0;i<build.Surface.Chunks.Count;i++)
            {
                var node=_surfaceStream.ResidentNode(build.Surface.Chunks[i].Data.Coordinate);
                if(node is not null&&node.GetParent()==_display)originals.Add($"Surface_{i}",node);
            }
            if(originals.Count==build.Surface.Chunks.Count)
            {
                _promotionNodes=originals;_incrementalSparseUpload=true;
                var affected=build.Join.Clips.Select((clip,i)=>(clip,i))
                    .Where(x=>x.clip.Owners.Count>0).Select(x=>$"Surface_{x.i}").ToHashSet();
                var delta=TerrainPartDelta<string>.Create(originals.Keys,SparsePartNames(build),affected.Contains);
                dirty=delta.Stage.ToHashSet();_sparseRetire=delta.Retire.ToArray();
            }
        }
        _sparseUploadTotal=dirty?.Count??build.Chunks.Count+build.Surface.Chunks.Count;
        _sparseNativeReused=build.Chunks.Count+build.Surface.Chunks.Count-_sparseUploadTotal;
        _pendingSparseParts=WorldLabMesh.SparseParts(build,ActivePlanetId,_session.World.Planet.RadiusMeters,_materials!,_showWater,
            dirty is null?null:dirty.Contains).GetEnumerator();
        _progress.Report("Staging sparse meshes",0,_sparseUploadTotal);
    }

    private static IEnumerable<string> SparsePartNames(BodyVolumeSceneBuild build)=>
        build.Chunks.Keys.Select(WorldLabMesh.SparseVolumeName).Concat(Enumerable.Range(0,build.Surface.Chunks.Count).Select(i=>$"Surface_{i}"));

    private void AdvanceSparseUpload()
    {
        if(_pendingSparse is not {Sparse:{ } build} result)return;
        try
        {
            for(int i=0;i<_streamAttaches;i++)
            {
                var stamp=System.Diagnostics.Stopwatch.GetTimestamp();
                if(_pendingSparseParts!.MoveNext())
                {
                    _pendingSparseRoot!.AddChild(_pendingSparseParts.Current);
                    _sparseAttachMs+=System.Diagnostics.Stopwatch.GetElapsedTime(stamp).TotalMilliseconds;
                    _progress.Report("Staging sparse meshes",++_sparseAttached,_sparseUploadTotal);
                    continue;
                }
                _pendingSparseParts.Dispose();_pendingSparseParts=null;
                var root=_pendingSparseRoot!;_pendingSparseRoot=null;_pendingSparse=null;
                CommitSparse(result,root);return;
            }
        }
        catch(Exception error){CancelSparseUpload();GD.PushError(error.ToString());Publish("Lab error: Sparse upload failed: "+error.Message);}
    }
    private void CancelSparseUpload()
    {
        _pendingSparseParts?.Dispose();_pendingSparseParts=null;
        _pendingSparseRoot?.Free();_pendingSparseRoot=null;_pendingSparse=null;_sparseStreamingJob=false;_incrementalSparseUpload=false;_sparseRetire=[];_promotionNodes=null;
    }
    private void CommitSparse(JobResult result,Node3D root)
    {
        var build=result.Sparse!;
        if(!ReferenceEquals(result.Session,_session)||result.ExpectedRevision!=_session!.Edits.Revision)
        {root.Free();throw new InvalidOperationException("Sparse upload became stale.");}
        if(result.Candidate is { } pending&&HasCharacter)
        {
            var oldIds=_session.Edits.Snapshot().Operations.Select(e=>e.Id).ToHashSet();
            if(pending.Operations.Any(e=>!oldIds.Contains(e.Id)&&ActorBlocksAddition(e)))
            {root.Free();throw new InvalidOperationException("Character moved into proposed added material; edit cancelled.");}
        }
        var old=ActorFrame();var next=new LocalPlanetFrame(ActivePlanetId,_session.World.Planet.RadiusMeters,build.Surface.Anchor);
        Action? commit=result.Candidate is { } candidate?()=>_session.Edits.Publish(candidate,result.ExpectedRevision):null;
        try
        {
            if(_incrementalSparseUpload)ReplaceDirtySparseParts(root,commit);
            else Replace(root,commit);
        }
        catch
        {
            // Failed validation or lookup before attachment must not leak the
            // staged native meshes. Replace owns its normal rollback path.
            if(GodotObject.IsInstanceValid(root)&&root.GetParent() is null&&!root.IsQueuedForDeletion())root.Free();
            throw;
        }
        if(_promotionNodes is not null)_surfaceStream.Detach();
        _incrementalSparseUpload=false;_promotionNodes=null;
        _session.Ledger.MarkSparse(ActivePlanetId);
        if(result.Relocate){_focus=Vector3.Zero;_distance=800;_streamIntent=Vector3.Zero;}
        else if(_anchor!=build.Surface.Anchor){RebaseLocalState(old,next);_originRebases++;}
        _surface=build.Surface;_anchor=build.Surface.Anchor;_sparseVolume=build;_volume=null;_extent=null;
        _mode="Sparse excavation";_sparseStreamingJob=false;_sparseRetrySeconds=0;
        if(_session.Edits.Count==0)_session.Ledger.ForgetEditedSites(ActivePlanetId);
        if(result.Candidate is not null)RememberPlanetSite();
        if(result.MiningReport is { } report){_miningGeology=report;_miningGeologySession=_session;}
        if(_ship is not null&&ShipLocalPosition is { } ship)_ship.Position=ship;
        if(ManualFlight)PresentShip();else UpdateCamera();MarkJourney("Sparse neighbourhood published");
        _sparseWallMs=_sparseStarted==0?0:System.Diagnostics.Stopwatch.GetElapsedTime(_sparseStarted).TotalMilliseconds;
        Publish($"Sparse revision {build.Revision}: {build.Chunks.Count}/{build.IndexedChunks} resident; CPU {build.Milliseconds:F0} ms; native staged {_sparseUploadTotal}, reused {_sparseNativeReused}; attach {_sparseAttachMs:F1} ms; wall {_sparseWallMs:F0} ms.");
        RecordBenchmark(build.Milliseconds,build.Chunks.Count,build.CacheHits,build.CacheBytes);
    }

    private void ReplaceDirtySparseParts(Node3D staged,Action? commit)
    {
        var display=_display!;
        var incoming=staged.GetChildren().OfType<Node3D>().ToArray();
        var outgoing=_sparseRetire.Select(name=>_promotionNodes is not null?_promotionNodes[name]:
            display.GetNodeOrNull<Node3D>(new NodePath(name))??throw new InvalidOperationException("Missing resident sparse mesh.")).ToArray();
        _terrainWireframe.Clear();
        var installed=new List<Node3D>();
        var renamed=new List<(Node3D Node,StringName Name)>();
        try
        {
            foreach(var node in outgoing)display.RemoveChild(node);
            if(_promotionNodes is not null)
                foreach(var entry in _promotionNodes.Where(p=>p.Value.GetParent()==display))
                {
                    renamed.Add((entry.Value,entry.Value.Name));entry.Value.Name=entry.Key;
                }
            foreach(var node in incoming)
            {
                staged.RemoveChild(node);display.AddChild(node);installed.Add(node);
            }
            SetGroupVisibility(display,"world-lab-water",_showWater);
            SetGroupVisibility(display,"world-lab-rocks",_showRocks);
            SetGroupVisibility(display,"world-lab-trees",_showTrees);
            if(_wireframe)_terrainWireframe.Apply(display,true);
            commit?.Invoke();
        }
        catch
        {
            _terrainWireframe.Clear();
            foreach(var node in installed){display.RemoveChild(node);node.QueueFree();}
            foreach(var item in renamed)item.Node.Name=item.Name;
            foreach(var node in outgoing)if(node.GetParent() is null)display.AddChild(node);
            staged.Free();
            if(_wireframe)_terrainWireframe.Apply(display,true);
            throw;
        }
        foreach(var node in outgoing)node.QueueFree();
        staged.Free();
    }

    private void TickSparseResidency()
    {
        if(_sparseVolume is null||_session is null||_mode!="Sparse excavation"||FlightActive||Busy||!_streamEnabled)return;
        if(_sparseRetrySeconds>0){_sparseRetrySeconds-=GetProcessDeltaTime();return;}
        var centre=SparseFocus();
        if(centre.RelativeTo(_sparseVolume.Centre).Length()<Math.Min(24,_sparseVolume.Radius*.4)&&
            Math.Abs(_sparseVolume.Radius-_sparseRadius)<.01)return;
        _sparseRetrySeconds=2;
        QueueSparseBuild(null,centre,true);
    }

    private bool CanStepSparse(Vector3 proposed)
    {
        var distance=ActorFrame().ToWorld(Physical(proposed)).RelativeTo(_sparseVolume!.Centre).Length();
        if(distance<=Math.Max(8,_sparseVolume.Radius-16))return true;
        _streamWarning="Sparse collision neighbourhood edge; awaiting replacement.";
        return false;
    }
}
