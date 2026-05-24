using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Debug fallback colours for <see cref="SeveredLimbManager"/> when limb textures are missing.
/// </summary>
internal static class SeveredLimbDrawPolicy
{
    public static Color GetPartColor(BodyPartType partType) =>
        partType switch
        {
            BodyPartType.Head => new Color(180, 140, 110),
            BodyPartType.Torso => new Color(160, 80, 80),
            BodyPartType.UpperArm or BodyPartType.LowerArm => new Color(140, 100, 80),
            BodyPartType.Hand or BodyPartType.Finger => new Color(170, 130, 100),
            BodyPartType.UpperLeg or BodyPartType.LowerLeg => new Color(130, 90, 70),
            BodyPartType.Foot or BodyPartType.Toe => new Color(150, 110, 90),
            BodyPartType.Ear or BodyPartType.Nose => new Color(190, 140, 120),
            BodyPartType.Eye => new Color(200, 200, 180),
            _ => new Color(140, 60, 60)
        };
}
