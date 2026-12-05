
namespace MineIT.WorldGeneration.Terrain.Height;

internal static class TerrainNoiseSampler
{
    public static Vector3D Warp(Vector3D unitDirection, double planetRadiusMeters, int seed, PlanetTerrainProfile profile)
    {
        var warpX = SampleFractalNoise(unitDirection, planetRadiusMeters, profile.DomainWarpWavelengthMeters, octaves: 3, persistence: 0.55, lacunarity: 2.0, seed + 809) * profile.DomainWarpDistanceMeters;
        var warpZ = SampleFractalNoise(unitDirection, planetRadiusMeters, profile.DomainWarpWavelengthMeters, octaves: 3, persistence: 0.55, lacunarity: 2.0, seed + 907) * profile.DomainWarpDistanceMeters;
        var address = CubeSphereProjection.FromUnitSphere(unitDirection);
        var (east, _, north) = SurfaceTangentBasis.Compute(address);
        var warpedPosition = CubeSphereProjection.ToPlanetPosition(address, planetRadiusMeters)
            + (east * warpX)
            + (north * warpZ);
        return warpedPosition.Normalize();
    }

    public static double SampleFractalNoise(
        Vector3D unitDirection,
        double planetRadiusMeters,
        double wavelengthMeters,
        int octaves,
        double persistence,
        double lacunarity,
        int seed)
    {
        var amplitude = 1d;
        var amplitudeSum = 0d;
        var frequency = planetRadiusMeters / Math.Max(wavelengthMeters, 1d);
        var value = 0d;

        for (var octave = 0; octave < octaves; octave++)
        {
            value += SampleValueNoise(unitDirection * frequency, seed + (octave * 7919)) * amplitude;
            amplitudeSum += amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }

        return amplitudeSum <= 0d ? 0d : value / amplitudeSum;
    }

    public static double SampleRidgedNoise(
        Vector3D unitDirection,
        double planetRadiusMeters,
        double wavelengthMeters,
        int octaves,
        double persistence,
        double lacunarity,
        int seed)
    {
        var value = SampleFractalNoise(unitDirection, planetRadiusMeters, wavelengthMeters, octaves, persistence, lacunarity, seed);
        return 1d - Math.Abs(value);
    }

    /// <summary>
    /// Fractal noise built from 3D gradient (Perlin-style) noise. Unlike <see cref="SampleFractalNoise"/>
    /// (value noise), the interpolated gradient is non-zero at integer lattice points, so it has no
    /// axis-aligned flat spots. This eliminates the concentric "bullseye" rings that value noise produces
    /// at cube-face centers, where the sample position lands on exact integer lattice coordinates (and the
    /// value-noise smoothstep has zero derivative there). Used for the hill / hill-country layers whose fine,
    /// high-contrast relief made those rings visible.
    /// </summary>
    public static double SampleFractalGradientNoise(
        Vector3D unitDirection,
        double planetRadiusMeters,
        double wavelengthMeters,
        int octaves,
        double persistence,
        double lacunarity,
        int seed)
    {
        var amplitude = 1d;
        var amplitudeSum = 0d;
        var frequency = planetRadiusMeters / Math.Max(wavelengthMeters, 1d);
        var value = 0d;

        for (var octave = 0; octave < octaves; octave++)
        {
            value += SampleGradientNoise(unitDirection * frequency, seed + (octave * 7919)) * amplitude;
            amplitudeSum += amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }

        return amplitudeSum <= 0d ? 0d : value / amplitudeSum;
    }

    /// <summary>
    /// Billow noise (sum of absolute-value gradient noise octaves), producing puffy rounded mounds
    /// (isolated-looking hills) separated by creases rather than the connected rolling ridges of plain
    /// fractal noise. Built on gradient noise so it does not produce cube-face-center rings. Normalized 0..1.
    /// </summary>
    public static double SampleBillowGradientNoise(
        Vector3D unitDirection,
        double planetRadiusMeters,
        double wavelengthMeters,
        int octaves,
        double persistence,
        double lacunarity,
        int seed,
        double creaseSoftness = 0d)
    {
        var amplitude = 1d;
        var amplitudeSum = 0d;
        var frequency = planetRadiusMeters / Math.Max(wavelengthMeters, 1d);
        var value = 0d;

        for (var octave = 0; octave < octaves; octave++)
        {
            var octaveNoise = SampleGradientNoise(unitDirection * frequency, seed + (octave * 7919));
            value += SoftAbs(octaveNoise, creaseSoftness) * amplitude;
            amplitudeSum += amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }

        return amplitudeSum <= 0d ? 0d : value / amplitudeSum;
    }

