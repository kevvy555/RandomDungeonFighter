namespace RandomDungeonFighter.CoreGameEngine.Animation;

using RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Defines which body parts an animation layer affects.
/// Used for layering animations (e.g., walk animation on legs, swing animation on arms).
/// </summary>
public sealed class BodyPartMask
{
    private readonly HashSet<(BodyPartType, int)> _parts = new();

    /// <summary>
    /// Includes a specific body part in the mask.
    /// </summary>
    /// <param name="partType">The type of body part.</param>
    /// <param name="sideIndex">The side index (0 = left, 1 = right).</param>
    public void Include(BodyPartType partType, int sideIndex)
    {
        _parts.Add((partType, sideIndex));
    }

    /// <summary>
    /// Excludes a specific body part from the mask.
    /// </summary>
    /// <param name="partType">The type of body part.</param>
    /// <param name="sideIndex">The side index (0 = left, 1 = right).</param>
    public void Exclude(BodyPartType partType, int sideIndex)
    {
        _parts.Remove((partType, sideIndex));
    }

    /// <summary>
    /// Checks if a specific body part is included in the mask.
    /// </summary>
    /// <param name="partType">The type of body part.</param>
    /// <param name="sideIndex">The side index (0 = left, 1 = right).</param>
    /// <returns>True if the part is included, false otherwise.</returns>
    public bool Contains(BodyPartType partType, int sideIndex)
    {
        return _parts.Contains((partType, sideIndex));
    }

    /// <summary>
    /// Returns a read-only view of all included parts.
    /// </summary>
    public IReadOnlySet<(BodyPartType PartType, int SideIndex)> IncludedParts => _parts;

    /// <summary>
    /// Creates a mask for upper body parts (head, torso, arms) for a standard 2-armed humanoid.
    /// </summary>
    public static BodyPartMask UpperBody() => UpperBody(2);

    /// <summary>
    /// Creates a mask for upper body parts (head, torso, arms) with support for
    /// creatures with more than two arms (e.g., 4-armed species at side indexes 0-3).
    /// </summary>
    /// <param name="armCount">Total number of arms (each arm occupies one side index starting at 0).</param>
    public static BodyPartMask UpperBody(int armCount)
    {
        var mask = new BodyPartMask();

        // Head
        mask.Include(BodyPartType.Head, 0);

        // Torso
        mask.Include(BodyPartType.Torso, 0);

        // Arms (one per side index up to armCount)
        for (int side = 0; side < armCount; side++)
        {
            mask.Include(BodyPartType.UpperArm, side);
            mask.Include(BodyPartType.LowerArm, side);
            mask.Include(BodyPartType.Hand, side);
            mask.Include(BodyPartType.Finger, side);
        }

        return mask;
    }

    /// <summary>
    /// Creates a mask that includes every head instance (side index 0 .. headCount-1).
    /// </summary>
    public static BodyPartMask Heads(int headCount)
    {
        var mask = new BodyPartMask();
        for (int h = 0; h < headCount; h++)
            mask.Include(BodyPartType.Head, h);
        return mask;
    }

    /// <summary>
    /// Creates a mask for lower body parts (legs, tail).
    /// </summary>
    public static BodyPartMask LowerBody()
    {
        var mask = new BodyPartMask();

        // Legs (left and right)
        for (int side = 0; side <= 1; side++)
        {
            mask.Include(BodyPartType.UpperLeg, side);
            mask.Include(BodyPartType.LowerLeg, side);
            mask.Include(BodyPartType.Foot, side);
            mask.Include(BodyPartType.Toe, side);
        }

        // Tail (singular)
        mask.Include(BodyPartType.Tail, 0);

        return mask;
    }

    /// <summary>
    /// Creates a mask for the left arm only.
    /// </summary>
    public static BodyPartMask LeftArm()
    {
        var mask = new BodyPartMask();
        mask.Include(BodyPartType.UpperArm, 0);
        mask.Include(BodyPartType.LowerArm, 0);
        mask.Include(BodyPartType.Hand, 0);
        mask.Include(BodyPartType.Finger, 0);
        return mask;
    }

    /// <summary>
    /// Creates a mask for one leg chain: upper leg, lower leg, foot, and toe for the given side index
    /// (0 = left, 1 = right on a biped), matching canonical animation tracks for that limb.
    /// </summary>
    /// <param name="legSideIndex">Leg side index.</param>
    public static BodyPartMask LegChain(int legSideIndex)
    {
        var mask = new BodyPartMask();
        mask.Include(BodyPartType.UpperLeg, legSideIndex);
        mask.Include(BodyPartType.LowerLeg, legSideIndex);
        mask.Include(BodyPartType.Foot, legSideIndex);
        mask.Include(BodyPartType.Toe, legSideIndex);
        return mask;
    }

    /// <summary>
    /// Creates a mask for the right arm only.
    /// </summary>
    public static BodyPartMask RightArm()
    {
        var mask = new BodyPartMask();
        mask.Include(BodyPartType.UpperArm, 1);
        mask.Include(BodyPartType.LowerArm, 1);
        mask.Include(BodyPartType.Hand, 1);
        mask.Include(BodyPartType.Finger, 1);
        return mask;
    }

    /// <summary>
    /// Creates a mask that includes all body part types (full-body animation).
    /// Note: This includes common part types but may need extension for exotic species.
    /// </summary>
    public static BodyPartMask AllParts()
    {
        var mask = new BodyPartMask();

        // Combine upper and lower body
        var upper = UpperBody();
        var lower = LowerBody();

        foreach (var part in upper.IncludedParts)
            mask.Include(part.PartType, part.SideIndex);

        foreach (var part in lower.IncludedParts)
            mask.Include(part.PartType, part.SideIndex);

        return mask;
    }
}
