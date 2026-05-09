using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Input;

namespace RandomDungeonFighter.Stride3D.Scenes;

/// <summary>
/// Reads Stride keyboard input, computes camera-relative movement,
/// delegates collision to <see cref="SegmentWorld.MoveWithSlide"/>,
/// then maps the Core player position back to the Stride transform.
/// Core 2D (X, Y) → Stride (X, PlayerY, Z) with Y-up.
/// </summary>
public sealed class PlayerScript : SyncScript
{
    private const float PlayerY = 1.5f;

    public SegmentWorld? World { get; set; }
    public float SpeedTilesPerSecond { get; set; } = 6f;

    /// <summary>
    /// Reference to the camera script — provides yaw for camera-relative WASD.
    /// </summary>
    public DungeonCameraScript? CameraScript { get; set; }

    public override void Update()
    {
        if (World is null)
            return;

        var forward = Input.IsKeyDown(Keys.W) || Input.IsKeyDown(Keys.Up);
        var backward = Input.IsKeyDown(Keys.S) || Input.IsKeyDown(Keys.Down);
        var left = Input.IsKeyDown(Keys.A) || Input.IsKeyDown(Keys.Left);
        var right = Input.IsKeyDown(Keys.D) || Input.IsKeyDown(Keys.Right);

        if (!forward && !backward && !left && !right)
            return;

        // Compute camera-relative direction in Core 2D coordinates.
        // Core X = Stride X (east), Core Y = Stride Z (south).
        // Stride default forward is -Z (north), yaw rotates around Y.
        var yawRad = CameraScript is not null
            ? MathUtil.DegreesToRadians(CameraScript.Yaw)
            : 0f;

        var fwdX = -MathF.Sin(yawRad);
        var fwdY = -MathF.Cos(yawRad);
        var rgtX = MathF.Cos(yawRad);
        var rgtY = -MathF.Sin(yawRad);

        var dx = 0f;
        var dy = 0f;
        if (forward)  { dx += fwdX; dy += fwdY; }
        if (backward) { dx -= fwdX; dy -= fwdY; }
        if (left)     { dx -= rgtX; dy -= rgtY; }
        if (right)    { dx += rgtX; dy += rgtY; }

        var len = MathF.Sqrt(dx * dx + dy * dy);
        if (len <= 0f)
            return;

        dx /= len;
        dy /= len;

        var step = SpeedTilesPerSecond * (float)Game.UpdateTime.Elapsed.TotalSeconds;
        World.MoveWithSlide(dx * step, dy * step);

        Entity.Transform.Position = new Vector3(World.Player.X, PlayerY, World.Player.Y);
    }
}
