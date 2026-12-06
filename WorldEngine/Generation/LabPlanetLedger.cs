using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.SolarSystem;
using WorldEngine.Terrain;

namespace WorldEngine.Generation;

public sealed record LabPlanetSite(CubeSphereSurfaceAddress Anchor,int Cells,double Spacing,ExcavationExtent? Extent);

/// <summary>Retains only canonical headers, edit ledgers and the last excavation site,
/// not surface samplers, meshes or density caches. Owned by one laboratory journey.</summary>
public sealed class LabPlanetLedger
{
    private readonly Dictionary<string,PlanetHeaderRecord> _headers;
    private readonly Dictionary<string,TerrainEdits> _edits=new(StringComparer.Ordinal);
    private readonly Dictionary<string,LabPlanetSite> _sites=new(StringComparer.Ordinal);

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
        if(!_edits.TryGetValue(id,out var value))_edits.Add(id,value=new(id));
        return value;
    }
    public LabPlanetSite? Site(string id)=>_sites.GetValueOrDefault(id);
    public void Remember(string id,LabPlanetSite site){Header(id);_sites[id]=site;}
    public int Visited=>_edits.Count;
    public int RetainedEdits=>_edits.Values.Sum(e=>e.Count);
}
