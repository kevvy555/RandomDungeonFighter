using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Great-circle surface movement and spherical coordinate unwrapping.
/// </summary>
public static class GameSessionSurfaceMovementPolicy
{
    public readonly record struct SurfaceAdvanceResult(
        double SphereTheta,
        double SpherePhi,
        double UnwrappedPhi,
        double UnwrappedTheta,
        double WorldX,
        double WorldY,
        double WorldZ,
        SegmentAddress Segment);

    public static bool TryComputeScreenMovement(
        InputState input,
        float facingAngle,
        out double dxInput,
        out double dyInput)
    {
        var forwardX = Math.Sin(facingAngle);
        var forwardY = -Math.Cos(facingAngle);
        var rightX = Math.Cos(facingAngle);
        var rightY = Math.Sin(facingAngle);

        dxInput = 0;
        dyInput = 0;
        if (input.Up) { dxInput += forwardX; dyInput += forwardY; }
        if (input.Down) { dxInput -= forwardX; dyInput -= forwardY; }
        if (input.StrafeLeft) { dxInput -= rightX; dyInput -= rightY; }
        if (input.StrafeRight) { dxInput += rightX; dyInput += rightY; }

        if (dxInput == 0 && dyInput == 0)
            return false;

        var len = Math.Sqrt(dxInput * dxInput + dyInput * dyInput);
        dxInput /= len;
        dyInput /= len;
        return true;
    }

    public static double ComputeAngularSpeed(
        double speedTilesPerSecond,
        double sphereRadius,
        int segmentSizeTiles)
        => speedTilesPerSecond / (sphereRadius * segmentSizeTiles);

    public static (double Nx, double Ny, double Nz, double Ex, double Ey, double NorthX, double NorthY, double NorthZ)
        ComputeUnitSphereBasis(double sphereTheta, double spherePhi)
    {
        var sinT = Math.Sin(sphereTheta);
        var cosT = Math.Cos(sphereTheta);
        var sinP = Math.Sin(spherePhi);
        var cosP = Math.Cos(spherePhi);

        return (
            sinT * cosP,
            sinT * sinP,
            cosT,
            -sinP,
            cosP,
            -cosT * cosP,
            -cosT * sinP,
            sinT);
    }

    public static (double Tx, double Ty, double Tz) ComputeTangentDirection(
        double dxInput,
        double dyInput,
        double ex,
        double ey,
        double northX,
        double northY,
        double northZ)
    {
        var tx = dxInput * ex + (-dyInput) * northX;
        var ty = dxInput * ey + (-dyInput) * northY;
        var tz = (-dyInput) * northZ;
        var tLen = Math.Sqrt(tx * tx + ty * ty + tz * tz);
        if (tLen < 1e-10)
            return (0, 0, 0);

        return (tx / tLen, ty / tLen, tz / tLen);
    }

    public static (double Theta, double Phi) GreatCircleStep(
        double nx, double ny, double nz,
        double tx, double ty, double tz,
        double angularDelta)
    {
        var cosD = Math.Cos(angularDelta);
        var sinD = Math.Sin(angularDelta);
        var newNx = nx * cosD + tx * sinD;
        var newNy = ny * cosD + ty * sinD;
        var newNz = nz * cosD + tz * sinD;

        var nLen = Math.Sqrt(newNx * newNx + newNy * newNy + newNz * newNz);
        newNx /= nLen;
        newNy /= nLen;
        newNz /= nLen;

        var newTheta = Math.Acos(Math.Clamp(newNz, -1.0, 1.0));
        var newPhi = Math.Atan2(newNy, newNx);
        if (newPhi < 0)
            newPhi += 2 * Math.PI;

        return (newTheta, newPhi);
    }

    public static (double UnwrappedPhi, double UnwrappedTheta) UnwrapSphericalDelta(
        double sphereTheta,
        double spherePhi,
        double unwrappedPhi,
        double unwrappedTheta,
        double newTheta,
        double newPhi)
    {
        var deltaPhi = newPhi - spherePhi;
        if (deltaPhi > Math.PI) deltaPhi -= 2 * Math.PI;
        if (deltaPhi < -Math.PI) deltaPhi += 2 * Math.PI;

        return (unwrappedPhi + deltaPhi, unwrappedTheta + (newTheta - sphereTheta));
    }

    public static (double WorldX, double WorldY, double WorldZ) WorldPositionOnSphere(
        SphereRegionShape sphere,
        double sphereTheta,
        double spherePhi)
    {
        var worldX = sphere.CenterX + sphere.Radius * Math.Sin(sphereTheta) * Math.Cos(spherePhi);
        var worldY = sphere.CenterY + sphere.Radius * Math.Sin(sphereTheta) * Math.Sin(spherePhi);
        var worldZ = sphere.CenterZ + sphere.Radius * Math.Cos(sphereTheta);
        return (worldX, worldY, worldZ);
    }

    public static SegmentAddress SegmentFromWorldPosition(double worldX, double worldY, double worldZ)
        => new(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(worldZ));

    public static (float LocalX, float LocalY) SurfacePlayerLocalPosition(
        int segmentSizeTiles,
        float fracPhi,
        float fracTheta)
    {
        var half = segmentSizeTiles / 2f;
        return (half + fracPhi, half + fracTheta);
    }

    public static SurfaceAdvanceResult? TryAdvance(
        SphereRegionShape sphere,
        double sphereTheta,
        double spherePhi,
        double unwrappedPhi,
        double unwrappedTheta,
        InputState input,
        float facingAngle,
        double speedTilesPerSecond,
        int segmentSizeTiles,
        float deltaSeconds,
        float speedOverride = 0f)
    {
        if (!TryComputeScreenMovement(input, facingAngle, out var dxInput, out var dyInput))
            return null;

        var effectiveSpeed = speedOverride > 0f ? speedOverride : speedTilesPerSecond;
        var angularDelta = ComputeAngularSpeed(effectiveSpeed, sphere.Radius, segmentSizeTiles) * deltaSeconds;

        var (nx, ny, nz, ex, ey, northX, northY, northZ) = ComputeUnitSphereBasis(sphereTheta, spherePhi);
        var (tx, ty, tz) = ComputeTangentDirection(dxInput, dyInput, ex, ey, northX, northY, northZ);
        if (tx == 0 && ty == 0 && tz == 0)
            return null;

        var (newTheta, newPhi) = GreatCircleStep(nx, ny, nz, tx, ty, tz, angularDelta);
        var (newUnwrappedPhi, newUnwrappedTheta) = UnwrapSphericalDelta(
            sphereTheta, spherePhi, unwrappedPhi, unwrappedTheta, newTheta, newPhi);

        var (worldX, worldY, worldZ) = WorldPositionOnSphere(sphere, newTheta, newPhi);
        var seg = SegmentFromWorldPosition(worldX, worldY, worldZ);

        return new SurfaceAdvanceResult(
            newTheta, newPhi, newUnwrappedPhi, newUnwrappedTheta, worldX, worldY, worldZ, seg);
    }
}
