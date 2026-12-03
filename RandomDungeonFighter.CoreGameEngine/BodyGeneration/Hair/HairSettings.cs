using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

public enum HairRegion { ScalpTop, ScalpSides, ScalpRear, Brows, Sideburns, Moustache, Chin, Jaw, Cheeks, Ears, FullHead }
public enum HairDetail { Inspection, Combat, Medium, Distant }
public enum HairPreset { Hairless, ShortScalp, LongScalp, Beard, Moustache, Brows, Mohawk, FullFur }

public readonly record struct HairGrowth(float Density,float Length)
{
    public void Validate()
    {
        if(!float.IsFinite(Density)||Density<0||Density>1||!float.IsFinite(Length)||Length<0||Length>1)
            throw new ArgumentOutOfRangeException(nameof(Density));
    }
}

public sealed class HairSettings
{
    public IReadOnlyList<HairGrowth> Regions {get;}
    public int Seed {get;}
    public float Thickness {get;}
    public float Curl {get;}
    public float Stiffness {get;}
    public float Direction {get;}
    public float Clumping {get;}
    public float Variation {get;}
    public Vector3 Colour {get;}
    public HairSettings(IEnumerable<HairGrowth> regions,int seed,float thickness,float curl,float stiffness,
        float direction,float clumping,float variation,Vector3 colour)
    {
        var r=regions.ToArray();
        if(r.Length!=Enum.GetValues<HairRegion>().Length)throw new ArgumentException("Incorrect hair region count.");
        foreach(var growth in r)growth.Validate();
        if(new[]{thickness,curl,stiffness,direction,clumping,variation,colour.X,colour.Y,colour.Z}
            .Any(v=>!float.IsFinite(v)||v<0||v>1))throw new ArgumentOutOfRangeException(nameof(thickness));
        Regions=Array.AsReadOnly(r);Seed=seed;Thickness=thickness;Curl=curl;Stiffness=stiffness;
        Direction=direction;Clumping=clumping;Variation=variation;Colour=colour;
    }

    public static HairSettings Preset(HairPreset preset,int seed=42)
    {
        var r=new HairGrowth[Enum.GetValues<HairRegion>().Length];
        void Set(HairRegion region,float density,float length)=>r[(int)region]=new(density,length);
        switch(preset)
        {
            case HairPreset.Hairless:break;
            case HairPreset.ShortScalp:
            case HairPreset.LongScalp:
                foreach(var region in new[]{HairRegion.ScalpTop,HairRegion.ScalpSides,HairRegion.ScalpRear})
                    Set(region,1,preset==HairPreset.ShortScalp?.20f:.85f);
                Set(HairRegion.Brows,.8f,.08f);break;
            case HairPreset.Beard:
                foreach(var region in new[]{HairRegion.Chin,HairRegion.Jaw,HairRegion.Cheeks,HairRegion.Moustache})
                    Set(region,1,region==HairRegion.Moustache?.18f:.65f);break;
            case HairPreset.Moustache:Set(HairRegion.Moustache,1,.32f);break;
            case HairPreset.Brows:Set(HairRegion.Brows,1,.10f);break;
            case HairPreset.Mohawk:Set(HairRegion.ScalpTop,1,.65f);break;
            case HairPreset.FullFur:Set(HairRegion.FullHead,1,.25f);break;
            default:throw new ArgumentOutOfRangeException(nameof(preset));
        }
        return new(r,seed,.45f,.25f,.45f,.5f,.45f,.25f,new(.28f,.17f,.09f));
    }

    public static (int Cards,int Segments) Budget(HairDetail detail)=>detail switch
    {
        HairDetail.Inspection=>(500,8),HairDetail.Combat=>(200,6),
        HairDetail.Medium=>(60,4),HairDetail.Distant=>(15,2),
        _=>throw new ArgumentOutOfRangeException(nameof(detail))
    };
}

/// <summary>Versioned integer random stream, independent of System.Random implementation.</summary>
internal struct HairRandom(uint state)
{
    private uint _state=state;
    public float Next()
    {
        unchecked
        {
            _state+=0x9e3779b9u;var x=_state;
            x=(x^(x>>16))*0x85ebca6bu;x=(x^(x>>13))*0xc2b2ae35u;x^=x>>16;
            return (x>>8)/16777216f;
        }
    }
}