    /// <summary>
    /// 3D Worley F2−F1 cellular noise on the sphere. Near cell edges → 0; near centres → peaks.
    /// </summary>
    internal static WorleyCellSample SampleWorleyF2MinusF1(
        Vector3D unitDirection,
        double planetRadiusMeters,
        double cellSpacingMeters,
        int seed,
        int cellGainSeedOffset,
        double worleyNormalizer,
        double cellGainMin,
        double cellGainMax)
    {
        var frequency = planetRadiusMeters / Math.Max(cellSpacingMeters, 1d);
        var position = unitDirection * frequency;

        var cellX = (int)Math.Floor(position.X);
        var cellY = (int)Math.Floor(position.Y);
        var cellZ = (int)Math.Floor(position.Z);

        var f1 = double.MaxValue;
        var f2 = double.MaxValue;
        var winX = 0;
        var winY = 0;
        var winZ = 0;

        for (var offsetZ = -1; offsetZ <= 1; offsetZ++)
        {
            for (var offsetY = -1; offsetY <= 1; offsetY++)
            {
                for (var offsetX = -1; offsetX <= 1; offsetX++)
                {
                    var neighbourX = cellX + offsetX;
                    var neighbourY = cellY + offsetY;
                    var neighbourZ = cellZ + offsetZ;

                    var feature = new Vector3D(
                        neighbourX + HashToUnit01(neighbourX, neighbourY, neighbourZ, seed + 11),
                        neighbourY + HashToUnit01(neighbourX, neighbourY, neighbourZ, seed + 23),
                        neighbourZ + HashToUnit01(neighbourX, neighbourY, neighbourZ, seed + 37));

                    var distance = (position - feature).Length();
                    if (distance < f1)
                    {
                        f2 = f1;
                        f1 = distance;
                        winX = neighbourX;
                        winY = neighbourY;
                        winZ = neighbourZ;
                    }
                    else if (distance < f2)
                    {
                        f2 = distance;
                    }
                }
            }
        }

        var f2MinusF1 = Math.Max(f2 - f1, 0d);
        var value01 = Math.Clamp(f2MinusF1 / Math.Max(worleyNormalizer, 1e-9), 0d, 1d);
        var cellGain01 = cellGainMin + ((cellGainMax - cellGainMin) * HashToUnit01(winX, winY, winZ, seed + cellGainSeedOffset));

        return new WorleyCellSample(value01, cellGain01);
    }

    /// <summary>
    /// Rounds the sharp V-shaped crease that plain <see cref="Math.Abs(double)"/> produces at each billow
    /// zero-crossing. With <paramref name="softness"/> &gt; 0 the fold becomes a smooth parabolic valley
    /// (hyperbola sqrt(x^2 + s^2) - s), so mounds read as rounded hills instead of needle spikes. Zero
    /// softness reproduces exact <see cref="Math.Abs(double)"/> behaviour.
    /// </summary>
    private static double SoftAbs(double value, double softness)
    {
        if (softness <= 0d)
            return Math.Abs(value);

        return Math.Sqrt((value * value) + (softness * softness)) - softness;
    }

    private static double SampleValueNoise(Vector3D position, int seed)
    {
        var x0 = (int)Math.Floor(position.X);
        var y0 = (int)Math.Floor(position.Y);
        var z0 = (int)Math.Floor(position.Z);
        var x1 = x0 + 1;
        var y1 = y0 + 1;
        var z1 = z0 + 1;

        var tx = SmoothStep(position.X - x0);
        var ty = SmoothStep(position.Y - y0);
        var tz = SmoothStep(position.Z - z0);

        var c000 = HashToSignedUnitRange(x0, y0, z0, seed);
        var c100 = HashToSignedUnitRange(x1, y0, z0, seed);
        var c010 = HashToSignedUnitRange(x0, y1, z0, seed);
        var c110 = HashToSignedUnitRange(x1, y1, z0, seed);
        var c001 = HashToSignedUnitRange(x0, y0, z1, seed);
        var c101 = HashToSignedUnitRange(x1, y0, z1, seed);
        var c011 = HashToSignedUnitRange(x0, y1, z1, seed);
        var c111 = HashToSignedUnitRange(x1, y1, z1, seed);

        var c00 = Lerp(c000, c100, tx);
        var c01 = Lerp(c001, c101, tx);
        var c10 = Lerp(c010, c110, tx);
        var c11 = Lerp(c011, c111, tx);
        var c0 = Lerp(c00, c10, ty);
        var c1 = Lerp(c01, c11, ty);
        return Lerp(c0, c1, tz);
    }

