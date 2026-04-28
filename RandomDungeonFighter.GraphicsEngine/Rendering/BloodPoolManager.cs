using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Manages all active and completed blood pools beneath severed limbs.
/// Pools expand as drain tick results arrive and remain permanently after draining completes.
/// </summary>
internal sealed class BloodPoolManager
{
    private readonly List<BloodPoolEffect> _pools = new();
    private readonly Dictionary<Guid, BloodPoolEffect> _poolLookup = new();
    private Texture2D? _circleTexture;
    private Texture2D? _pixel;

    /// <summary>World-to-radius conversion: <c>sqrt(litres) * factor</c> gives tiles.</summary>
    private const float RadiusPerSqrtLitre = 0.6f;

    /// <summary>Flow extension grows at this multiple of the perpendicular radius.</summary>
    private const float FlowExtensionRatio = 2.0f;

    /// <summary>Number of overlapping blobs used to create organic irregular edges.</summary>
    private const int BlobCount = 5;

    public IReadOnlyList<BloodPoolEffect> Pools => _pools;

    /// <summary>
    /// Initialises textures. Creates a circle texture if one is not supplied.
    /// </summary>
    public void Init(Texture2D? pixel)
    {
        _pixel = pixel;

        if (pixel?.GraphicsDevice is not null && _circleTexture is null)
        {
            const int size = 16;
            _circleTexture = new Texture2D(pixel.GraphicsDevice, size, size);
            var data = new Color[size * size];
            var center = (size - 1) / 2f;
            var rSq = center * center;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - center;
                var dy = y - center;
                data[y * size + x] = (dx * dx + dy * dy <= rSq) ? Color.White : Color.Transparent;
            }
            _circleTexture.SetData(data);
        }
    }

    /// <summary>
    /// Spawns a new blood pool at the given world position.
    /// </summary>
    public BloodPoolEffect SpawnPool(
        Guid limbObjectId,
        float worldX, float worldY,
        int depthLevel, int dungeonIndex,
        double bloodLitres,
        uint bloodColorPacked,
        float flowDirX, float flowDirY)
    {
        var maxRadius = (float)Math.Sqrt(Math.Max(bloodLitres, 0.001)) * RadiusPerSqrtLitre;

        var pool = new BloodPoolEffect
        {
            LimbObjectId = limbObjectId,
            WorldX = worldX,
            WorldY = worldY,
            DepthLevel = depthLevel,
            DungeonIndex = dungeonIndex,
            FlowDirX = flowDirX,
            FlowDirY = flowDirY,
            BloodColorPacked = bloodColorPacked,
            InitialBloodLitres = bloodLitres,
            MaxRadiusTiles = maxRadius,
            ShapeSeed = HashCode.Combine(worldX, worldY, depthLevel, dungeonIndex)
        };

        _pools.Add(pool);
        _poolLookup[limbObjectId] = pool;
        return pool;
    }

    /// <summary>
    /// Updates pool sizes from the latest drain tick results.
    /// </summary>
    public void Update(IReadOnlyList<DrainTickResult> drainResults)
    {
        for (var i = 0; i < drainResults.Count; i++)
        {
            var result = drainResults[i];
            if (!_poolLookup.TryGetValue(result.LimbObjectId, out var pool))
                continue;

            pool.TotalDrainedLitres = result.TotalDrainedLitres;

            var sqrtDrained = (float)Math.Sqrt(Math.Max(pool.TotalDrainedLitres, 0.0));
            pool.CurrentRadiusTiles = Math.Min(sqrtDrained * RadiusPerSqrtLitre, pool.MaxRadiusTiles);
            pool.FlowExtensionTiles = pool.CurrentRadiusTiles * FlowExtensionRatio;

            if (result.RemainingRatio <= 0.0)
                pool.IsDrainComplete = true;
        }
    }

    /// <summary>
    /// Draws all pools that match the current depth level and dungeon index.
    /// Call during the manual SpriteBatch floor pass, below creatures and placed objects.
    /// </summary>
    public void Draw(
        SpriteBatch sb,
        int depthLevel, int dungeonIndex,
        Func<float, float, Vector2> worldToScreen,
        float tileSize)
    {
        var tex = _circleTexture ?? _pixel;
        if (tex is null)
            return;

        for (var i = 0; i < _pools.Count; i++)
        {
            var pool = _pools[i];
            if (pool.DepthLevel != depthLevel || pool.DungeonIndex != dungeonIndex)
                continue;

            if (pool.CurrentRadiusTiles <= 0f)
                continue;

            DrawPool(sb, tex, pool, worldToScreen, tileSize);
        }
    }

    private static void DrawPool(
        SpriteBatch sb,
        Texture2D tex,
        BloodPoolEffect pool,
        Func<float, float, Vector2> worldToScreen,
        float tileSize)
    {
        var baseR = (int)((pool.BloodColorPacked >> 24) & 0xFF);
        var baseG = (int)((pool.BloodColorPacked >> 16) & 0xFF);
        var baseB = (int)((pool.BloodColorPacked >> 8) & 0xFF);

        var rng = new Random(pool.ShapeSeed);
        var radiusPx = pool.CurrentRadiusTiles * tileSize;
        var flowExtPx = pool.FlowExtensionTiles * tileSize;

        var center = worldToScreen(pool.WorldX, pool.WorldY);
        var perpX = -pool.FlowDirY;
        var perpY = pool.FlowDirX;

        for (var b = 0; b < BlobCount; b++)
        {
            var flowBias = (float)(rng.NextDouble() * 0.8 + 0.1);
            var perpBias = (float)(rng.NextDouble() - 0.5) * 0.6f;
            var sizeMul = 0.5f + (float)rng.NextDouble() * 0.7f;

            var offsetX = pool.FlowDirX * flowExtPx * flowBias + perpX * radiusPx * perpBias;
            var offsetY = pool.FlowDirY * flowExtPx * flowBias + perpY * radiusPx * perpBias;

            var blobCenter = new Vector2(center.X + offsetX, center.Y + offsetY);
            var blobRadiusX = radiusPx * sizeMul;
            var blobRadiusY = radiusPx * sizeMul * 0.7f;

            var colorVariance = rng.Next(-15, 5);
            var r = Math.Clamp(baseR + colorVariance, 0, 255);
            var g = Math.Clamp(baseG + colorVariance / 2, 0, 255);
            var bVal = Math.Clamp(baseB + colorVariance / 3, 0, 255);
            var alpha = Math.Clamp(180 + rng.Next(-30, 20), 60, 220);
            var color = new Color(r, g, bVal, alpha);

            var origin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
            var scaleX = blobRadiusX * 2f / tex.Width;
            var scaleY = blobRadiusY * 2f / tex.Height;

            var angle = MathF.Atan2(pool.FlowDirY, pool.FlowDirX);

            sb.Draw(tex, blobCenter, null, color,
                angle, origin, new Vector2(scaleX, scaleY),
                SpriteEffects.None, 0f);
        }
    }

    /// <summary>Removes all pools (e.g. on room/level transition).</summary>
    public void Clear()
    {
        _pools.Clear();
        _poolLookup.Clear();
    }
}
