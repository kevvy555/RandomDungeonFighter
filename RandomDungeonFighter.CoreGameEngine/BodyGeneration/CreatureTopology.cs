using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Structural POC parameters, independent of shape sliders and species
/// appearance. Changing this value requires a new mesh and hair reference.</summary>
public readonly record struct CreatureTopology(BodyPlan Plan,int LegPairs,int EyeCount,bool Pedipalps)
{
    public static CreatureTopology Humanoid=>new(BodyPlan.Humanoid,1,2,false);
    public static CreatureTopology Arachnid=>new(BodyPlan.Spider,4,8,true);
    public static CreatureTopology Serpentine=>new(BodyPlan.Serpentine,0,2,false);
    public int WalkingLegCount=>checked(LegPairs*2);

    public void Validate()
    {
        switch(Plan)
        {
            case BodyPlan.Humanoid:
                if(this!=Humanoid)throw new ArgumentException("The existing humanoid topology is fixed.");
                break;
            case BodyPlan.Spider:
                if(LegPairs is <2 or >8||EyeCount is <0 or >8||EyeCount%2!=0)
                    throw new ArgumentOutOfRangeException(nameof(CreatureTopology),
                        "Arachnids support 4-16 walking legs in pairs and 0-8 eyes in pairs.");
                break;
            case BodyPlan.Serpentine:
                if(this!=Serpentine)throw new ArgumentException("Serpentine topology has no walking legs and two eyes.");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(Plan),"Body plan is not implemented in this POC.");
        }
    }
}

/// <summary>Preview preset identity only; not a gameplay species definition.
/// Geometry and appearance parameters are supplied by the selected body plan.</summary>
public sealed record CreaturePreset(string Id,string DisplayName,CreatureTopology Topology);

public static class CreaturePresets
{
    public static IReadOnlyList<CreaturePreset> Available {get;}=Array.AsReadOnly(new[]
    {
        new CreaturePreset("humanoid","Humanoid",CreatureTopology.Humanoid),
        new CreaturePreset("orc","Orc",CreatureTopology.Humanoid),
        new CreaturePreset("troll","Troll",CreatureTopology.Humanoid),
        new CreaturePreset("lava-daemon","Lava daemon",CreatureTopology.Humanoid),
        new CreaturePreset("ice-daemon","Ice daemon",CreatureTopology.Humanoid),
        new CreaturePreset("gargoyle","Gargoyle",CreatureTopology.Humanoid),
        new CreaturePreset("giant-spider","Giant spider",CreatureTopology.Arachnid),
        new CreaturePreset("cave-spider","Cave spider",CreatureTopology.Arachnid with {EyeCount=0}),
        new CreaturePreset("long-legged-spider","Long-legged spider",CreatureTopology.Arachnid),
        new CreaturePreset("hairy-spider","Hairy heavy spider",CreatureTopology.Arachnid),
        new CreaturePreset("constrictor","Constrictor",CreatureTopology.Serpentine),
        new CreaturePreset("slender-snake","Slender snake",CreatureTopology.Serpentine),
        new CreaturePreset("cobra","Cobra",CreatureTopology.Serpentine),
        new CreaturePreset("viper","Viper",CreatureTopology.Serpentine),
        new CreaturePreset("rattlesnake","Rattlesnake",CreatureTopology.Serpentine),
        new CreaturePreset("fantasy-serpent","Fantasy serpent",CreatureTopology.Serpentine)
    });

    public static CreaturePreset Get(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return Available.SingleOrDefault(p=>p.Id==id)
            ??throw new ArgumentException("Unknown POC species preset.",nameof(id));
    }
}
