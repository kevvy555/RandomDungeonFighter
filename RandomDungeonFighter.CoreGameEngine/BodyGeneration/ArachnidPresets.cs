namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public static class ArachnidPresets
{
    public static ArachnidParameters Create(string id)
    {
        var preset=CreaturePresets.Get(id);
        var p=ArachnidParameters.Neutral with {Topology=preset.Topology};
        var body=p.Body;var leg=p.Left;var face=p.Face;
        switch(id)
        {
            case "giant-spider":break;
            case "cave-spider":
                body=body with {CarapaceWidth=.35f,AbdomenWidth=.3f};
                leg=leg with {Length=.7f,Thickness=.25f};break;
            case "long-legged-spider":
                body=body with {AbdomenWidth=.2f,AbdomenHeight=.2f};
                leg=leg with {Length=.95f,Thickness=.18f,Femur=.85f,Tibia=.85f};break;
            case "hairy-spider":
                body=body with {CarapaceWidth=.75f,AbdomenWidth=.9f,AbdomenHeight=.85f};
                leg=leg with {Thickness=.9f,Length=.35f};face=face with {FangThickness=.8f};break;
            default:throw new ArgumentException("Not an arachnid preset.",nameof(id));
        }
        return p with {Body=body,Left=leg,Right=leg,Face=face};
    }

    public static ArachnidParameters FromSeed(int seed,CreatureTopology topology)
    {
        topology.Validate();
        var i=0;
        float Next()=>.2f+.6f*HeadParameters.FromSeed(unchecked(seed+i++)).HeadSize;
        var body=new ArachnidBodyMorph(Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next());
        var leg=new ArachnidLegMorph(Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next());
        var face=new ArachnidFaceMorph(Next(),Next(),Next(),Next(),Next(),Next(),Next(),Next());
        return new(topology,body,leg,leg,face);
    }
}
