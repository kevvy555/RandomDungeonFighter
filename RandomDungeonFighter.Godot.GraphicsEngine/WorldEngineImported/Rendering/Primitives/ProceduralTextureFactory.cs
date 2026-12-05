using global::Godot;

namespace MineIT.Godot.GraphicsEngine.Rendering.Primitives;

public sealed record RgbaTextureData(int Width, int Height, byte[] Pixels);

public static class ProceduralTextureFactory
{
    // CPU Build methods may run on workers. Upload and Create methods are engine-thread only.
    public static ImageTexture Upload(RgbaTextureData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Width <= 0 || data.Height <= 0 || data.Pixels.Length != checked(data.Width * data.Height * 4))
            throw new ArgumentException("Invalid RGBA8 pixel buffer.", nameof(data));
        using var image = Image.CreateFromData(data.Width, data.Height, false, Image.Format.Rgba8, data.Pixels);
        return ImageTexture.CreateFromImage(image);
    }

    public static ImageTexture CreateSolidColorTexture(Color color) => Upload(BuildSolidColorTexture(color));
    public static ImageTexture CreateFilledCircleTexture(int sizePixels, Color color) =>
        Upload(BuildFilledCircleTexture(sizePixels, color));
    public static ImageTexture CreateRingTexture(int sizePixels, float innerRadiusPixels,
        float outerRadiusPixels, Color color) => Upload(BuildRingTexture(sizePixels, innerRadiusPixels, outerRadiusPixels, color));
    public static ImageTexture CreateSharpRingTexture(int sizePixels, float innerRadiusPixels,
        float outerRadiusPixels, Color color) => Upload(BuildSharpRingTexture(sizePixels, innerRadiusPixels, outerRadiusPixels, color));

    public static RgbaTextureData BuildSolidColorTexture(Color color)
    {
        return BuildTexture(1, 1, (_, _) => CreatePixel(color, 1f));
    }

    public static RgbaTextureData BuildFilledCircleTexture(int sizePixels, Color color)
    {
        var radius = (sizePixels - 2f) * 0.5f;
        return BuildTexture(sizePixels, sizePixels, (distance, _) =>
        {
            var alpha = Math.Clamp(radius + 0.8f - distance, 0f, 1f);
            return CreatePixel(color, alpha);
        });
    }

    public static RgbaTextureData BuildRingTexture(
        int sizePixels,
        float innerRadiusPixels,
        float outerRadiusPixels,
        Color color)
    {
        return BuildTexture(sizePixels, sizePixels, (distance, _) =>
        {
            var innerFade = SmoothStep(innerRadiusPixels - 1.1f, innerRadiusPixels + 1.1f, distance);
            var outerFade = 1f - SmoothStep(outerRadiusPixels - 1.1f, outerRadiusPixels + 1.1f, distance);
            var alpha = innerFade * outerFade;
            return CreatePixel(color, alpha);
        });
    }

    /// <summary>
    /// Ring with hard inner/outer edges for crisp selection highlights at any zoom level.
    /// </summary>
    public static RgbaTextureData BuildSharpRingTexture(
        int sizePixels,
        float innerRadiusPixels,
        float outerRadiusPixels,
        Color color)
    {
        return BuildTexture(sizePixels, sizePixels, (distance, _) =>
        {
            var alpha = distance >= innerRadiusPixels && distance <= outerRadiusPixels ? 1f : 0f;
            return CreatePixel(color, alpha);
        });
    }

    private static RgbaTextureData BuildTexture(
        int width,
        int height,
        Func<float, Vector2, (byte R, byte G, byte B, byte A)> pixelFactory)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        var pixels = new byte[checked(width * height * 4)];
        var center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var delta = new Vector2(x, y) - center;
                var distance = delta.Length();
                var pixel = pixelFactory(distance, delta);
                var index = ((y * width) + x) * 4;
                pixels[index] = pixel.R;
                pixels[index + 1] = pixel.G;
                pixels[index + 2] = pixel.B;
                pixels[index + 3] = pixel.A;
            }
        }

        return new RgbaTextureData(width, height, pixels);
    }

    private static (byte R, byte G, byte B, byte A) CreatePixel(Color color, float alphaScale)
    {
        var clampedAlpha = Math.Clamp(color.A * alphaScale, 0f, 1f);
        return (
            ToByte(color.R),
            ToByte(color.G),
            ToByte(color.B),
            ToByte(clampedAlpha));
    }

    private static float SmoothStep(float edge0, float edge1, float value)
    {
        if (edge0 >= edge1)
            return value >= edge1 ? 1f : 0f;

        var t = Math.Clamp((value - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    private static byte ToByte(float value)
    {
        return (byte)Math.Clamp((int)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f), 0, 255);
    }
}
