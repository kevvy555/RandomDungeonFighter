using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Centralizes pixel width used for <see cref="CreatureLimbRenderer"/> so players and
/// monsters share the same world-to-sprite scale (master: creature sprite scale × tile size).
/// </summary>
public static class CreatureSpriteSizing
{
    /// <summary>Base limb body pixel width (torso) with no per-frame walk/corpse modifiers.</summary>
    public static float BaseBodyPixelSize(float tileSize, float creatureSpriteScale) =>
        tileSize * creatureSpriteScale;

    /// <summary>Local player limb path: same base as monsters, plus corpse squash and walk bob.</summary>
    public static float PlayerLimbBodyPixelSize(
        float tileSize,
        float creatureSpriteScale,
        float smoothCorpseScale,
        float walkBobScale) =>
        BaseBodyPixelSize(tileSize, creatureSpriteScale) * smoothCorpseScale * walkBobScale;
}
