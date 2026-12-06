using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.SolarSystem;
using WorldEngine.Terrain;
using WorldEngine.Spatial;

namespace WorldEngine.Generation;

public sealed record LabPlanetSite(CubeSphereSurfaceAddress Anchor,int Cells,double Spacing,ExcavationExtent? Extent,
    IReadOnlyList<Guid>? EditIds=null)
{
    public bool HasEdits=>EditIds?.Count>0;
    public TerrainEditSnapshot Select(TerrainEditSnapshot snapshot)
    {
        var ids=EditIds?.ToHashSet()??[];
        return new(snapshot.Revision,snapshot.Operations.Where(e=>ids.Contains(e.Id)).ToArray());
    }
}

/// <summary>Retains only canonical headers, edit ledgers and the last excavation site,
/// not surface samplers, meshes or density caches. Owned by one laboratory journey.</summary>
public sealed class LabPlanetLedger
{
    private readonly Dictionary<string,PlanetHeaderRecord> _headers;
    private readonly object _gate=new();
    private double _epoch;
    private readonly Dictionary<string,TerrainEdits> _edits=new(StringComparer.Ordinal);
    private readonly Dictionary<string,LabPlanetSite> _sites=new(StringComparer.Ordinal);
    private readonly Dictionary<string,Dictionary<CubeSphereSurfaceAddress,LabPlanetSite>> _editedSites=new(StringComparer.Ordinal);
    private readonly HashSet<string> _sparsePlanets=new(StringComparer.Ordinal);
    public bool UsesSparse(string id){lock(_gate)return _sparsePlanets.Contains(id);}
    public void MarkSparse(string id){Header(id);lock(_gate)_sparsePlanets.Add(id);}

    public LabPlanetLedger(IEnumerable<PlanetHeaderRecord> headers,PlanetHeaderRecord initial)
    {
        _headers=headers.Where(p=>p.BodyKind.Equals("RockyPlanet",StringComparison.OrdinalIgnoreCase))
            .ToDictionary(p=>p.PlanetId,StringComparer.Ordinal);
        _headers[initial.PlanetId]=initial;
    }

    public IReadOnlyList<PlanetHeaderRecord> Headers=>_headers.Values.OrderBy(p=>p.OrbitIndex).ToArray();
    public PlanetHeaderRecord Header(string id)=>_headers.TryGetValue(id,out var header)?header:
        throw new ArgumentException("Unknown rocky destination.",nameof(id));
    public TerrainEdits EditsFor(string id)
    {
        Header(id);
        lock(_gate)
        {
            if(!_edits.TryGetValue(id,out var value))_edits.Add(id,value=new(id));
            return value;
        }
    }
    public LabPlanetSite? Site(string id){lock(_gate)return _sites.GetValueOrDefault(id);}
    public IReadOnlyList<LabPlanetSite> EditedSites(string id)
    {
        Header(id);lock(_gate)return _editedSites.TryGetValue(id,out var sites)?sites.Values.ToArray():[];
    }
    public void Remember(string id,LabPlanetSite site)
    {
        Header(id);lock(_gate)
        {
            // Copy identities; canonical operation data stays in TerrainEdits.
            var retained=site with {EditIds=site.EditIds?.ToArray()};
            _sites[id]=retained;
            if(!_editedSites.TryGetValue(id,out var sites))_editedSites.Add(id,sites=new());
            if(retained.HasEdits)sites[retained.Anchor]=retained;
            else sites.Remove(retained.Anchor);
        }
    }
    public void ForgetEditedSites(string id)
    {
        Header(id);lock(_gate){_editedSites.Remove(id);_sites.Remove(id);}
    }
    public LabPlanetSite? NearestEditedSite(string id,CubeSphereSurfaceAddress address)
    {
        var radius=Header(id).RadiusKm*1000;
        var target=PlanetCoordinates.FromSurface(id,radius,address with {ElevationMeters=0});
        return EditedSites(id).OrderBy(site=>PlanetCoordinates.FromSurface(id,radius,site.Anchor with {ElevationMeters=0})
            .RelativeTo(target).LengthSquared()).FirstOrDefault();
    }
    public double DistanceToSite(string id,CubeSphereSurfaceAddress address,LabPlanetSite site)
    {
        var radius=Header(id).RadiusKm*1000;
        var a=PlanetCoordinates.FromSurface(id,radius,address with {ElevationMeters=0});
        var b=PlanetCoordinates.FromSurface(id,radius,site.Anchor with {ElevationMeters=0});
        return a.RelativeTo(b).Length();
    }
    public int Visited {get{lock(_gate)return _edits.Count;}}
    public int RetainedEdits {get{lock(_gate)return _edits.Values.Sum(e=>e.Count);}}
    public double Epoch {get{lock(_gate)return _epoch;}}
    public void RememberEpoch(double epoch)
    {
        if(!double.IsFinite(epoch)||epoch<0)throw new ArgumentOutOfRangeException(nameof(epoch));
        lock(_gate)_epoch=Math.Max(_epoch,epoch);
    }
}
