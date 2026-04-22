using Stride.Core.Mathematics;
using Stride.Engine;

namespace RandomDungeonFighter.Stride3D.Scenes;

/// <summary>
/// First-person camera controller. Reads mouse delta for yaw/pitch,
/// keeps the camera attached to its parent entity (the player).
/// </summary>
public sealed class DungeonCameraScript : SyncScript
{
    private float _yaw;
    private float _pitch;
    private const float Sensitivity = 0.3f;
    private const float MaxPitch = 85f;

    /// <summary>Current yaw angle in degrees (used by PlayerScript for camera-relative movement).</summary>
    public float Yaw => _yaw;

    public override void Start()
    {
        base.Start();
        Game.IsMouseVisible = false;
        Input.LockMousePosition(true);
    }

    public override void Update()
    {
        var mouseDelta = Input.MouseDelta;

        _yaw -= mouseDelta.X * Sensitivity;
        _pitch -= mouseDelta.Y * Sensitivity;
        _pitch = MathUtil.Clamp(_pitch, -MaxPitch, MaxPitch);

        Entity.Transform.Rotation = Quaternion.RotationYawPitchRoll(
            MathUtil.DegreesToRadians(_yaw),
            MathUtil.DegreesToRadians(_pitch),
            0f);

        // ESC to release mouse
        if (Input.IsKeyPressed(Stride.Input.Keys.Escape))
        {
            Input.UnlockMousePosition();
            Game.IsMouseVisible = true;
        }

        // Click to re-lock mouse
        if (Game.IsMouseVisible && Input.IsMouseButtonPressed(Stride.Input.MouseButton.Left))
        {
            Input.LockMousePosition(true);
            Game.IsMouseVisible = false;
        }
    }
}
