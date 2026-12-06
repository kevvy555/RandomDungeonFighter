using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Streaming;

public readonly record struct PlanetLodTile(CubeSphereFaceId Face,int Level,int X,int Y)
{
    public (double U,double V,double Size) Bounds
    {
        get { double size=2d/(1<<Level);return(-1+X*size,-1+Y*size,size); }
    }
    public PlanetLodTile Parent=>Level==0?this:new(Face,Level-1,X/2,Y/2);
    public IEnumerable<PlanetLodTile> Children()
    {
        for(int y=0;y<2;y++)for(int x=0;x<2;x++)yield return new(Face,Level+1,X*2+x,Y*2+y);
    }
    public static IReadOnlyList<PlanetLodTile> Roots=>Enum.GetValues<CubeSphereFaceId>().Select(f=>new PlanetLodTile(f,0,0,0)).ToArray();
}

/// <summary>Bounded complete sphere partition. Refinement priority uses observer-relative angular size.
/// Every split replaces exactly one parent by four children.</summary>
public sealed record PlanetLodPlan(IReadOnlyList<PlanetLodTile> Leaves,IReadOnlySet<PlanetLodTile> Retained,IReadOnlyList<PlanetLodTile> Priority)
{
    public static PlanetLodPlan Create(Vector3D observer,double radius,int leafBudget=60,int maxLevel=9)
    {
        if(radius<=0||leafBudget<6||maxLevel<0||maxLevel>20)throw new ArgumentOutOfRangeException();
        var leaves=PlanetLodTile.Roots.ToHashSet();
        double Error(PlanetLodTile tile)
        {
            var (u,v,size)=tile.Bounds;
            var centre=CubeSphereProjection.ToUnitSphere(new(tile.Face,u+size/2,v+size/2,0))*radius;
            return size*radius/Math.Max(radius*.00001,(observer-centre).Length());
        }
        while(leaves.Count+3<=leafBudget)
        {
            var candidates=leaves.Where(t=>t.Level<maxLevel).OrderByDescending(Error).ThenBy(t=>t.Face).ThenBy(t=>t.X).ThenBy(t=>t.Y).ToArray();
            if(candidates.Length==0||Error(candidates[0])<.18)break;
            var tile=candidates[0];leaves.Remove(tile);foreach(var child in tile.Children())leaves.Add(child);
        }
        var retained=new HashSet<PlanetLodTile>();
        foreach(var leaf in leaves){var tile=leaf;while(retained.Add(tile)&&tile.Level>0)tile=tile.Parent;}
        return new(leaves.OrderBy(t=>t.Face).ThenBy(t=>t.Level).ThenBy(t=>t.X).ThenBy(t=>t.Y).ToArray(),retained,
            retained.OrderBy(t=>t.Level).ThenByDescending(Error).ThenBy(t=>t.Face).ThenBy(t=>t.X).ThenBy(t=>t.Y).ToArray());
    }
}
