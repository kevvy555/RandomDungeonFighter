using System.Numerics;
using Fnl=RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise.ThirdParty.FastNoiseLite;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

public enum SurfaceNoiseAlgorithm { OpenSimplex2,Perlin,Cellular }
public enum SurfaceNoiseFractal { Fbm,Ridged }

/// <summary>Noise coordinates are common creature rest-space metres. Frequency
/// is cycles per metre and warp is a fraction of the base cell size.</summary>
public readonly record struct SurfaceNoiseFieldSettings(int Seed,
    SurfaceNoiseAlgorithm Algorithm=SurfaceNoiseAlgorithm.OpenSimplex2,
    float Frequency=8,int Octaves=3,SurfaceNoiseFractal Fractal=SurfaceNoiseFractal.Fbm,
    float Warp=0)
{
    public void Validate()
    {
        if(!Enum.IsDefined(Algorithm)||!Enum.IsDefined(Fractal)||
            !float.IsFinite(Frequency)||Frequency<.01f||Frequency>100||
            Octaves is <1 or >8||!float.IsFinite(Warp)||Warp<0||Warp>1)
            throw new ArgumentOutOfRangeException(nameof(SurfaceNoiseFieldSettings));
    }
}

/// <summary>Immutable, engine-independent adapter over pinned FastNoiseLite.
/// Construct once per field; sample only in generation/baking stages. Version
/// 1 fixes upstream algorithms, octave gain, lacunarity and warp seed mixing.</summary>
public sealed class SurfaceNoiseSampler
{
    public const int Version=1;
    public SurfaceNoiseFieldSettings Settings {get;}
    private readonly Fnl _noise;
    private readonly Fnl? _warp;

    public SurfaceNoiseSampler(SurfaceNoiseFieldSettings settings)
    {
        settings.Validate();Settings=settings;
        _noise=new Fnl(settings.Seed);
        _noise.SetFrequency(settings.Frequency);
        _noise.SetNoiseType(settings.Algorithm switch
        {
            SurfaceNoiseAlgorithm.OpenSimplex2=>Fnl.NoiseType.OpenSimplex2,
            SurfaceNoiseAlgorithm.Perlin=>Fnl.NoiseType.Perlin,
            SurfaceNoiseAlgorithm.Cellular=>Fnl.NoiseType.Cellular,
            _=>throw new ArgumentOutOfRangeException(nameof(settings))
        });
        // Distance between the nearest two cell centres' distances approaches
        // zero at a cell boundary. FastNoiseLite shifts this return value by -1.
        _noise.SetCellularDistanceFunction(Fnl.CellularDistanceFunction.Euclidean);
        _noise.SetCellularReturnType(Fnl.CellularReturnType.Distance2Sub);
        _noise.SetFractalType(settings.Fractal==SurfaceNoiseFractal.Ridged?Fnl.FractalType.Ridged:
            settings.Octaves==1?Fnl.FractalType.None:Fnl.FractalType.FBm);
        _noise.SetFractalOctaves(settings.Octaves);
        _noise.SetFractalGain(.5f);
        _noise.SetFractalLacunarity(2f);
        if(settings.Warp==0)return;
        _warp=new Fnl(unchecked(settings.Seed^(int)0x9e3779b9u));
        _warp.SetFrequency(settings.Frequency);
        _warp.SetDomainWarpType(Fnl.DomainWarpType.OpenSimplex2);
        _warp.SetDomainWarpAmp(settings.Warp/settings.Frequency);
    }

    /// <summary>Signed field in [-1,1]. Cellular FBm with one octave is low
    /// near cell boundaries; additional octaves/ridged settings alter that
    /// pattern. This is not a physical signed-distance function.</summary>
    public float Sample(Vector3 restPosition)
    {
        var extent=Math.Max(Math.Abs(restPosition.X),Math.Max(Math.Abs(restPosition.Y),Math.Abs(restPosition.Z)));
        if(!MorphMesh.Finite(restPosition)||
            (extent*Settings.Frequency+2)*MathF.Pow(2,Settings.Octaves-1)>1_000_000)
            throw new ArgumentOutOfRangeException(nameof(restPosition),"Noise coordinate exceeds the supported rest-space domain.");
        var x=restPosition.X;var y=restPosition.Y;var z=restPosition.Z;
        _warp?.DomainWarp(ref x,ref y,ref z);
        var value=_noise.GetNoise(x,y,z);
        if(!float.IsFinite(value))throw new InvalidOperationException("Surface noise returned a nonfinite sample.");
        return Math.Clamp(value,-1f,1f);
    }
}
