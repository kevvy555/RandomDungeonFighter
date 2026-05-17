using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

/// <summary>
/// Strategy interface for drawing individual body parts.
/// Two implementations: <see cref="TextureLimbDrawStrategy"/> (textured) and
/// <see cref="DebugLimbDrawStrategy"/> (pink debug shapes).
/// The active strategy is selected based on the creature's debug render mode.
/// </summary>
public interface ILimbDrawStrategy
{
    /// <summary>
    /// Draws a single external body part.
    /// </summary>
    /// <param name="sb">Active SpriteBatch (already in a Begin/End block).</param>
    /// <param name="entry">Layout data for this limb.</param>
    /// <param name="screenPos">Screen-space position of the part centre.</param>
    /// <param name="pixelWidth">Width of this part in screen pixels.</param>
    /// <param name="pixelHeight">Height of this part in screen pixels.</param>
    /// <param name="totalRotation">Combined rotation (facing + animation) in radians.</param>
    /// <param name="transparency">Alpha multiplier: 1.0 = fully opaque, 0.5 = semi-transparent.</param>
    /// <param name="animPitch">Pitch angle in radians for crossfade blending (0 = front-facing).</param>
    /// <param name="animYaw">Yaw angle in radians for crossfade blending (0 = front-facing).</param>
    /// <param name="animRoll">Roll angle in radians for box-projection side reveal (0 = no roll).</param>
    void DrawLimb(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency,
        float animPitch = 0f, float animYaw = 0f, float animRoll = 0f);

    /// <summary>
    /// Draws an internal organ.
    /// </summary>
    void DrawOrgan(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency,
        float animPitch = 0f, float animYaw = 0f, float animRoll = 0f);

    /// <summary>
    /// Draws an equipment overlay on a limb.
    /// </summary>
    void DrawEquipment(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, WornItemEntry item);

    /// <summary>
    /// Draws a weapon or held item at the hand's position and rotation.
    /// Called when a hand body part has a held item during rendering.
    /// </summary>
    /// <param name="sb">Active SpriteBatch (already in a Begin/End block).</param>
    /// <param name="handEntry">Layout entry for the hand holding the item.</param>
    /// <param name="screenPos">Screen-space position of the hand centre.</param>
    /// <param name="pixelWidth">Width of the hand in screen pixels.</param>
    /// <param name="pixelHeight">Height of the hand in screen pixels.</param>
    /// <param name="totalRotation">Combined rotation (facing + animation) in radians.</param>
    /// <param name="weaponTexture">The weapon's rendered texture. Null skips drawing.</param>
    /// <param name="weaponScale">Relative to torso: drawn max extent <c>bodyPixelWidth * weaponScale</c> (legacy body renderer contract).</param>
    /// <param name="bodyPixelWidth">Torso width in pixels (<see cref="CreatureLimbRenderer"/> body scale).</param>
    /// <param name="weaponGripOriginPixels">When set, draw pivot in source texture pixels (same space as <c>ItemRenderer</c> RT). When null, use legacy handle heuristic.</param>
    /// <param name="weaponWidthScale">Projection scale applied to the weapon's draw width (1 = no in-hand tilt, &lt;1 = weapon rolled to point down into the scene).</param>
    /// <param name="weaponHeightScale">Foreshortening scale applied to the weapon's draw height (1 = no foreshortening, &lt;1 = arm pitched forward toward the wall).</param>
    void DrawHeldItem(SpriteBatch sb, LimbLayoutEntry handEntry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation,
        Texture2D? weaponTexture, float weaponScale, float bodyPixelWidth,
        Vector2? weaponGripOriginPixels = null, float weaponWidthScale = 1f, float weaponHeightScale = 1f);
}
