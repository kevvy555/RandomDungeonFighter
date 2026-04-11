using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Resolves tissue layer penetration based on wound severity and weapon type.
/// Pure calculation — no side effects.
/// </summary>
public sealed class TissueDepthService
{
    /// <summary>
    /// Determines how deeply a wound penetrates through tissue layers.
    /// </summary>
    /// <param name="part">The body part that was hit.</param>
    /// <param name="severity">Wound severity from the wound step.</param>
    /// <param name="weaponType">Type of weapon used (affects penetration modifier).</param>
    /// <returns>The depth of tissue penetration.</returns>
    public PenetrationDepth ResolvePenetration(
        BodyPartComponent part,
        WoundSeverity severity,
        WeaponType weaponType)
    {
        if (severity == WoundSeverity.None)
            return PenetrationDepth.None;

        // Base depth from wound severity
        var baseDepth = severity switch
        {
            WoundSeverity.Scratch => PenetrationDepth.Surface,
            WoundSeverity.Cut => PenetrationDepth.Flesh,
            WoundSeverity.DeepWound => PenetrationDepth.Bone,
            WoundSeverity.Severed => PenetrationDepth.OrganReach,
            _ => PenetrationDepth.None
        };

        // Weapon type modifier
        var config = WeaponPenetrationConfig.Defaults.TryGetValue(weaponType, out var wpc)
            ? wpc
            : null;

        if (config == null)
            return baseDepth;

        // Piercing weapons increase depth, slashing/blunt decrease
        float modifier = config.PenetrationModifier;

        if (modifier > 0.3f && baseDepth < PenetrationDepth.OrganReach)
        {
            // High penetration bonus — upgrade depth by one level
            baseDepth = (PenetrationDepth)((int)baseDepth + 1);
        }

        // Check tissue composition — parts without bone skip the bone layer
        if (baseDepth == PenetrationDepth.Bone)
        {
            bool hasBone = false;
            IReadOnlyList<BodyPartTissue> tissues = part.Tissues;
            for (int i = 0; i < tissues.Count; i++)
            {
                if (tissues[i] == BodyPartTissue.Bone)
                {
                    hasBone = true;
                    break;
                }
            }

            if (!hasBone)
                baseDepth = PenetrationDepth.Flesh;
        }

        return baseDepth;
    }
}
