namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum HumanoidMorphologyProfile { Human,Fantasy }
public enum HumanoidStance { Plantigrade,Digitigrade }
public enum HumanoidFootForm { Toes,Clawed,Paw,Hoof }

/// <summary>Structural selections for one side. Digit count includes the thumb.
/// The default reproduces the existing fixed human topology. The stance and
/// terminal foot are deliberately independent (a hoof is not a joint chain).</summary>
public readonly record struct HumanoidLimbTopology(int HandDigits,HumanoidStance Stance,HumanoidFootForm Foot)
{
    public static HumanoidLimbTopology Human=>new(5,HumanoidStance.Plantigrade,HumanoidFootForm.Toes);

    public void Validate()
    {
        if(HandDigits is <3 or >5||!Enum.IsDefined(Stance)||!Enum.IsDefined(Foot))
            throw new ArgumentOutOfRangeException(nameof(HumanoidLimbTopology));
    }
}

public sealed record HumanoidAnatomy(HumanoidMorphologyProfile Profile,HumanoidLimbTopology Left,
    HumanoidLimbTopology Right)
{
    public static HumanoidAnatomy Human=>new(HumanoidMorphologyProfile.Human,HumanoidLimbTopology.Human,HumanoidLimbTopology.Human);
    public static HumanoidAnatomy Fantasy=>Human with {Profile=HumanoidMorphologyProfile.Fantasy};

    public void Validate()
    {
        if(!Enum.IsDefined(Profile))throw new ArgumentOutOfRangeException(nameof(Profile));
        Left.Validate();Right.Validate();
        if(Profile==HumanoidMorphologyProfile.Human&&(Left!=HumanoidLimbTopology.Human||Right!=HumanoidLimbTopology.Human))
            throw new ArgumentException("Alternative limb topology requires the fantasy profile.");
    }
}
