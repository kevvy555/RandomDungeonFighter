using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public static class HumanoidMonsterPresets
{
    public static HumanoidMonsterParameters Create(string id,CreatureGenerationIdentity identity)
    {
        identity.Validate();var p=HumanoidMonsterParameters.Human with {Identity=identity};
        var kind=CreaturePresets.Get(id);
        if(kind.Topology!=CreatureTopology.Humanoid)throw new ArgumentException("Humanoid preset required.");
        if(id=="humanoid")return p;
        var shape=new FantasyHumanoidMorph(Bulk:.7f,UpperBody:.75f,ArmLength:.65f,Jaw:.8f);
        var anatomy=HumanoidAnatomy.Fantasy;
        var body=UpperBodyMorphPresets.Create(UpperBodyMorphPreset.Monster) with
            {Lower=LowerBodyMorphPresets.Create(UpperBodyMorphPreset.Monster)};
        var head=HeadParameters.Neutral with {HeadSize=.4f,ChinSize=.8f,EarSize=.85f};
        var material=SurfaceMaterialStyle.Preset(CreatureSurfaceMaterial.Organic);
        var attachments=HumanoidAttachments.None;
        var noise=SurfaceNoiseSettings.Disabled;
        var tooth=new CurvedAttachmentSettings(true,.6f,.55f,.6f,.3f);
        var claw=new CurvedAttachmentSettings(true,.65f,.65f,.7f,.3f);
        var horn=new HornSettings(new(true,.75f,.75f,.85f,.8f),HornForm.Ram);
        var seed=identity.Seed(CreatureSeedStream.Surface);
        switch(id)
        {
            case "orc":
                material=material with {Colour=new(.27f,.44f,.19f)};
                attachments=attachments with {LeftTusks=tooth,RightTusks=tooth};
                shape=shape with {Brow=.85f,SkullWidth=.72f};break;
            case "troll":
                shape=shape with {Height=.8f,Bulk=.9f,Hunch=.9f,ArmLength=.95f,HandMass=.85f};
                material=material with {Colour=new(.34f,.36f,.25f)};
                attachments=attachments with {LeftClaws=claw,RightClaws=claw,LeftFangs=tooth,RightFangs=tooth};
                noise=new(true,[new("*",new(seed,SurfaceNoiseAlgorithm.OpenSimplex2,13,3),.012f)]);break;
            case "lava-daemon":
            case "ice-daemon":
            case "gargoyle":
                var lava=id=="lava-daemon";var ice=id=="ice-daemon";
                material=SurfaceMaterialStyle.Preset(lava?CreatureSurfaceMaterial.MoltenRock:
                    ice?CreatureSurfaceMaterial.Ice:CreatureSurfaceMaterial.Stone);
                shape=shape with {Height=.72f,Bulk=.88f,UpperBody=.94f,Hunch=.75f,
                    ForearmMass=.98f,HandMass=.95f,FootMass=.85f,SkullWidth=.72f,Brow=.95f,Jaw=.85f,Muzzle=.8f};
                var limb=anatomy.Left with {Foot=HumanoidFootForm.Clawed};
                anatomy=anatomy with {Left=limb,Right=limb};
                attachments=attachments with {LeftHorn=horn,RightHorn=horn,LeftClaws=claw,RightClaws=claw,
                    LeftFangs=tooth,RightFangs=tooth,LeftTusks=tooth,RightTusks=tooth,
                    Tail=new(id=="gargoyle",8,.6f,.6f,.65f),
                    Spikes=new(true,18,.65f,.65f),Plates=new(true,36,.68f,.6f)};
                noise=new(true,[new("*",new(seed,SurfaceNoiseAlgorithm.Cellular,9,1),.016f),
                    new("*",new(unchecked(seed+1),SurfaceNoiseAlgorithm.OpenSimplex2,15,3,SurfaceNoiseFractal.Ridged,.25f),.008f)]);
                break;
            default:throw new ArgumentException("Unknown humanoid preset.",nameof(id));
        }
        return p with {Body=body,Head=head,Shape=shape,Anatomy=anatomy,Attachments=attachments,
            Surface=new(noise,new CreatureMaterialSettings(material,[],identity.Seed(CreatureSeedStream.Material)))};
    }

    public static HumanoidMonsterParameters FromSeed(string id,CreatureGenerationIdentity identity)
    {
        var p=Create(id,identity);
        var seed=identity.Seed(CreatureSeedStream.Morphology);
        if(id=="humanoid")return p with {Body=UpperBodyMorphPresets.FromSeed(seed) with
            {Lower=LowerBodyMorphPresets.FromSeed(seed)},Head=HeadParameters.FromSeed(seed)};
        var i=0;
        float Vary(float value)=>Math.Clamp(value+(HeadParameters.FromSeed(unchecked(seed+i++)).HeadSize-.5f)*.24f,0,1);
        var s=p.Shape;
        var shape=new FantasyHumanoidMorph(Vary(s.Height),Vary(s.Bulk),Vary(s.UpperBody),Vary(s.Hunch),
            Vary(s.ArmLength),Vary(s.ForearmMass),Vary(s.HandMass),Vary(s.LegMass),Vary(s.FootMass),
            Vary(s.SkullWidth),Vary(s.SkullLength),Vary(s.Brow),Vary(s.Jaw),Vary(s.Muzzle),Vary(s.EarPoint));
        var h=p.Head;
        return p with {Shape=shape,Head=new(Vary(h.HeadSize),Vary(h.NoseSize),Vary(h.EyeSize),
            Vary(h.MouthSize),Vary(h.EarSize),Vary(h.ChinSize))};
    }
}
