namespace MineIT.WorldGeneration.Coordinates.Geometry;

public readonly record struct Vector3D(double X, double Y, double Z)
{
    public double Length()
    {
        return Math.Sqrt((X * X) + (Y * Y) + (Z * Z));
    }

    public double LengthSquared()
    {
        return (X * X) + (Y * Y) + (Z * Z);
    }

    public Vector3D Normalize()
    {
        var length = Length();
        if (length <= 1e-12)
            return this;

        return this / length;
    }

    public static double Dot(Vector3D a, Vector3D b)
    {
        return (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
    }

    public static Vector3D Cross(Vector3D a, Vector3D b)
    {
        return new Vector3D(
            (a.Y * b.Z) - (a.Z * b.Y),
            (a.Z * b.X) - (a.X * b.Z),
            (a.X * b.Y) - (a.Y * b.X));
    }

    public static Vector3D operator +(Vector3D a, Vector3D b)
    {
        return new Vector3D(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    }

    public static Vector3D operator -(Vector3D a, Vector3D b)
    {
        return new Vector3D(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    }

    public static Vector3D operator *(Vector3D value, double scale)
    {
        return new Vector3D(value.X * scale, value.Y * scale, value.Z * scale);
    }

    public static Vector3D operator /(Vector3D value, double scale)
    {
        return new Vector3D(value.X / scale, value.Y / scale, value.Z / scale);
    }
}
