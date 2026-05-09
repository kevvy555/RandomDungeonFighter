using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Input;

namespace ThirdPersonPlatformer.Scenes;

/// <summary>
/// Reads keyboard input, computes camera-relative movement,
/// delegates collision to <see cref="SegmentWorld.MoveWithSlide"/>,
/// then maps the Core player position back to the Stride transform.
/// Core 2D (X, Y) → Stride (X, PlayerY, Z) with Y-up.
/// </summary>
public sealed class PlayerScript : SyncScript
{
    private const float GroundY = 1.5f;
    private const float FlySpeedMultiplier = 3f; // Shift held = 3× speed

    public SegmentWorld? World { get; set; }
    public float SpeedTilesPerSecond { get; set; } = 6f;
    public DungeonCameraScript? CameraScript { get; set; }

    // Set to true to disable collision and enable free flight (Space/Ctrl = up/down).
    public bool NoClip { get; set; } = true;

    private float _flyY = GroundY;

    public override void Update()
    {
        if (World is null)
            return;

        var dt = (float)Game.UpdateTime.Elapsed.TotalSeconds;
        var speed = SpeedTilesPerSecond * (Input.IsKeyDown(Keys.LeftShift) ? FlySpeedMultiplier : 1f);
        var step = speed * dt;

        var forward  = Input.IsKeyDown(Keys.W) || Input.IsKeyDown(Keys.Up);
        var backward = Input.IsKeyDown(Keys.S) || Input.IsKeyDown(Keys.Down);
        var left     = Input.IsKeyDown(Keys.A) || Input.IsKeyDown(Keys.Left);
        var right    = Input.IsKeyDown(Keys.D) || Input.IsKeyDown(Keys.Right);
        var up       = NoClip && Input.IsKeyDown(Keys.Space);
        var down     = NoClip && Input.IsKeyDown(Keys.LeftCtrl);

        var yawRad = CameraScript is not null
            ? MathUtil.DegreesToRadians(CameraScript.Yaw)
            : 0f;

        var fwdX = -MathF.Sin(yawRad);
        var fwdY = -MathF.Cos(yawRad);
        var rgtX =  MathF.Cos(yawRad);
        var rgtY = -MathF.Sin(yawRad);

        var dx = 0f;
        var dy = 0f;
        if (forward)  { dx += fwdX; dy += fwdY; }
        if (backward) { dx -= fwdX; dy -= fwdY; }
        if (left)     { dx -= rgtX; dy -= rgtY; }
        if (right)    { dx += rgtX; dy += rgtY; }

        var hLen = MathF.Sqrt(dx * dx + dy * dy);
        if (hLen > 0f) { dx /= hLen; dy /= hLen; }

        if (NoClip)
        {
            World.Player.X += dx * step;
            World.Player.Y += dy * step;
            if (up)   _flyY += step;
            if (down) _flyY -= step;
        }
        else
        {
            if (hLen > 0f)
                World.MoveWithSlide(dx * step, dy * step);
            _flyY = GroundY;
        }

        Entity.Transform.Position = new Vector3(World.Player.X, _flyY, World.Player.Y);
    }
}
