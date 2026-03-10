using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Input;

namespace ThirdPersonPlatformer.Scenes;

/// <summary>
/// First-person camera controller. Reads mouse delta for yaw/pitch.
/// Q/E keys rotate left/right as a fallback when mouse is not locked.
/// Exposes <see cref="Yaw"/> for camera-relative WASD in <see cref="PlayerScript"/>.
/// </summary>
public sealed class DungeonCameraScript : SyncScript
{
    private float _yaw;
    private float _pitch;
    private const float MouseSensitivity = 180f; // degrees per full window swipe (MouseDelta is normalized 0-1)
    private const float KeyTurnSpeed = 90f; // degrees per second
    private const float MaxPitch = 85f;

    public float Yaw => _yaw;

    public override void Start()
    {
        base.Start();
        Game.IsMouseVisible = false;
        Input.LockMousePosition(true);
    }

    public override void Update()
    {
        var dt = (float)Game.UpdateTime.Elapsed.TotalSeconds;

        // Mouse look
        var mouseDelta = Input.MouseDelta;
        _yaw -= mouseDelta.X * MouseSensitivity;
        _pitch -= mouseDelta.Y * MouseSensitivity;

        // Keyboard turning — Q/E or Left/Right arrow (when not used for strafing)
        if (Input.IsKeyDown(Keys.Q))
            _yaw += KeyTurnSpeed * dt;
        if (Input.IsKeyDown(Keys.E))
            _yaw -= KeyTurnSpeed * dt;

        _pitch = MathUtil.Clamp(_pitch, -MaxPitch, MaxPitch);

        Entity.Transform.Rotation = Quaternion.RotationYawPitchRoll(
            MathUtil.DegreesToRadians(_yaw),
            MathUtil.DegreesToRadians(_pitch),
            0f);

        if (Input.IsKeyPressed(Keys.Escape))
        {
            Input.UnlockMousePosition();
            Game.IsMouseVisible = true;
        }

        if (Game.IsMouseVisible && Input.IsMouseButtonPressed(MouseButton.Left))
        {
            Input.LockMousePosition(true);
            Game.IsMouseVisible = false;
        }
    }
}
