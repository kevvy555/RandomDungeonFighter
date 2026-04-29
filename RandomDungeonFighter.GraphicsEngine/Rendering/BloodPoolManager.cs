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

    /// <summary>Flow extension base ratio (small pools). Scales up with volume.</summary>
    private const float FlowExtensionRatioMin = 1.5f;

    /// <summary>Flow extension max ratio (large/merged pools).</summary>
    private const float FlowExtensionRatioMax = 3.0f;

    /// <summary>Volume (litres) at which flow extension reaches max ratio.</summary>
    private const double FlowVolumeMaxLitres = 2.0;

    /// <summary>Number of overlapping blobs used to create organic irregular edges.</summary>
    private const int BlobCount = 7;

    public IReadOnlyList<BloodPoolEffect> Pools => _pools;

    /// <summary>
    /// Initialises textures. Creates a circle texture if one is not supplied.
    /// </summary>
    public void Init(Texture2D? pixel)
    {
        _pixel = pixel;

        if (pixel?.GraphicsDevice is not null && _circleTexture is null)
        {
            const int size = 64;
            _circleTexture = new Texture2D(pixel.GraphicsDevice, size, size);
            var data = new Color[size * size];
            var center = (size - 1) / 2f;
            var radius = center;
            const float feather = 10f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - center;
                var dy = y - center;
                var dist = MathF.Sqrt(dx * dx + dy * dy);
                var alpha = Math.Clamp((int)((1f - Math.Clamp((dist - radius + feather) / feather, 0f, 1f)) * 255), 0, 255);
                data[y * size + x] = new Color(alpha, alpha, alpha, alpha);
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
    /// Updates pool sizes from the latest drain tick results, then merges overlapping pools.
    /// </summary>
    public void Update(IReadOnlyList<DrainTickResult> drainResults)
    {
        for (var i = 0; i < drainResults.Count; i++)
        {
            var result = drainResults[i];
            if (!_poolLookup.TryGetValue(result.LimbObjectId, out var pool))
                continue;

            pool.TotalDrainedLitres = result.TotalDrainedLitres;
            RecalcPoolGeometry(pool);

            if (result.RemainingRatio <= 0.0)
                pool.IsDrainComplete = true;
        }

        MergeOverlappingPools();
    }

    private static void RecalcPoolGeometry(BloodPoolEffect pool)
    {
        var sqrtDrained = (float)Math.Sqrt(Math.Max(pool.TotalDrainedLitres, 0.0));
        pool.CurrentRadiusTiles = Math.Min(sqrtDrained * RadiusPerSqrtLitre, pool.MaxRadiusTiles);

        var volumeT = (float)Math.Clamp(pool.TotalDrainedLitres / FlowVolumeMaxLitres, 0.0, 1.0);
        var flowRatio = FlowExtensionRatioMin + (FlowExtensionRatioMax - FlowExtensionRatioMin) * volumeT;
        pool.FlowExtensionTiles = pool.CurrentRadiusTiles * flowRatio;
    }

    private void MergeOverlappingPools()
    {
        for (var i = 0; i < _pools.Count; i++)
        {
            var a = _pools[i];
            if (a.CurrentRadiusTiles <= 0f) continue;

            for (var j = i + 1; j < _pools.Count; j++)
            {
                var b = _pools[j];
                if (b.CurrentRadiusTiles <= 0f) continue;
                if (a.DepthLevel != b.DepthLevel || a.DungeonIndex != b.DungeonIndex) continue;

                var dx = a.WorldX - b.WorldX;
                var dy = a.WorldY - b.WorldY;
                var dist = MathF.Sqrt(dx * dx + dy * dy);
                var sumRadii = a.CurrentRadiusTiles + b.CurrentRadiusTiles;

                if (dist >= sumRadii) continue;

                var (big, small) = a.TotalDrainedLitres >= b.TotalDrainedLitres ? (a, b) : (b, a);
                AbsorbPool(big, small);

                _poolLookup.Remove(small.LimbObjectId);
                _poolLookup[big.LimbObjectId] = big;

                _pools.RemoveAt(j);
                j--;

                if (big == b)
                {
                    _pools[i] = big;
                    a = big;
                }
            }
        }
    }

    private static void AbsorbPool(BloodPoolEffect target, BloodPoolEffect source)
    {
        var totalVol = target.TotalDrainedLitres + source.TotalDrainedLitres;
        var tw = totalVol > 0.0 ? target.TotalDrainedLitres / totalVol : 0.5;

        target.WorldX = (float)(target.WorldX * tw + source.WorldX * (1.0 - tw));
        target.WorldY = (float)(target.WorldY * tw + source.WorldY * (1.0 - tw));

        target.InitialBloodLitres += source.InitialBloodLitres;
        target.TotalDrainedLitres = totalVol;
        target.MaxRadiusTiles = (float)Math.Sqrt(Math.Max(target.InitialBloodLitres, 0.001)) * RadiusPerSqrtLitre;
        target.IsDrainComplete = target.IsDrainComplete && source.IsDrainComplete;

        RecalcPoolGeometry(target);
    }

    /// <summary>
    /// Draws all pools that match the current depth level and dungeon index.
    /// Call during the manual SpriteBatch floor pass, below creatures and placed objects.
    /// </summary>
    /// <returns><see langword="true"/> if anything was drawn (caller must resume <see cref="SpriteBatch"/> with <see cref="SamplerState.PointClamp"/>).</returns>
    public bool Draw(
        SpriteBatch sb,
        int depthLevel, int dungeonIndex,
        Func<float, float, Vector2> worldToScreen,
        float tileSize)
    {
        var tex = _circleTexture ?? _pixel;
        if (tex is null)
            return false;

        bool any = false;
        for (var i = 0; i < _pools.Count; i++)
        {
            var pool = _pools[i];
            if (pool.DepthLevel == depthLevel && pool.DungeonIndex == dungeonIndex && pool.CurrentRadiusTiles > 0f)
            { any = true; break; }
        }
        if (!any) return false;

        sb.End();
        sb.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.LinearClamp,
            DepthStencilState.None,
            RasterizerState.CullCounterClockwise);

        for (var i = 0; i < _pools.Count; i++)
        {
            var pool = _pools[i];
            if (pool.DepthLevel != depthLevel || pool.DungeonIndex != dungeonIndex)
                continue;

            if (pool.CurrentRadiusTiles <= 0f)
                continue;

            DrawPool(sb, tex, pool, worldToScreen, tileSize);
        }

        sb.End();
        sb.Begin(samplerState: SamplerState.PointClamp);
        return true;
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

        var fillRatio = pool.InitialBloodLitres > 0.0
            ? (float)Math.Clamp(pool.TotalDrainedLitres / pool.InitialBloodLitres, 0.0, 1.0)
            : 0f;

        var darkenFactor = 1.0f - fillRatio * 0.4f;

        var rng = new Random(pool.ShapeSeed);
        var radiusPx = pool.CurrentRadiusTiles * tileSize;
        var flowExtPx = pool.FlowExtensionTiles * tileSize;

        var center = worldToScreen(pool.WorldX, pool.WorldY);
        var perpX = -pool.FlowDirY;
        var perpY = pool.FlowDirX;
        var angle = MathF.Atan2(pool.FlowDirY, pool.FlowDirX);
        var origin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);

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

            var distFromCenter = MathF.Sqrt(offsetX * offsetX + offsetY * offsetY);
            var maxDist = MathF.Max(radiusPx + flowExtPx, 1f);
            var edgeFactor = Math.Clamp(distFromCenter / maxDist, 0f, 1f);
            var blobDarken = darkenFactor * (1.0f - edgeFactor * 0.2f);

            var colorVariance = rng.Next(-15, 5);
            var r = Math.Clamp((int)(baseR * blobDarken) + colorVariance, 0, 255);
            var g = Math.Clamp((int)(baseG * blobDarken) + colorVariance / 2, 0, 255);
            var bVal = Math.Clamp((int)(baseB * blobDarken) + colorVariance / 3, 0, 255);
            var color = new Color(r, g, bVal);

            var scaleX = blobRadiusX * 2f / tex.Width;
            var scaleY = blobRadiusY * 2f / tex.Height;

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
