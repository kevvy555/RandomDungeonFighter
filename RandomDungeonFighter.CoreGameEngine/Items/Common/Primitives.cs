namespace RandomDungeonFighter.CoreGameEngine.Items.Common
{
    public sealed record Transform2D(
        double X,
        double Y,
        double RotationDeg,
        double ScaleX,
        double ScaleY);

    /// <summary>
    /// 3D transform for physical objects in the world.
    /// Position is relative to the object's parent or local segment origin.
    /// </summary>
    public sealed record Transform3D(
        double X,
        double Y,
        double Z,
        double RotationDeg,
        double ScaleX,
        double ScaleY,
        double ScaleZ,
        double RotationXDeg = 0,
        double RotationYDeg = 0)
    {
        /// <summary>Returns the 2D projection of this transform (drops Z and ScaleZ).</summary>
        public Transform2D To2D() => new(X, Y, RotationDeg, ScaleX, ScaleY);

        /// <summary>Creates a Transform3D from a 2D transform, defaulting Z and ScaleZ.</summary>
        public static Transform3D From2D(Transform2D t2d, double z = 0.0, double scaleZ = 1.0)
            => new(t2d.X, t2d.Y, z, t2d.RotationDeg, t2d.ScaleX, t2d.ScaleY, scaleZ);

        /// <summary>Rotation about local X, then Y, then legacy Z; no engine-specific math.</summary>
        public System.Numerics.Quaternion Orientation()
        {
            const double radians = System.Math.PI / 180;
            return System.Numerics.Quaternion.Normalize(
                System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ,(float)(RotationDeg*radians)) *
                System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitY,(float)(RotationYDeg*radians)) *
                System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitX,(float)(RotationXDeg*radians)));
        }

        public static readonly Transform3D Identity = new(0, 0, 0, 0, 1, 1, 1);
    }

    public sealed record DurabilityState(double Current01); // 0..1

    public sealed record InstabilityState(int Current); // 0..Max
}
