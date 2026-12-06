using Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using WorldEngine.Generation;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class WorldLabView
{
    // Provisional isolation guard for the old rectangular height/volume seam:
    // distinct sites must not overlap the resident height window until the new sparse
    // surface ownership renderer is connected. Canonical edit storage has no such cap.
    private double CompatibilitySiteSeparation=>Math.Max(4000,(_windowRadius+2)*2000);
    public int RetainedSiteCount=>_session?.Ledger.EditedSites(ActivePlanetId).Count??0;
    public IReadOnlyList<(CubeSphereSurfaceAddress Anchor,string Label)> RetainedSites=>
        _session?.Ledger.EditedSites(ActivePlanetId).Select((s,i)=>(s.Anchor,$"Site {i+1}: {s.Anchor.FaceId} {s.Anchor.U:F3},{s.Anchor.V:F3}")).ToArray()??[];
    public void VisitRetainedSite(int index)
    {
        if(!CanLoadSurface)return;
        var sites=RetainedSites;
        if(index<0||index>=sites.Count)return;
        Surface(sites[index].Anchor,_surfaceResolution,_decorations);
    }

    private TerrainEditSnapshot LocalSnapshot(TerrainEditSnapshot candidate)
    {
        var committed=_session!.Edits.Snapshot();
        var active=_volume?.LocalEditIds?.ToHashSet()??[];
        var old=committed.Operations.Select(e=>e.Id).ToHashSet();
        return new(candidate.Revision,candidate.Operations.Where(e=>active.Contains(e.Id)||!old.Contains(e.Id)).ToArray());
    }

    private void ApplyRestoredSite(JobResult result)
    {
        var surface=result.Surface!;var volume=result.Volume!;
        if(!ReferenceEquals(result.Session,_session)||result.ExpectedRevision!=_session!.Edits.Revision||
            volume.Patch.Volume.Revision!=result.ExpectedRevision||volume.Native is null)
            throw new InvalidOperationException("Saved site restore rejected: stale or incompatible native seam.");
        var root=WorldLabMesh.NativeHybrid(surface,volume,_session.World.Planet.RadiusMeters,_materials!,_materials!.Rock,_showWater);
        Replace(root);
        _surface=surface;_volume=volume;_sparseVolume=null;_extent=volume.Extent;_anchor=surface.Anchor;
        var site=_session.Ledger.NearestEditedSite(ActivePlanetId,_anchor)!;
        _volumeCells=site.Cells;_spacing=site.Spacing;_mode="Excavation";_focus=Vector3.Zero;_distance=(float)(volume.Extent.Size*1.7);
        RememberPlanetSite();UpdateCamera();MarkJourney("Saved site restored");
        Publish($"Restored excavation with {volume.LocalEditIds?.Count??0} local operations; global revision {_session.Edits.Revision}.");
    }
}
