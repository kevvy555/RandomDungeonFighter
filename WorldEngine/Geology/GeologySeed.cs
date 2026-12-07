using System.Globalization;
using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Geology;

/// <summary>Versioned stable FNV-1a over UTF-16 code units and explicitly ordered
/// little-endian integer bytes. Never use runtime GetHashCode as a generation seed.
/// Noise operates in body-fixed Cartesian metres, independent of cube face/LOD.</summary>
public readonly record struct GeologySeed(int PlanetSeed,string PlanetId,int PlanetGenerationVersion)
{
    public const int Version=1;
    private const ulong Basis=14695981039346656037UL,Prime=1099511628211UL;
    private static ulong Mix(ulong h,byte b)=>unchecked((h^b)*Prime);
    private static ulong Number(ulong h,long n)
    {
        for(int i=0;i<8;i++)h=Mix(h,(byte)((ulong)n>>(8*i)));
        return h;
    }
    private static ulong String(ulong h,string s)
    {
        h=Number(h,s.Length);
        foreach(char c in s){h=Mix(h,(byte)c);h=Mix(h,(byte)(c>>8));}
        return h;
    }
    public ulong Hash(string domain,long x=0,long y=0,long z=0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(PlanetId);
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);
        var h=Number(Number(Number(Basis,Version),PlanetGenerationVersion),PlanetSeed);
        h=String(String(h,PlanetId),domain);
        h=Number(Number(Number(h,x),y),z);
        // Avalanche adjacent coordinates before extracting a noise value.
        unchecked
        {
            h=(h^(h>>30))*0xbf58476d1ce4e5b9UL;
            h=(h^(h>>27))*0x94d049bb133111ebUL;
            return h^(h>>31);
        }
    }
    public string Identity(string domain,long index)=>"geo-v"+Version+"-"+Hash(domain,index).ToString("x16",CultureInfo.InvariantCulture);
    public double Unit(string domain,long x=0,long y=0,long z=0)=>(Hash(domain,x,y,z)>>11)*(1d/9007199254740992d);
    public double Noise(string domain,Vector3D metres,double wavelength)
    {
        if(!double.IsFinite(wavelength)||wavelength<=0||!double.IsFinite(metres.LengthSquared()))
            throw new ArgumentOutOfRangeException(nameof(wavelength));
        var p=metres/wavelength;
        long x=checked((long)Math.Floor(p.X)),y=checked((long)Math.Floor(p.Y)),z=checked((long)Math.Floor(p.Z));
        static double Smooth(double t)=>t*t*(3-2*t);
        double tx=Smooth(p.X-x),ty=Smooth(p.Y-y),tz=Smooth(p.Z-z);
        double value=0;
        for(int k=0;k<2;k++)for(int j=0;j<2;j++)for(int i=0;i<2;i++)
            value+=Unit(domain,x+i,y+j,z+k)*(i==0?1-tx:tx)*(j==0?1-ty:ty)*(k==0?1-tz:tz);
        return value;
    }
}
