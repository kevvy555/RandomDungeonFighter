using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Handles all space-mode and departure-transition rendering:
/// star fields, planet discs, planet labels, and the altitude-based
/// fade-in transition when the player ascends from a celestial body surface.
/// </summary>
internal sealed class SpaceRenderer
{
    private readonly Texture2D _px;
    private readonly Texture2D? _wallTex;
    private readonly SpriteFont? _font;
    private readonly GameSessionController _sessionController;
    private readonly SegmentWorld _world;
    private readonly float _tileSize;

    public SpaceRenderer(
        Texture2D px,
        Texture2D? wallTex,
        float tileSize,
        SpriteFont? font,
        GameSessionController sessionController,
        SegmentWorld world)
    {
        _px = px;
        _wallTex = wallTex;
        _tileSize = tileSize;
        _font = font;
        _sessionController = sessionController;
        _world = world;
    }

    // -----------------------------------------------------------------------
    //  Departure transition (surface → space)
    // -----------------------------------------------------------------------

    /// <summary>
    /// Fades in a star field and shrinking planet disc as the player ascends
    /// from a celestial body surface.
    /// </summary>
    public void DrawDepartureTransition(SpriteBatch sb)
    {
        var altitude = _sessionController.SurfaceAltitude;
        if (altitude <= 0)
            return;

        // Stars fade in over altitude 0 → 10
        var starOpacity = (float)Math.Clamp(altitude / 10.0, 0.0, 1.0);
        if (starOpacity > 0.01f)
            DrawTransitionStarField(sb, starOpacity);

        // Planet disc fades in over altitude 2 → 8, then stays visible while shrinking
        var discOpacity = (float)Math.Clamp((altitude - 2.0) / 6.0, 0.0, 1.0);
        if (discOpacity > 0.01f)
            DrawDeparturePlanetDisc(sb, discOpacity);
    }

