using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Dungeon;

namespace RandomDungeonFighter.Desktop.Rendering.Sdf;

/// <summary>
/// Streaming/windowed GPU SDF renderer scaffold.
/// Generates a distance field only for the visible region + margin.
/// </summary>
public sealed class SdfRenderer : IDisposable
{
    private readonly GraphicsDevice _gd;
    private readonly SpriteBatch _sb;

    private readonly Effect _jfaStep;
    private readonly Effect _shade;

    private RenderTarget2D? _seedA;
    private RenderTarget2D? _seedB;

    private readonly Texture2D _whitePx;

    private int _rtW;
    private int _rtH;

    private Point _windowTileOrigin;
    private bool _dirty = true;

    public int PixelsPerTile { get; }
    public int MarginTiles { get; }
    public int MaxSdfSizePx { get; }
    public int RefreshTileStep { get; }

    public SdfRenderer(
        GraphicsDevice gd,
        SpriteBatch sb,
        Effect jfaStep,
        Effect shade,
        int pixelsPerTile = 4,
        int marginTiles = 32,
        int maxSdfSizePx = 2048,
        int refreshTileStep = 8)
    {
        _gd = gd;
        _sb = sb;
        _jfaStep = jfaStep;
        _shade = shade;

        _whitePx = new Texture2D(_gd, 1, 1, false, SurfaceFormat.Color);
        _whitePx.SetData(new[] { Color.White });

        PixelsPerTile = pixelsPerTile;
        MarginTiles = marginTiles;
        MaxSdfSizePx = maxSdfSizePx;
        RefreshTileStep = refreshTileStep;

    }

    public void Dispose()
    {
        _seedA?.Dispose();
        _seedB?.Dispose();
        _maskTex?.Dispose();
        _whitePx.Dispose();
    }

    public void MarkDirty() => _dirty = true;

    public void SetCamera(Vector2 cameraPx, Viewport vp, DungeonWorld world, float tileSizePx)
    {
        // Camera is top-left in pixels. Convert to tile-space.
        var viewTilesX = (int)MathF.Ceiling(vp.Width / tileSizePx);
        var viewTilesY = (int)MathF.Ceiling(vp.Height / tileSizePx);

        var winTilesX = viewTilesX + (MarginTiles * 2);
        var winTilesY = viewTilesY + (MarginTiles * 2);

        // Keep window size reasonable.
        var maxTilesX = Math.Max(1, MaxSdfSizePx / PixelsPerTile);
        var maxTilesY = Math.Max(1, MaxSdfSizePx / PixelsPerTile);

        winTilesX = Math.Min(winTilesX, maxTilesX);
        winTilesY = Math.Min(winTilesY, maxTilesY);

        // Center window around camera center.
        var camCenterPx = cameraPx + new Vector2(vp.Width * 0.5f, vp.Height * 0.5f);
        var centerTileX = (int)MathF.Floor(camCenterPx.X / tileSizePx);
        var centerTileY = (int)MathF.Floor(camCenterPx.Y / tileSizePx);

        var originX = centerTileX - (winTilesX / 2);
        var originY = centerTileY - (winTilesY / 2);

        originX = Math.Clamp(originX, 0, Math.Max(0, world.Map.Width - winTilesX));
        originY = Math.Clamp(originY, 0, Math.Max(0, world.Map.Height - winTilesY));

        // Snap origin to reduce updates.
        originX = (originX / RefreshTileStep) * RefreshTileStep;
        originY = (originY / RefreshTileStep) * RefreshTileStep;

        var newOrigin = new Point(originX, originY);
        if (newOrigin != _windowTileOrigin)
        {
            _windowTileOrigin = newOrigin;
            _dirty = true;
        }

        EnsureTargets(winTilesX * PixelsPerTile, winTilesY * PixelsPerTile);
    }