    private static double SampleGradientNoise(Vector3D position, int seed)
    {
        var x0 = (int)Math.Floor(position.X);
        var y0 = (int)Math.Floor(position.Y);
        var z0 = (int)Math.Floor(position.Z);
        var x1 = x0 + 1;
        var y1 = y0 + 1;
        var z1 = z0 + 1;

        var fx = position.X - x0;
        var fy = position.Y - y0;
        var fz = position.Z - z0;

        var u = Fade(fx);
        var v = Fade(fy);
        var w = Fade(fz);

        var n000 = GradientDot(x0, y0, z0, seed, fx, fy, fz);
        var n100 = GradientDot(x1, y0, z0, seed, fx - 1d, fy, fz);
        var n010 = GradientDot(x0, y1, z0, seed, fx, fy - 1d, fz);
        var n110 = GradientDot(x1, y1, z0, seed, fx - 1d, fy - 1d, fz);
        var n001 = GradientDot(x0, y0, z1, seed, fx, fy, fz - 1d);
        var n101 = GradientDot(x1, y0, z1, seed, fx - 1d, fy, fz - 1d);
        var n011 = GradientDot(x0, y1, z1, seed, fx, fy - 1d, fz - 1d);
        var n111 = GradientDot(x1, y1, z1, seed, fx - 1d, fy - 1d, fz - 1d);

        var c00 = Lerp(n000, n100, u);
        var c01 = Lerp(n001, n101, u);
        var c10 = Lerp(n010, n110, u);
        var c11 = Lerp(n011, n111, u);
        var c0 = Lerp(c00, c10, v);
        var c1 = Lerp(c01, c11, v);

        return Lerp(c0, c1, w);
    }

    private static readonly double[] GradientVectors =
    {
        1d, 1d, 0d, -1d, 1d, 0d, 1d, -1d, 0d, -1d, -1d, 0d,
        1d, 0d, 1d, -1d, 0d, 1d, 1d, 0d, -1d, -1d, 0d, -1d,
        0d, 1d, 1d, 0d, -1d, 1d, 0d, 1d, -1d, 0d, -1d, -1d,
    };

    private static double GradientDot(int x, int y, int z, int seed, double dx, double dy, double dz)
    {
        var index = HashToGradientIndex(x, y, z, seed);
        var baseOffset = index * 3;
        return (GradientVectors[baseOffset] * dx)
            + (GradientVectors[baseOffset + 1] * dy)
            + (GradientVectors[baseOffset + 2] * dz);
    }

    private static int HashToGradientIndex(int x, int y, int z, int seed)
    {
        unchecked
        {
            ulong hash = (ulong)(x * 374761393);
            hash += (ulong)(y * 668265263);
            hash += (ulong)(z * 1274126177);
            hash += (ulong)(seed * 1442695041);
            hash = (hash ^ (hash >> 13)) * 1274126177UL;
            hash ^= hash >> 16;
            return (int)(hash % 12UL);
        }
    }

    private static double HashToSignedUnitRange(int x, int y, int z, int seed) =>
        (HashToUnit01(x, y, z, seed) * 2d) - 1d;

    private static double HashToUnit01(int x, int y, int z, int seed)
    {
        unchecked
        {
            ulong hash = (ulong)(x * 374761393);
            hash += (ulong)(y * 668265263);
            hash += (ulong)(z * 1274126177);
            hash += (ulong)(seed * 1442695041);
            hash = (hash ^ (hash >> 13)) * 1274126177UL;
            hash ^= hash >> 16;
            return (hash & 0xFFFFFFUL) / 16777215d;
        }
    }

    private static double Fade(double value) => value * value * value * ((value * ((value * 6d) - 15d)) + 10d);

    private static double SmoothStep(double value) => value * value * (3d - (2d * value));

    private static double Lerp(double a, double b, double t) => a + ((b - a) * t);
}
