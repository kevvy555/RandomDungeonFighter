namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum SerpentinePreset { Constrictor,Slender,Cobra,Viper,Rattlesnake,Fantasy }
public static class SerpentinePresets
{
    public static SerpentineParameters Create(SerpentinePreset preset)=>preset switch
    {
        SerpentinePreset.Constrictor=>new(),
        SerpentinePreset.Slender=>new(){Length=5,Width=.16f,Height=.13f,TailFraction=.4f,Head=new(){Shape=SerpentineHeadShape.Elongated}},
        SerpentinePreset.Cobra=>new(){Length=3.5f,Width=.23f,Height=.18f,Extras=new(Hood:true),Head=new(){Pupil=SerpentinePupil.Round}},
        SerpentinePreset.Viper=>new(){Length=2,Width=.32f,Height=.23f,NeckThickness=.35f,Head=new(){Shape=SerpentineHeadShape.Triangular,FangLength=.8f}},
        SerpentinePreset.Rattlesnake=>new(){Length=2.7f,Width=.28f,Height=.22f,Extras=new(Rattle:true),Head=new(){Shape=SerpentineHeadShape.Triangular}},
        SerpentinePreset.Fantasy=>new(){Length=8,Width=.65f,Height=.50f,Extras=new(Horns:true,Spikes:true,Crest:true),Head=new(){Shape=SerpentineHeadShape.Elongated,FangLength=.85f}},
        _=>throw new ArgumentOutOfRangeException(nameof(preset))
    };

    public static SerpentineParameters FromSeed(SerpentinePreset preset,int seed)
    {
        var p=Create(preset);var identity=new CreatureGenerationIdentity(seed);
        var bits=unchecked((uint)identity.Seed(CreatureSeedStream.Morphology));
        float Factor(int shift)=>.8f+((bits>>shift)&255)/255f*.4f;
        return p with {Identity=identity,Length=p.Length*Factor(0),Width=p.Width*Factor(8),Height=p.Height*Factor(16),
            Head=p.Head with {EyeSize=Math.Clamp(p.Head.EyeSize*Factor(24),0,1)}};
    }
}