    private void EnsureTargets(int w, int h)
    {
        if (_seedA is not null && _seedB is not null && _rtW == w && _rtH == h)
            return;

        _seedA?.Dispose();
        _seedB?.Dispose();

        _rtW = w;
        _rtH = h;

        // Storing seed UV in RG and validity in A. RGBA8 is ok to start; can optimize later.
        _seedA = new RenderTarget2D(_gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
        _seedB = new RenderTarget2D(_gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);

        EnsureMaskTextureSize(w, h);

        _dirty = true;
    }

    private Texture2D? _maskTex;

    public bool DebugDrawMask { get; set; }

    public int DebugShadeMode { get; set; }

    public bool DebugDumpEffectParams { get; set; }

    public string DebugText { get; private set; } = string.Empty;

    private void EnsureMaskTextureSize(int w, int h)
    {
        if (_maskTex is not null && _maskTex.Width == w && _maskTex.Height == h)
            return;

        _maskTex?.Dispose();
        _maskTex = new Texture2D(_gd, w, h, false, SurfaceFormat.Color);
    }

    public void Draw(DungeonWorld world, Viewport vp, Vector2 cameraPx, float tileSizePx)
    {
        if (_seedA is null || _seedB is null)
            return;

        if (_maskTex is null)
            return;

        // Update mask + seed if needed.
        if (_dirty)
        {
            BuildMask(world);
            InitSeedsFromMask();
            RunJfa();
            _dirty = false;
        }

        // Shade to backbuffer.
        var texelSize = new Vector2(1f / _rtW, 1f / _rtH);

        _shade.Parameters["TexelSize"]?.SetValue(texelSize);
        _shade.Parameters["PixelsPerTile"]?.SetValue((float)PixelsPerTile);
        _shade.Parameters["FloorColor"]?.SetValue(new Vector4(0.07f, 0.07f, 0.09f, 1f));
        _shade.Parameters["WallColor"]?.SetValue(new Vector4(0.18f, 0.18f, 0.22f, 1f));
        _shade.Parameters["EdgePx"]?.SetValue(2.0f);
        _shade.Parameters["DebugMode"]?.SetValue((float)DebugShadeMode);

        if (DebugDumpEffectParams && string.IsNullOrWhiteSpace(DebugText))
            DebugText = BuildEffectDebugText();

        if (DebugDrawMask)
        {
            _sb.Begin(samplerState: SamplerState.PointClamp);
            var windowWorldPxDbg = new Vector2(_windowTileOrigin.X * tileSizePx, _windowTileOrigin.Y * tileSizePx);
            var destMask = new Rectangle(
                (int)(-cameraPx.X + windowWorldPxDbg.X),
                (int)(-cameraPx.Y + windowWorldPxDbg.Y),
                (int)(_rtW * (tileSizePx / PixelsPerTile)),
                (int)(_rtH * (tileSizePx / PixelsPerTile)));
            _sb.Draw(_maskTex, destMask, Color.White);
            _sb.End();
            return;
        }

        // If shader debug mode is active but we still see nothing, draw the mask once without any effect
        // so we can verify this code path is reached and the destination rect is on-screen.
        if (DebugShadeMode < 0)
        {
            _sb.Begin(samplerState: SamplerState.PointClamp);
            var windowWorldPxNoFx = new Vector2(_windowTileOrigin.X * tileSizePx, _windowTileOrigin.Y * tileSizePx);
            var destNoFx = new Rectangle(
                (int)(-cameraPx.X + windowWorldPxNoFx.X),
                (int)(-cameraPx.Y + windowWorldPxNoFx.Y),
                (int)(_rtW * (tileSizePx / PixelsPerTile)),
                (int)(_rtH * (tileSizePx / PixelsPerTile)));
            _sb.Draw(_maskTex, destNoFx, Color.Red);
            _sb.End();
        }

        // Bind textures using the compiled effect parameter names.
        // (See on-screen dump: TextureSampler/SeedSampler are Texture2D parameters.)
        _shade.Parameters["TextureSampler"]?.SetValue(_maskTex);
        _shade.Parameters["SeedSampler"]?.SetValue(_seedA);

        // Some MonoGame effect builds (esp. level_9_1 profiles) can still end up sampling from
        // fixed texture slots even when Texture2D parameters are present. Bind both as a fallback
        // so shader debug modes can prove whether sampling works at all.
        _gd.Textures[0] = _maskTex;
        _gd.Textures[1] = _seedA;

        _sb.Begin(effect: _shade, samplerState: SamplerState.PointClamp);

        // Map screen pixels to SDF window UV via spritebatch texcoords.
        // We draw the SDF window in world-space and let the existing camera decide what portion is visible.
        var windowWorldPx = new Vector2(_windowTileOrigin.X * tileSizePx, _windowTileOrigin.Y * tileSizePx);
        var dest = new Rectangle(
            (int)(-cameraPx.X + windowWorldPx.X),
            (int)(-cameraPx.Y + windowWorldPx.Y),
            (int)(_rtW * (tileSizePx / PixelsPerTile)),
            (int)(_rtH * (tileSizePx / PixelsPerTile)));

        // Input texture is a dummy; the effect samples via the bound Texture2D parameters above.
        _sb.Draw(_whitePx, dest, Color.White);
        _sb.End();

        // Extra sanity: if DebugShadeMode is our special value, also draw a 1:1 screen-space marker.
        // This helps distinguish 'effect not applied' from 'world-space dest not visible'.
        if (DebugShadeMode >= 99)
        {
            _sb.Begin(effect: _shade, samplerState: SamplerState.PointClamp);
            _sb.Draw(_whitePx, new Rectangle(20, 140, 64, 64), Color.White);
            _sb.End();
        }
    }

    private void BuildMask(DungeonWorld world)
    {
        if (_seedA is null)
            return;

        var w = _rtW;
        var h = _rtH;

        EnsureMaskTextureSize(w, h);

        // Build a 4px-per-tile mask by replicating each tile to a PixelsPerTile x PixelsPerTile block.
        var data = new Color[w * h];

        var tilesW = w / PixelsPerTile;
        var tilesH = h / PixelsPerTile;

        for (var ty = 0; ty < tilesH; ty++)
        for (var tx = 0; tx < tilesW; tx++)
        {
            var mapX = _windowTileOrigin.X + tx;
            var mapY = _windowTileOrigin.Y + ty;
            var solid = world.Map.Sample(mapX, mapY) > 0;
            var c = solid ? Color.White : Color.Black;

            var px0 = tx * PixelsPerTile;
            var py0 = ty * PixelsPerTile;
            for (var oy = 0; oy < PixelsPerTile; oy++)
            for (var ox = 0; ox < PixelsPerTile; ox++)
            {
                data[(py0 + oy) * w + (px0 + ox)] = c;
            }
        }

        _maskTex!.SetData(data);
    }

    private void InitSeedsFromMask()
    {
        if (_seedA is null || _seedB is null || _maskTex is null)
            return;

        // CPU init seed texture: for boundary pixels we set seed=uv, else seed alpha=0 (no seed).
        // Boundary pixels: mask differs from any 4-neighbor.

        var w = _rtW;
        var h = _rtH;

        var mask = new Color[w * h];
        _maskTex.GetData(mask);

        var seeds = new Color[w * h];

        bool IsWall(int x, int y)
        {
            if ((uint)x >= (uint)w || (uint)y >= (uint)h) return false;
            return mask[y * w + x].R > 127;
        }

        for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
        {
            var m = IsWall(x, y);
            var b = (m != IsWall(x - 1, y)) || (m != IsWall(x + 1, y)) || (m != IsWall(x, y - 1)) || (m != IsWall(x, y + 1));
            if (!b)
            {
                seeds[y * w + x] = new Color(0, 0, 0, 0);
                continue;
            }

            // Pack uv into RG 0..255 (coarse). This is sufficient to start; can move to higher precision later.
            var u = x / (float)(w - 1);
            var v = y / (float)(h - 1);
            seeds[y * w + x] = new Color(u, v, 0f, 1f);
        }

        _seedA.SetData(seeds);
    }

    private void RunJfa()
    {
        if (_seedA is null || _seedB is null)
            return;

        var priorTargets = _gd.GetRenderTargets();

        // JFA step sizes: nextPow2 down to 1
        var maxDim = Math.Max(_rtW, _rtH);
        var step = 1;
        while (step < maxDim)
            step <<= 1;
        step >>= 1;

        var texelSize = new Vector2(1f / _rtW, 1f / _rtH);

        var from = _seedA;
        var to = _seedB;

        while (step >= 1)
        {
            _gd.SetRenderTarget(to);
            _gd.Clear(Color.Transparent);

            _jfaStep.Parameters["TexelSize"]?.SetValue(texelSize);
            _jfaStep.Parameters["Step"]?.SetValue((float)step);
            _jfaStep.Parameters["SeedSampler"]?.SetValue(from);

            _sb.Begin(effect: _jfaStep, samplerState: SamplerState.PointClamp);
            _sb.Draw(from, new Rectangle(0, 0, _rtW, _rtH), Color.White);
            _sb.End();

            _gd.SetRenderTarget(null);

            // swap
            (from, to) = (to, from);
            step >>= 1;
        }

        // Restore prior render targets (SpriteBatch/host could be using them).
        if (priorTargets is not null && priorTargets.Length > 0)
            _gd.SetRenderTargets(priorTargets);
        else
            _gd.SetRenderTarget(null);

        // Ensure _seedA is the final output
        if (!ReferenceEquals(from, _seedA))
        {
            (_seedA, _seedB) = (_seedB, _seedA);
        }
    }

    private string BuildEffectDebugText()
    {
        static string Dump(Effect fx)
        {
            var s = (string.IsNullOrWhiteSpace(fx.Name) ? "<effect>" : fx.Name) + ":";

            var maxParams = Math.Min(12, fx.Parameters.Count);
            for (var i = 0; i < maxParams; i++)
            {
                var p = fx.Parameters[i];
                s += "\n- " + p.Name + " (" + p.ParameterType + ")";
            }

            var maxTechs = Math.Min(4, fx.Techniques.Count);
            for (var i = 0; i < maxTechs; i++)
                s += "\ntech: " + fx.Techniques[i].Name;

            if (fx.Parameters.Count > maxParams)
                s += "\n...";
            return s;
        }

        return Dump(_shade) + "\n\n" + Dump(_jfaStep);
    }
}
