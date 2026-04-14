using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

/// <summary>
/// Strategy interface for drawing individual body parts.
/// Two implementations: <see cref="TextureLimbDrawStrategy"/> (textured) and
/// <see cref="DebugLimbDrawStrategy"/> (pink debug shapes).
/// The active strategy is selected based on <see cref="RenderModeState.IsDebugMode"/>.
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
    void DrawLimb(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency);

    /// <summary>
    /// Draws an internal organ.
    /// </summary>
    void DrawOrgan(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency);

    /// <summary>
    /// Draws an equipment overlay on a limb (debug mode only for now).
    /// </summary>
    void DrawEquipment(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, WornItemEntry item);
}