    /// <summary>
    /// Draws a screen-fixed star field for the departure transition.
    /// Uses a hash offset so these stars don't overlap with the space-mode star field.
    /// </summary>
    private void DrawTransitionStarField(SpriteBatch sb, float opacity)
    {
        var vp = Core.GraphicsDevice.Viewport;
        var tilesX = (int)(vp.Width / _tileSize) + 2;
        var tilesY = (int)(vp.Height / _tileSize) + 2;

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var ty = 0; ty < tilesY; ty++)
        for (var tx = 0; tx < tilesX; tx++)
        {
            // Offset by 10000 to avoid hash collision with the space star field
            var h = HashStarPosition(tx + 10000, ty + 10000);
            if (h % 13 != 0)
                continue;

            var brightness = (0.3f + (h % 100) / 143f) * opacity;
            var starSize = 1 + (h % 3);
            var offsetX = (h % 7) * (_tileSize / 7f);
            var offsetY = ((h / 7) % 7) * (_tileSize / 7f);

            sb.Draw(_px, new Rectangle(
                (int)(tx * _tileSize + offsetX),
                (int)(ty * _tileSize + offsetY),
                starSize, starSize), Color.White * brightness);
        }
        sb.End();
    }

    /// <summary>
    /// Draws a planet disc at screen centre that shrinks with altitude using perspective.
    /// At low altitude the disc fills most of the viewport; as the player rises it shrinks
    /// to match the size it would appear at in the space view.
    /// </summary>
    private void DrawDeparturePlanetDisc(SpriteBatch sb, float opacity)
    {
        var sphere = _sessionController.FindSphereShape();
        if (sphere is null)
            return;

        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / segSize;

        // Full planet radius in pixels (as if seen from surface distance = 0)
        var fullRadiusPx = (float)(sphere.Radius * segSize * _tileSize);

        // Player distance from sphere centre in world units
        var playerDist = sphere.Radius + (_sessionController.SurfaceAltitude * tileUnit);
        if (playerDist < 0.001)
            return;

        // Perspective: apparent radius shrinks as player moves away
        var discPixelRadius = (float)(fullRadiusPx * sphere.Radius / playerDist);

        var vp = Core.GraphicsDevice.Viewport;
        var centerX = vp.Width * 0.5f;
        var centerY = vp.Height * 0.5f;

        // Determine the visible tile range around the disc, clamped to viewport
        var discLeft = centerX - discPixelRadius;
        var discTop = centerY - discPixelRadius;
        var discRight = centerX + discPixelRadius;
        var discBottom = centerY + discPixelRadius;

        var startTx = Math.Max(0, (int)MathF.Floor(discLeft / _tileSize));
        var startTy = Math.Max(0, (int)MathF.Floor(discTop / _tileSize));
        var endTx = Math.Min((int)(vp.Width / _tileSize) + 1, (int)MathF.Ceiling(discRight / _tileSize));
        var endTy = Math.Min((int)(vp.Height / _tileSize) + 1, (int)MathF.Ceiling(discBottom / _tileSize));

        if (startTx >= endTx || startTy >= endTy)
            return;

        // Pick the planet colour
        var nearest = _sessionController.FindNearestSphere();
        var baseColor = nearest is not null ? GetPlanetColor(nearest.Value.Region.Name) : new Color(100, 80, 60);
        var color = baseColor * opacity;
        var tex = _wallTex ?? _px;
        var radiusSq = discPixelRadius * discPixelRadius;

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var ty = startTy; ty <= endTy; ty++)
        for (var tx = startTx; tx <= endTx; tx++)
        {
            var tileCenterX = tx * _tileSize + _tileSize * 0.5f;
            var tileCenterY = ty * _tileSize + _tileSize * 0.5f;
            var dx = tileCenterX - centerX;
            var dy = tileCenterY - centerY;

            if (dx * dx + dy * dy > radiusSq)
                continue;

            sb.Draw(tex!, new Rectangle(
                (int)(tx * _tileSize),
                (int)(ty * _tileSize),
                (int)_tileSize,
                (int)_tileSize), color);
        }
        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Space mode rendering
    // -----------------------------------------------------------------------

    /// <summary>
    /// Renders the space view: black background with star dots, planet discs, and labels.
    /// Pass <paramref name="drawPlayer"/> to render the player sprite; may be null to skip.
    /// </summary>
    public void DrawSpaceView(SpriteBatch sb, Vector2 origin, Action<SpriteBatch, Vector2>? drawPlayer)
    {
        DrawStarField(sb, origin);
        DrawSpacePlanets(sb, origin);

        if (drawPlayer is not null)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            drawPlayer(sb, origin);
            sb.End();
        }

        DrawPlanetLabels(sb, origin);
    }

    /// <summary>
    /// Draws a deterministic star field. Each tile has a hash-based chance of containing a star dot.
    /// </summary>
    private void DrawStarField(SpriteBatch sb, Vector2 origin)
    {
        var vp = Core.GraphicsDevice.Viewport;
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;

        var startTileX = (int)MathF.Floor(-origin.X / _tileSize) - 1;
        var startTileY = (int)MathF.Floor(-origin.Y / _tileSize) - 1;
        var endTileX = startTileX + (int)(vp.Width / _tileSize) + 3;
        var endTileY = startTileY + (int)(vp.Height / _tileSize) + 3;

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var ty = startTileY; ty < endTileY; ty++)
        for (var tx = startTileX; tx < endTileX; tx++)
        {
            var absX = seg.SegX * segSize + tx;
            var absY = seg.SegY * segSize + ty;
            var h = HashStarPosition(absX, absY);
            if (h % 13 != 0) continue;

            var brightness = 0.3f + (h % 100) / 143f;
            var starSize = 1 + (h % 3);
            var offsetX = (h % 7) * (_tileSize / 7f);
            var offsetY = ((h / 7) % 7) * (_tileSize / 7f);

            sb.Draw(_px, new Rectangle(
                (int)(origin.X + tx * _tileSize + offsetX),
                (int)(origin.Y + ty * _tileSize + offsetY),
                starSize, starSize), Color.White * brightness);
        }
        sb.End();
    }

    /// <summary>
    /// Draws planet discs as filled circles of tiles using the wall texture.
    /// Full 3D distance is used for perspective — planets shrink continuously
    /// as the player moves away in any direction.
    /// </summary>
    private void DrawSpacePlanets(SpriteBatch sb, Vector2 origin)
    {
        if (_sessionController.Spatial is null) return;

        var spheres = _sessionController.Spatial.FindAllSphereRegions();
        if (spheres.Count == 0) return;

        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerSeg = _world.Player.Position.Segment;
        var (playerAbsX, playerAbsY, playerAbsZ) = _sessionController.GetPlayerAbsolutePosition();
        var vp = Core.GraphicsDevice.Viewport;

        var visMinX = (int)((-origin.X) / _tileSize) - 1;
        var visMinY = (int)((-origin.Y) / _tileSize) - 1;
        var visMaxX = visMinX + (int)(vp.Width / _tileSize) + 3;
        var visMaxY = visMinY + (int)(vp.Height / _tileSize) + 3;

        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (var (region, sphere) in spheres)
        {
            var sCenterTileX = (float)((sphere.CenterX - playerSeg.SegX) * segSize);
            var sCenterTileY = (float)((sphere.CenterY - playerSeg.SegY) * segSize);

            // 3D perspective: scale apparent radius based on full distance to the planet
            var pdx = sphere.CenterX - playerAbsX;
            var pdy = sphere.CenterY - playerAbsY;
            var pdz = sphere.CenterZ - playerAbsZ;
            var dist3d = (float)Math.Sqrt(pdx * pdx + pdy * pdy + pdz * pdz);
            const float perspectiveScale = 3.0f;
            var distScale = (float)Math.Clamp(perspectiveScale / (perspectiveScale + dist3d), 0.005, 1.0);
            var sRadiusTiles = (float)(sphere.Radius * segSize) * distScale;
            var radiusSq = sRadiusTiles * sRadiusTiles;

            // Skip planets that are too small to see (less than ~1 pixel)
            if (sRadiusTiles * _tileSize < 0.5f) continue;

            var startX = Math.Max((int)MathF.Floor(sCenterTileX - sRadiusTiles), visMinX);
            var startY = Math.Max((int)MathF.Floor(sCenterTileY - sRadiusTiles), visMinY);
            var endX = Math.Min((int)MathF.Ceiling(sCenterTileX + sRadiusTiles), visMaxX);
            var endY = Math.Min((int)MathF.Ceiling(sCenterTileY + sRadiusTiles), visMaxY);

            if (startX > endX || startY > endY) continue;

            // Dim planets that are far away
            var depthBrightness = Math.Max(0.3f, distScale);
            var baseColor = GetPlanetColor(region.Name);
            var color = new Color(
                (int)(baseColor.R * depthBrightness),
                (int)(baseColor.G * depthBrightness),
                (int)(baseColor.B * depthBrightness));
            var tex = _wallTex ?? _px;

            for (var ty = startY; ty <= endY; ty++)
            for (var tx = startX; tx <= endX; tx++)
            {
                var dx = tx + 0.5f - sCenterTileX;
                var dy = ty + 0.5f - sCenterTileY;
                if (dx * dx + dy * dy > radiusSq) continue;

                sb.Draw(tex!, new Rectangle(
                    (int)(origin.X + tx * _tileSize),
                    (int)(origin.Y + ty * _tileSize),
                    (int)_tileSize,
                    (int)_tileSize), color);
            }
        }
        sb.End();
    }

    /// <summary>
    /// Draws planet name labels at their centres, or directional indicators at screen edges
    /// for off-screen planets.
    /// </summary>
    private void DrawPlanetLabels(SpriteBatch sb, Vector2 origin)
    {
        if (_font is null || _sessionController.Spatial is null) return;

        var spheres = _sessionController.Spatial.FindAllSphereRegions();
        if (spheres.Count == 0) return;

        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerSeg = _world.Player.Position.Segment;
        var vp = Core.GraphicsDevice.Viewport;
        var viewCenter = new Vector2(vp.Width * 0.5f, vp.Height * 0.5f);
        var (px, py, pz) = _sessionController.GetPlayerAbsolutePosition();

        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (var (region, sphere) in spheres)
        {
            var screenX = origin.X + (float)((sphere.CenterX - playerSeg.SegX) * segSize) * _tileSize;
            var screenY = origin.Y + (float)((sphere.CenterY - playerSeg.SegY) * segSize) * _tileSize;

            var ddx = sphere.CenterX - px;
            var ddy = sphere.CenterY - py;
            var ddz = sphere.CenterZ - pz;
            var dist = Math.Sqrt(ddx * ddx + ddy * ddy + ddz * ddz);
            var zArrow = ddz > 0.5 ? " [UP]" : ddz < -0.5 ? " [DN]" : "";
            var fullLabel = $"{region.Name} ({dist:F1}){zArrow}";

            if (screenX >= 0 && screenX < vp.Width && screenY >= 0 && screenY < vp.Height)
            {
                var textSize = _font.MeasureString(fullLabel);
                var pos = new Vector2(screenX - textSize.X * 0.5f, screenY - textSize.Y * 0.5f);
                sb.DrawString(_font, fullLabel, pos + Vector2.One, Color.Black);
                sb.DrawString(_font, fullLabel, pos, Color.White);
            }
            else
            {
                var dir = new Vector2(screenX - viewCenter.X, screenY - viewCenter.Y);
                if (dir.LengthSquared() < 1f) continue;
                dir = Vector2.Normalize(dir);

                var edgeX = Math.Clamp(viewCenter.X + dir.X * (vp.Width * 0.45f), 40, vp.Width - 40);
                var edgeY = Math.Clamp(viewCenter.Y + dir.Y * (vp.Height * 0.45f), 20, vp.Height - 20);

                var pos = new Vector2(edgeX, edgeY);
                sb.DrawString(_font, fullLabel, pos + Vector2.One, Color.Black);
                sb.DrawString(_font, fullLabel, pos, Color.Yellow);

                var arrowPos = pos - dir * 15f;
                sb.Draw(_px, new Rectangle((int)arrowPos.X - 3, (int)arrowPos.Y - 3, 6, 6), Color.Yellow);
            }
        }
        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Helpers
    // -----------------------------------------------------------------------

    private static Color GetPlanetColor(string name)
    {
        var hash = name.GetHashCode();
        return new Color(
            80 + Math.Abs(hash % 176),
            80 + Math.Abs((hash >> 8) % 176),
            80 + Math.Abs((hash >> 16) % 176));
    }

    private static int HashStarPosition(long x, long y)
    {
        unchecked
        {
            var h = (int)(x * 374761393L + y * 668265263L + 17);
            h = (h ^ (h >> 13)) * 1103515245;
            h ^= h >> 16;
            return h & 0x7FFFFFFF;
        }
    }
}
