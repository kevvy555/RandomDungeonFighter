using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum SerpentineDetail { Low,Medium,High,Ultra }

/// <summary>POC proportions in metres or normalized fractions, independent of gameplay anatomy.</summary>
public sealed record SerpentineParameters
{
    public CreatureGenerationIdentity Identity {get;init;}=new(0);
    public float Length {get;init;}=4;
    public float Width {get;init;}=.36f;
    public float Height {get;init;}=.30f;
    public float NeckFraction {get;init;}=.15f;
    public float NeckThickness {get;init;}=.55f;
    public float TailFraction {get;init;}=.3f;
    public float TailTaper {get;init;}=1.5f;
    public float GirthPosition {get;init;}=.4f;
    public float BellyFlattening {get;init;}=.25f;
    public SerpentineHeadSettings Head {get;init;}=new();
    public SerpentineExtras Extras {get;init;}=new();
    public SerpentineSkinSettings Skin {get;init;}=new();
    public CreatureMaterialSettings? MaterialOverrides {get;init;}
    public SurfaceNoiseSettings Noise {get;init;}=SurfaceNoiseSettings.Disabled;
    public int SpineBones {get;init;}=32;
    public SerpentineDetail Detail {get;init;}=SerpentineDetail.Medium;

    public (int Rings,int Sectors) Resolution=>Detail switch
    {
        SerpentineDetail.Low=>(64,8),SerpentineDetail.Medium=>(128,16),
        SerpentineDetail.High=>(256,24),SerpentineDetail.Ultra=>(512,32),
        _=>throw new ArgumentOutOfRangeException(nameof(Detail))
    };

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Identity);Identity.Validate();
        Range(Length,.5f,15,nameof(Length));
        Range(Width,.025f,Math.Min(2,Length*.35f),nameof(Width));
        Range(Height,.025f,Math.Min(2,Length*.35f),nameof(Height));
        Range(NeckFraction,.05f,.3f,nameof(NeckFraction));
        Range(NeckThickness,.15f,1,nameof(NeckThickness));
        Range(TailFraction,.08f,.6f,nameof(TailFraction));
        Range(TailTaper,.5f,3,nameof(TailTaper));
        Range(GirthPosition,NeckFraction+.005f,1-TailFraction-.005f,nameof(GirthPosition));
        ArgumentNullException.ThrowIfNull(Head);Head.Validate();
        ArgumentNullException.ThrowIfNull(Extras);Extras.Validate();
        ArgumentNullException.ThrowIfNull(Skin);Skin.Validate();ArgumentNullException.ThrowIfNull(Noise);
        Range(BellyFlattening,0,.65f,nameof(BellyFlattening));
        if(SpineBones is <8 or >64)throw new ArgumentOutOfRangeException(nameof(SpineBones));
        _=Resolution;
    }

    private static void Range(float value,float min,float max,string name)
    {
        if(!float.IsFinite(value)||value<min||value>max)throw new ArgumentOutOfRangeException(name);
    }
}
