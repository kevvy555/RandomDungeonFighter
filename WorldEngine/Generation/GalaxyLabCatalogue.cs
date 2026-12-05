using MineIT.WorldGeneration.SolarSystem;

namespace WorldEngine.Generation;

public sealed record GalaxyLabRegion(int X,int Y,int Z,int Systems,bool Home);

/// <summary>Local catalogue regions in the original generator's integer address space.
/// These addresses are not claimed to be metric star positions.</summary>
public static class GalaxyLabCatalogue
{
    public static IReadOnlyList<GalaxyLabRegion> Scan(WorldLaboratorySession session,int radius=1)
    {
        ArgumentNullException.ThrowIfNull(session);
        if(radius<0||radius>2)throw new ArgumentOutOfRangeException(nameof(radius));
        var home=session.World.HomeSystem;
        var galaxy=session.World.HomeGalaxy;
        var span=Math.Max(1,(int)Math.Ceiling(Math.Pow(Math.Max(1,galaxy.SectorCount),1d/3)));
        var result=new List<GalaxyLabRegion>();
        for(int z=Math.Max(0,home.RegionZ-radius);z<=Math.Min(span-1,home.RegionZ+radius);z++)
        for(int y=Math.Max(0,home.RegionY-radius);y<=Math.Min(span-1,home.RegionY+radius);y++)
        for(int x=Math.Max(0,home.RegionX-radius);x<=Math.Min(span-1,home.RegionX+radius);x++)
        {
            var scan=StarSystemSectorScanner.ScanSector(galaxy,session.GenerationCatalog,x,y,z);
            bool isHome=x==home.RegionX&&y==home.RegionY&&z==home.RegionZ;
            // The original home selector can supply a fallback system for an empty scan.
            result.Add(new(x,y,z,isHome?Math.Max(1,scan.Systems.Count):scan.Systems.Count,isHome));
        }
        return result;
    }
}
