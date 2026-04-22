using RandomDungeonFighter.CoreGameEngine.Items.Common;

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

/// <summary>
/// Extension methods for <see cref="BodyPartTissue"/>.
/// </summary>
public static class BodyPartTissueExtensions
{
    /// <summary>
    /// Returns the <see cref="DefinitionId"/> of the material that represents this tissue layer.
    /// Used to resolve hardness and structural properties from the definition store.
    /// </summary>
    public static DefinitionId ToMaterialId(this BodyPartTissue tissue) => tissue switch
    {
        BodyPartTissue.Skin  => new DefinitionId("mat_skin"),
        BodyPartTissue.Flesh => new DefinitionId("mat_flesh"),
        BodyPartTissue.Bone  => new DefinitionId("mat_bone"),
        _                    => new DefinitionId("mat_flesh")
    };
}
