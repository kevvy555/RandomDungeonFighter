namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum UpperBodyMorphPreset { Neutral,Slim,Muscular,Heavy,Monster }

/// <summary>Reproducible bounded POC shape settings; no game character data.</summary>
public static class UpperBodyMorphPresets
{
    public static UpperBodyParameters Create(UpperBodyMorphPreset preset)
    {
        var p=UpperBodyParameters.Neutral;
        var torso=new Dictionary<TorsoMorph,float>();
        var arm=p.LeftArm;var hand=p.LeftHand;var neck=p.Neck;
        switch(preset)
        {
            case UpperBodyMorphPreset.Neutral: return p;
            case UpperBodyMorphPreset.Slim:
                torso[TorsoMorph.Width]=.22f;torso[TorsoMorph.Depth]=.28f;
                torso[TorsoMorph.BodyFat]=.15f;torso[TorsoMorph.MuscleMass]=.25f;
                arm=arm with {UpperThickness=.25f,ForearmThickness=.28f,Deltoid=.3f,Bicep=.25f,Tricep=.25f};
                neck=neck with {Thickness=.3f};break;
            case UpperBodyMorphPreset.Muscular:
                torso[TorsoMorph.ShoulderWidth]=.83f;torso[TorsoMorph.ChestSize]=.85f;
                torso[TorsoMorph.MuscleMass]=.9f;torso[TorsoMorph.MuscleDefinition]=.9f;
                torso[TorsoMorph.WaistWidth]=.35f;torso[TorsoMorph.BodyFat]=.2f;
                arm=arm with {UpperThickness=.85f,ForearmThickness=.8f,Deltoid=.9f,Bicep=.9f,Tricep=.85f};
                neck=neck with {Thickness=.7f,Muscle=.85f};break;
            case UpperBodyMorphPreset.Heavy:
                torso[TorsoMorph.Width]=.72f;torso[TorsoMorph.Depth]=.83f;
                torso[TorsoMorph.BodyFat]=.95f;torso[TorsoMorph.AbdomenProtrusion]=.85f;
                torso[TorsoMorph.WaistWidth]=.85f;torso[TorsoMorph.MuscleDefinition]=.15f;
                arm=arm with {UpperThickness=.8f,ForearmThickness=.7f};
                neck=neck with {Thickness=.85f};break;
            case UpperBodyMorphPreset.Monster:
                torso[TorsoMorph.ShoulderWidth]=.95f;torso[TorsoMorph.ChestSize]=.95f;
                torso[TorsoMorph.MuscleMass]=.95f;torso[TorsoMorph.WaistWidth]=.28f;
                arm=arm with {UpperLength=.95f,ForearmLength=.95f,UpperThickness=.95f,
                    ForearmThickness=.85f,Deltoid=.95f,Bicep=.95f,Tricep=.9f};
                hand=hand with {PalmWidth=.85f,FingerLength=.95f,ThumbSize=.85f};
                neck=neck with {Length=.3f,Thickness=.9f};break;
            default:throw new ArgumentOutOfRangeException(nameof(preset));
        }
        return new UpperBodyParameters(torso,neck,arm,arm,hand,hand);
    }

    public static UpperBodyParameters FromSeed(int seed)
    {
        var index=0;
        float Next()=>.15f+.7f*HeadParameters.FromSeed(unchecked(seed+index++)).HeadSize;
        var torso=Enum.GetValues<TorsoMorph>().ToDictionary(m=>m,_=>Next());
        var neck=new NeckMorphParameters(Next(),Next(),Next());
        var arm=new ArmMorphParameters(Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next());
        var hand=new HandMorphParameters(Next(),Next(),Next(),Next(),Next(),Next());
        return new UpperBodyParameters(torso,neck,arm,arm,hand,hand);
    }
}
