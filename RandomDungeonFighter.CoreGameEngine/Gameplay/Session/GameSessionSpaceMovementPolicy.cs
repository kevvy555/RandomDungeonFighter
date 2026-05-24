using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Space-mode thrust, gravity, damping, and surface re-entry angles.
/// </summary>
public static class GameSessionSpaceMovementPolicy
{
    public const double TransitionAltitudeTiles = 10.0;
    public const double SpeedMultiplier = 10.0;
    public const double GravityStrength = 0.1;
    public const double FrictionPerSecond = 0.5;
    public const double MaxSpeed = 5.0;
    public const double EntryGracePeriodSeconds = 2.0;
    public const double EscapeVelocityMultiplier = 0.5;

    public static bool ShouldTransitionToSpace(double surfaceAltitudeTiles)
        => surfaceAltitudeTiles >= TransitionAltitudeTiles;

    public static (double ThrustX, double ThrustY) ComputeNormalizedThrust(InputState input)
    {
        var thrustX = 0.0;
        var thrustY = 0.0;
        if (input.Left) thrustX -= 1;
        if (input.Right) thrustX += 1;
        if (input.Up) thrustY -= 1;
        if (input.Down) thrustY += 1;

        if (thrustX == 0 && thrustY == 0)
            return (0, 0);

        var len = Math.Sqrt(thrustX * thrustX + thrustY * thrustY);
        return (thrustX / len, thrustY / len);
    }

    public static (double Vx, double Vy, double Vz) ComputeEscapeVelocity(
        double offsetX,
        double offsetY,
        double offsetZ,
        double escapeMultiplier = EscapeVelocityMultiplier)
    {
        var dist = Math.Sqrt(offsetX * offsetX + offsetY * offsetY + offsetZ * offsetZ);
        if (dist < 1e-10)
            return (0, 0, 0);

        return (
            (offsetX / dist) * escapeMultiplier,
            (offsetY / dist) * escapeMultiplier,
            (offsetZ / dist) * escapeMultiplier);
    }

    public static double ComputeFrictionDamping(float deltaSeconds)
        => Math.Exp(-FrictionPerSecond * deltaSeconds);

    public static void ApplyGravityFromSphere(
        ref double velocityX,
        ref double velocityY,
        ref double velocityZ,
        double positionX,
        double positionY,
        double positionZ,
        SphereRegionShape sphere,
        float deltaSeconds)
    {
        var gx = sphere.CenterX - positionX;
        var gy = sphere.CenterY - positionY;
        var gz = sphere.CenterZ - positionZ;
        var distSq = gx * gx + gy * gy + gz * gz;
        if (distSq < 1e-6)
            return;

        var dist = Math.Sqrt(distSq);
        var force = GravityStrength * (sphere.Radius * sphere.Radius) / distSq;
        velocityX += (gx / dist) * force * deltaSeconds;
        velocityY += (gy / dist) * force * deltaSeconds;
        velocityZ += (gz / dist) * force * deltaSeconds;
    }

    public static void ClampSpeed(ref double velocityX, ref double velocityY, ref double velocityZ)
    {
        var speedSq = velocityX * velocityX + velocityY * velocityY + velocityZ * velocityZ;
        if (speedSq <= MaxSpeed * MaxSpeed)
            return;

        var scale = MaxSpeed / Math.Sqrt(speedSq);
        velocityX *= scale;
        velocityY *= scale;
        velocityZ *= scale;
    }

    /// <summary>
    /// Spherical surface angles (theta, phi) from offset from sphere centre.
    /// </summary>
    public static (double Theta, double Phi) SphericalAnglesFromOffset(double dx, double dy, double dz, double radius)
    {
        var r = Math.Max(radius, 1e-10);
        var theta = Math.Acos(Math.Clamp(dz / r, -1.0, 1.0));
        var phi = Math.Atan2(dy, dx);
        if (phi < 0)
            phi += 2 * Math.PI;
        return (theta, phi);
    }
}
