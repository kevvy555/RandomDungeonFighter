namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// The tissue layers present within a body part.
/// Used to determine wound depth and damage type interactions.
/// MVP: parts are treated as a single unit; tissue layers are reserved for future extension.
/// </summary>
public enum BodyPartTissue
{
    Skin,
    Flesh,
    Bone
}
