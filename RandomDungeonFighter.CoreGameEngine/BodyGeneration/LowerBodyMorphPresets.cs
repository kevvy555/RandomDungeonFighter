namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public static class LowerBodyMorphPresets
{
    public static LowerBodyParameters Create(UpperBodyMorphPreset preset)
    {
        var p=LowerBodyParameters.Neutral;
        var leg=p.LeftLeg;var foot=p.LeftFoot;var pelvis=p.Pelvis;
        switch(preset)
        {
            case UpperBodyMorphPreset.Neutral:return p;
            case UpperBodyMorphPreset.Slim:
                leg=leg with {ThighThickness=.25f,CalfThickness=.25f,Fat=.15f};
                pelvis=pelvis with {Width=.35f,ButtockSize=.25f};break;
            case UpperBodyMorphPreset.Muscular:
                leg=leg with {ThighThickness=.8f,ThighMuscularity=.9f,CalfThickness=.8f,CalfMuscularity=.9f,Fat=.25f};
                pelvis=pelvis with {ButtockDefinition=.9f};break;
            case UpperBodyMorphPreset.Heavy:
                leg=leg with {ThighThickness=.85f,CalfThickness=.75f,Fat=.95f};
                pelvis=pelvis with {Width=.8f,Depth=.8f,ButtockSize=.9f};break;
            case UpperBodyMorphPreset.Monster:
                leg=leg with {UpperLength=.85f,LowerLength=.8f,ThighThickness=.95f,CalfThickness=.85f,KneeSize=.8f};
                pelvis=pelvis with {Width=.85f,LegSpacing=.75f};foot=foot with {Length=.9f,Width=.9f,ToeLength=.85f};break;
            default:throw new ArgumentOutOfRangeException(nameof(preset));
        }
        return new(pelvis,leg,leg,foot,foot);
    }

    public static LowerBodyParameters FromSeed(int seed)
    {
        var index=100;
        float Next()=>.15f+.7f*HeadParameters.FromSeed(unchecked(seed+index++)).HeadSize;
        var pelvis=new PelvisMorphParameters(Next(),Next(),Next(),Next(),Next(),Next(),Next());
        var leg=new LegMorphParameters(Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next());
        var foot=new FootMorphParameters(Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next());
        return new(pelvis,leg,leg,foot,foot);
    }
}
