namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Identifies the anatomical role of a body part on any creature.
/// Designed to be extensible for alien, insect, and fantasy species.
/// Includes both external parts and internal organs.
/// </summary>
public enum BodyPartType
{
    // ── External Parts ──────────────────────────────────────────────
    Head,
    Torso,
    Shoulder,
    UpperArm,
    LowerArm,
    Hand,
    Finger,
    UpperLeg,
    LowerLeg,
    Foot,
    Toe,
    Ear,
    Nose,
    Eye,
    Tail,
    Wing,
    Antenna,
    Mandible,

    // ── Internal Organs ─────────────────────────────────────────────
    Brain,
    Heart,
    Lung,
    Liver,
    Kidney,
    Stomach
}
