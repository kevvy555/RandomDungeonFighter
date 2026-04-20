namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Receives the rendered body offset computed by the leg foreshortening strategy
/// each frame so that game logic (hitboxes, interaction volumes) can mirror the
/// visual shift.
/// </summary>
/// <remarks>
/// The offset is in normalised body units (torso width = 1.0) aligned to the
/// creature's facing direction. Callers must scale and rotate it to world
/// coordinates before applying to hitboxes.
///
/// In the 2-D dungeon, <c>DungeonTileRenderer</c> calls this after each
/// <c>DrawPlayerSprite</c>. A future 3-D implementation provides the same
/// interface so Core gameplay logic is unaffected.
/// </remarks>
public interface IBodyOffsetReceiver
{
    /// <summary>
    /// Called once per rendered frame with the computed body offset.
    /// </summary>
    /// <param name="offsetX">
    /// Normalised body-space X offset (torso width = 1.0).
    /// <c>0</c> when no shift is active (airborne, one-leg-pitched, etc.).
    /// </param>
    /// <param name="offsetY">
    /// Normalised body-space Y offset.
    /// </param>
    void ApplyBodyOffset(float offsetX, float offsetY);
}
