using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Sampling;
using WorldEngine.Spatial;

namespace WorldEngine.Geology;

/// <summary>On-demand pristine geological truth. Never called by ordinary
/// surface rendering; caller owns discovery, current occupancy and depletion.</summary>
public sealed class PlanetGeologySampler(PlanetDefinition planet,IPlanetSurfaceSampler surface)
{
    private readonly object _visualLock=new();
    private readonly Dictionary<(double Spacing,long X,long Y,long Z),GeologyColumn> _visualColumns=new();
    public GeologySeed Seed {get;}=new(planet.PlanetSeed,planet.PlanetId,planet.GenerationVersion);
    public GeologyColumn Column(MetricPosition position)
    {
        if(position.FrameId!=planet.PlanetId)throw new ArgumentException("Wrong planetary frame.");
        var direction=position.ToMetres().Normalize();
        if(direction.LengthSquared()<1e-24)throw new ArgumentException("Planet centre has no column direction.");
        // Canonical cube-face tie break is shared with PlanetCoordinates.
        var address=CubeSphereProjection.FromUnitSphere(direction);
        var sample=surface.Sample(new SurfaceSampleRequest(planet.PlanetId,address));
        var context=GeologyContext.Resolve(planet.TectonicLayout,direction,planet.RadiusMeters,sample.GeologyProvince);
        return GeologyColumn.Build(Seed,direction,planet.RadiusMeters,sample.HeightMeters,sample.SurfaceCoverProfile,context);
    }
    /// <summary>Budgeted derived radial columns for visualisation only. Reuse
    /// across edit jobs; eviction never changes the deterministic source.</summary>
    public GeologyColumn VisualColumn(MetricPosition position,double spacing)
    {
        if(position.FrameId!=planet.PlanetId||!double.IsFinite(spacing)||spacing<=0)
            throw new ArgumentException("Invalid visual geological sample.");
        var p=position.ToMetres().Normalize()*planet.RadiusMeters;
        var key=(Spacing:spacing,X:(long)Math.Round(p.X/spacing),Y:(long)Math.Round(p.Y/spacing),Z:(long)Math.Round(p.Z/spacing));
        lock(_visualLock)
        {
            if(_visualColumns.TryGetValue(key,out var found))return found;
            var anchor=MetricPosition.FromMetres(position.FrameId!,new(key.X*spacing,key.Y*spacing,key.Z*spacing));
            var column=Column(anchor);
            if(_visualColumns.Count>=4096)_visualColumns.Clear();
            _visualColumns.Add(key,column);return column;
        }
    }

    public GeologicalSample Sample(MetricPosition position)
    {
        var column=Column(position);
        var elevation=position.ToMetres().Length()-planet.RadiusMeters;
        return column.SampleAtDepth(column.OriginalSurfaceElevation-elevation);
    }
}
