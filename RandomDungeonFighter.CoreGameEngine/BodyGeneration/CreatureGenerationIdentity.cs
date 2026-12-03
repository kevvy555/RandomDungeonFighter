namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Stable subsystem identifiers; never renumber existing values.
/// POC generation identity is independent of campaign species and saves.</summary>
public enum CreatureSeedStream : uint
{
    Morphology=1,Attachments=2,Surface=3,Hair=4,Material=5
}

public sealed record CreatureSeedOverrides(int? Morphology=null,int? Attachments=null,
    int? Surface=null,int? Hair=null,int? Material=null);

/// <summary>Versioned deterministic seed identity. Subsystem overrides do not
/// alter any other stream or the master seed. Version changes are explicit.</summary>
public sealed record CreatureGenerationIdentity(int MasterSeed,
    CreatureSeedOverrides? Overrides=null,int AlgorithmVersion=CreatureGenerationIdentity.CurrentVersion)
{
    public const int CurrentVersion=1;

    public void Validate()
    {
        if(AlgorithmVersion!=CurrentVersion)
            throw new ArgumentOutOfRangeException(nameof(AlgorithmVersion),"Unsupported creature generation version.");
    }

    public int Seed(CreatureSeedStream stream)
    {
        Validate();
        int? value=stream switch
        {
            CreatureSeedStream.Morphology=>Overrides?.Morphology,
            CreatureSeedStream.Attachments=>Overrides?.Attachments,
            CreatureSeedStream.Surface=>Overrides?.Surface,
            CreatureSeedStream.Hair=>Overrides?.Hair,
            CreatureSeedStream.Material=>Overrides?.Material,
            _=>throw new ArgumentOutOfRangeException(nameof(stream))
        };
        if(value.HasValue)return value.Value;
        // Explicit integer avalanche, independent of process-randomized
        // string hashes, framework Random implementations and call order.
        unchecked
        {
            uint x=(uint)MasterSeed+0x9e3779b9u*(uint)stream;
            x^=0x85ebca6bu*(uint)AlgorithmVersion;
            x=(x^(x>>16))*0x85ebca6bu;
            x=(x^(x>>13))*0xc2b2ae35u;
            return (int)(x^(x>>16));
        }
    }
}
