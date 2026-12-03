using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

public enum BodyHairRegion
{
    Neck,Chest,Abdomen,UpperBack,LowerBack,
    LeftShoulder,RightShoulder,LeftArmpit,RightArmpit,
    LeftUpperArm,RightUpperArm,LeftForearm,RightForearm,LeftHand,RightHand,
    LeftHip,RightHip,LeftButtock,RightButtock,
    LeftUpperThigh,RightUpperThigh,LeftLowerThigh,RightLowerThigh,LeftKnee,RightKnee,
    LeftShin,RightShin,LeftCalf,RightCalf,LeftAnkle,RightAnkle,LeftFoot,RightFoot,LeftToes,RightToes,
    SpiderCarapace,SpiderAbdomen,SpiderPedicel,SpiderFace,
    SpiderLeftLeg1,SpiderRightLeg1,SpiderLeftLeg2,SpiderRightLeg2,SpiderLeftLeg3,SpiderRightLeg3,SpiderLeftLeg4,SpiderRightLeg4,SpiderLeftLeg5,SpiderRightLeg5,SpiderLeftLeg6,SpiderRightLeg6,SpiderLeftLeg7,SpiderRightLeg7,SpiderLeftLeg8,SpiderRightLeg8,
    HumanoidHead,HumanoidTail
}

/// <summary>Independent per-region growth and guide style. Reuses the head
/// hair settings contract for guide/ribbon parameters without changing head masks.</summary>
public sealed record BodyHairStyle(HairGrowth Growth,float Thickness,float Curl,float Stiffness,
    float Direction,float Clumping,float Variation,Vector3 Colour)
{
    public static BodyHairStyle Neutral=>new(new HairGrowth(0,0),.45f,.25f,.45f,.5f,.45f,.25f,new(.28f,.17f,.09f));

    public HairSettings GuideSettings(int seed)
    {
        Growth.Validate();
        return new HairSettings(new HairGrowth[Enum.GetValues<HairRegion>().Length],seed,
            Thickness,Curl,Stiffness,Direction,Clumping,Variation,Colour);
    }
}

public sealed class BodyHairSettings
{
    public IReadOnlyList<BodyHairStyle> Regions {get;}
    public int Seed {get;}
    public BodyHairSettings(IEnumerable<BodyHairStyle> regions,int seed)
    {
        var values=regions.ToArray();
        if(values.Length!=Enum.GetValues<BodyHairRegion>().Length)
            throw new ArgumentException("Incorrect body hair region count.");
        foreach(var style in values)style.GuideSettings(seed);
        Regions=Array.AsReadOnly(values);Seed=seed;
    }

    public BodyHairStyle this[BodyHairRegion region]=>Regions[(int)region];
    public bool Hairless=>Regions.All(s=>s.Growth.Density==0||s.Growth.Length==0);
    public static BodyHairSettings Preset(bool fur,int seed=42)
        =>new(Enum.GetValues<BodyHairRegion>().Select(_=>BodyHairStyle.Neutral with
            {Growth=fur?new HairGrowth(1,.32f):new HairGrowth(0,0)}),seed);
}
