using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Renders all developer/debug overlays: collision circles, LOS rays, tile durability text,
/// structure hover outlines, structure info panels, tile legend, segment labels, and tile coords.
/// All methods early-return when their guard flag is false, so the scene can call them
/// unconditionally.
/// </summary>
internal sealed class DebugOverlayRenderer
{
    private readonly Texture2D _px;
    private readonly SpriteFont? _font;
    private readonly Func<float> _getTileSize;
    private readonly GameSessionController _sessionController;
    private readonly Func<SegmentWorld> _getWorld;
    private readonly MonsterService? _monsterService;
    private readonly MaterialColorLookup? _materialColors;

    // Delegate so the scene's GetDoorHingeScreen stays in the scene
    private readonly Func<DoorInstance, Vector2, long, long, Vector2> _getDoorHingeScreen;

    public DebugOverlayRenderer(
        Texture2D px,
        SpriteFont? font,
        Func<float> getTileSize,
        GameSessionController sessionController,
        Func<SegmentWorld> getWorld,
        MonsterService? monsterService,
        MaterialColorLookup? materialColors,
        Func<DoorInstance, Vector2, long, long, Vector2> getDoorHingeScreen)
    {
        _px = px;
        _font = font;
        _getTileSize = getTileSize;
        _sessionController = sessionController;
        _getWorld = getWorld;
        _monsterService = monsterService;
        _materialColors = materialColors;
        _getDoorHingeScreen = getDoorHingeScreen;
    }

    // -----------------------------------------------------------------------
    //  Collision circles
    // -----------------------------------------------------------------------

    public void DrawCollisionDebug(SpriteBatch sb, Vector2 origin, bool showCollisionDebug)
    {
        if (!showCollisionDebug) return;

        var tileSize = _getTileSize();
        var world = _getWorld();
        var digState = _sessionController.CurrentDigState;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var segOffsetX = seg.SegX * segSize;
        var segOffsetY = seg.SegY * segSize;

        sb.Begin(samplerState: SamplerState.PointClamp);

        // Player circle (green)
        var playerScreenX = origin.X + world.Player.X * tileSize;
        var playerScreenY = origin.Y + world.Player.Y * tileSize;
        var playerRadiusPx = world.Player.CollisionRadius * tileSize;
        sb.DrawCircle(new Vector2(playerScreenX, playerScreenY), playerRadiusPx,
            new Color(0, 255, 0, 120), thickness: 2f, resolution: 24);

        // Monsters & corpses
        if (_monsterService is not null && _sessionController.IsUndergroundMode)
        {
            var layout = digState?.DungeonLayout;
            if (layout is not null)
            {
                var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
                var depthLevel = layout.ResolveLevelIndex(playerAbsZ);

                foreach (var corpse in _monsterService.DeadMonsters)
                {
                    if (corpse.DepthLevel != depthLevel || !corpse.IsActive) continue;
                    var cx = origin.X + (corpse.X - segOffsetX) * tileSize;
                    var cy = origin.Y + (corpse.Y - segOffsetY) * tileSize;
                    sb.DrawCircle(new Vector2(cx, cy), corpse.CollisionRadius * tileSize,
                        new Color(180, 180, 180, 100), thickness: 2f, resolution: 20);
                }

                foreach (var monster in _monsterService.Monsters)
                {
                    if (monster.State != MonsterState.Alive || monster.DepthLevel != depthLevel) continue;
                    var mx = origin.X + (monster.X - segOffsetX) * tileSize;
                    var my = origin.Y + (monster.Y - segOffsetY) * tileSize;
                    sb.DrawCircle(new Vector2(mx, my), monster.CollisionRadius * tileSize,
                        new Color(255, 40, 40, 120), thickness: 2f, resolution: 24);
                }
            }
        }

        // Door panel rectangles (blue)
        if (digState is not null)
        {
            foreach (var door in digState.Doors.AllDoors)
            {
                if (door.State == DoorState.Destroyed) continue;

                var hingeScreen = _getDoorHingeScreen(door, origin, segOffsetX, segOffsetY);
                var rotation = DoorSwingCalculator.GetRenderRotationRadians(door);
                var doorWidthPx = door.Width * tileSize;
                var doorHeightPx = tileSize * 0.25f;

                var destRect = new Rectangle(
                    (int)hingeScreen.X, (int)hingeScreen.Y,
                    (int)doorWidthPx, (int)doorHeightPx);
                sb.Draw(_px, destRect, null, new Color(60, 120, 255, 90), rotation,
                    new Vector2(0f, 0.5f), SpriteEffects.None, 0f);

                var dirX = MathF.Cos(rotation);
                var dirY = MathF.Sin(rotation);
                SpriteBatchExt.DrawLine(sb,
                    hingeScreen,
                    new Vector2(hingeScreen.X + dirX * doorWidthPx, hingeScreen.Y + dirY * doorWidthPx),
                    new Color(60, 120, 255, 200), thickness: 2f);
            }
        }

        sb.End();
    }

    // -----------------------------------------------------------------------
    //  LOS rays
    // -----------------------------------------------------------------------

    /// <summary>
    /// Draws LOS debug rays from each alive monster to the player.
    /// Green = can see player, Red = LOS blocked. Toggled with Keys.D9.
    /// </summary>
    public void DrawLosDebug(SpriteBatch sb, Vector2 origin, bool showLosDebug)
    {
        if (!showLosDebug) return;
        if (_monsterService is null || !_sessionController.IsUndergroundMode) return;

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        var tileSize = _getTileSize();
        var world = _getWorld();
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var segOffsetX = seg.SegX * segSize;
        var segOffsetY = seg.SegY * segSize;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = digState.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? -1;

        var playerScreenX = origin.X + world.Player.X * tileSize;
        var playerScreenY = origin.Y + world.Player.Y * tileSize;
        var playerPos = new Vector2(playerScreenX, playerScreenY);

        Func<int, int, bool>? isCorpseBlocking = null;

        sb.Begin(samplerState: SamplerState.PointClamp);

        foreach (var monster in _monsterService.Monsters)
        {
            if (monster.State != MonsterState.Alive || monster.DepthLevel != depthLevel) continue;

            var mx = origin.X + (monster.X - segOffsetX) * tileSize;
            var my = origin.Y + (monster.Y - segOffsetY) * tileSize;
            var monsterPos = new Vector2(mx, my);

            var canSee = MonsterAI.CanSee(
                monster,
                (float)(segOffsetX + world.Player.X),
                (float)(segOffsetY + world.Player.Y),
                monster.VisionRange, monster.VisionArcDegrees,
                digState.Geometry, playerAbsZ,
                isCorpseBlocking, digState.Doors);

            var lineColor = canSee
                ? new Color(0, 255, 0, 100)
                : new Color(255, 0, 0, 60);

            SpriteBatchExt.DrawLine(sb, monsterPos, playerPos, lineColor, thickness: 1f);

            if (canSee)
                sb.DrawCircle(monsterPos, 4f, new Color(0, 255, 0, 180), thickness: 2f, resolution: 8);
        }

        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Tile durability labels
    // -----------------------------------------------------------------------

    public void DrawTileDurability(SpriteBatch sb, Vector2 origin, bool showCellDebug, int debugViewLayer)
    {
        if (_font is null || !showCellDebug) return;

        var tileSize = _getTileSize();
        var world = _getWorld();
        var tileLayer = _sessionController.Session.TileLayer;
        var map = world.Map;
        if (tileLayer.Tiles.Count == 0) return;

        var targetLayer = debugViewLayer >= 0 ? debugViewLayer : GetPlayerLayer();
        var isMapLayer = _sessionController.Session.IsMapLayer(targetLayer);

        const float debugScale = 0.9f;
        var lineHeight = _font.LineSpacing * debugScale;

        sb.Begin();
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            var isWall = true;
            if (isMapLayer && _sessionController.Session.GeneratedLayers[targetLayer])
            {
                var layerMap = _sessionController.Session.LevelMaps[targetLayer];
                if (layerMap is not null)
                    isWall = layerMap.Sample(x, y) > 0f;
            }

            var textColor = isMapLayer
                ? (isWall ? Color.Yellow : Color.LimeGreen)
                : Color.OrangeRed;

            var pos = new Vector2(origin.X + (x * tileSize) + 2, origin.Y + (y * tileSize) + 2);
            sb.DrawString(_font, $"L{targetLayer}", pos, textColor, 0f, Vector2.Zero, debugScale, SpriteEffects.None, 0f);

            if (tileLayer.TryGetTile(x, y, targetLayer, out var tile))
            {
                sb.DrawString(_font, $"{tile.Durability:0}",
                    new Vector2(pos.X, pos.Y + lineHeight), textColor,
                    0f, Vector2.Zero, debugScale, SpriteEffects.None, 0f);
            }
        }
        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Structure info panel + hover outline
    // -----------------------------------------------------------------------

    public void DrawStructureHoverOutline(SpriteBatch sb, Vector2 origin, DensityMap map, (int X, int Y)? hoverTile)
    {
        if (hoverTile is null) return;

        var tileSize = _getTileSize();
        var (hx, hy) = hoverTile.Value;
        var hoveredStructureId = map.SampleStructureId(hx, hy);
        if (hoveredStructureId < 0) return;

        const int border = 2;
        sb.Begin(samplerState: SamplerState.PointClamp);

        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            if (map.SampleStructureId(x, y) != hoveredStructureId) continue;

            var r = new Rectangle(
                (int)(origin.X + x * tileSize),
                (int)(origin.Y + y * tileSize),
                (int)tileSize,
                (int)tileSize);

            if (map.SampleStructureId(x, y - 1) != hoveredStructureId)
                sb.Draw(_px, new Rectangle(r.X, r.Y, r.Width, border), Color.Black);
            if (map.SampleStructureId(x, y + 1) != hoveredStructureId)
                sb.Draw(_px, new Rectangle(r.X, r.Bottom - border, r.Width, border), Color.Black);
            if (map.SampleStructureId(x - 1, y) != hoveredStructureId)
                sb.Draw(_px, new Rectangle(r.X, r.Y, border, r.Height), Color.Black);
            if (map.SampleStructureId(x + 1, y) != hoveredStructureId)
                sb.Draw(_px, new Rectangle(r.Right - border, r.Y, border, r.Height), Color.Black);
        }
        sb.End();
    }

    public void DrawStructureInfoPanel(SpriteBatch sb, DensityMap map, (int X, int Y)? hoverTile)
    {
        if (_font is null || hoverTile is null) return;

        var (hx, hy) = hoverTile.Value;
        var structureId = map.SampleStructureId(hx, hy);
        var digState = _sessionController.CurrentDigState;
        var tileType = (VoxelTileType)map.SampleType(hx, hy);

        if (tileType == VoxelTileType.OutsideSphere) return;

        var info = structureId >= 0 && digState is not null
            ? digState.GetStructureInfo(structureId)
            : null;

        const float textScale = 0.5f;
        const int padding = 6;
        const int panelX = 10;
        const int panelStartY = 70;

        var lines = new List<(string Text, Color Color)>();

        if (info is not null)
        {
            lines.Add(($"--- {info.Kind} ---", Color.Yellow));
            foreach (var (label, value) in info.Properties)
                lines.Add(($"{label}: {value}", Color.White));
        }

        lines.Add(("--- Tile ---", Color.Cyan));
        lines.Add(($"Type: {tileType}", Color.White));

        var tileColorName = tileType switch
        {
            VoxelTileType.Rock            => "Grey",
            VoxelTileType.Floor           => "Purple",
            VoxelTileType.Shaft           => "Red",
            VoxelTileType.Stairs          => "Stairs (image)",
            VoxelTileType.Room            => "Green",
            VoxelTileType.Corridor        => "Blue",
            VoxelTileType.Door            => "Doorway (Blue)",
            VoxelTileType.JunctionCross   => "Pink",
            VoxelTileType.JunctionT       => "Yellow",
            VoxelTileType.JunctionRight   => "Orange",
            VoxelTileType.JunctionLeft    => "Dark Blue",
            VoxelTileType.JunctionDeadEnd => "Dark Red",
            VoxelTileType.JunctionEntrance    => "White",
            VoxelTileType.JunctionStairs      => "Light Blue",
            VoxelTileType.JunctionRoomStairs  => "Light Blue",
            _                                 => "None",
        };
        lines.Add(($"Texture: {tileColorName}", Color.White));

        var world = _getWorld();
        var seg = world.Player.Position.Segment;
        var size = world.Map.Width;
        var absX = seg.SegX * size + hx;
        var absY = seg.SegY * size + hy;
        lines.Add(($"Location: ({absX}, {absY})", Color.White));
        lines.Add(($"Level: {_sessionController.UndergroundDepthLevel}", Color.White));

        var lineHeight = (int)(_font.MeasureString("A").Y * textScale) + 2;
        var panelHeight = padding * 2 + lines.Count * lineHeight;
        var maxTextWidth = 0f;
        foreach (var (text, _) in lines)
        {
            var w = _font.MeasureString(text).X * textScale;
            if (w > maxTextWidth) maxTextWidth = w;
        }
        var panelWidth = (int)(maxTextWidth + padding * 2);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(_px, new Rectangle(panelX, panelStartY, panelWidth, panelHeight), Color.Black * 0.7f);
        for (var i = 0; i < lines.Count; i++)
        {
            var (text, color) = lines[i];
            var pos = new Vector2(panelX + padding, panelStartY + padding + i * lineHeight);
            sb.DrawString(_font, text, pos + Vector2.One, Color.Black * 0.6f, 0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
            sb.DrawString(_font, text, pos, color, 0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
        }
        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Tile legend
    // -----------------------------------------------------------------------

    public void DrawTileLegend(SpriteBatch sb)
    {
        if (_font is null) return;

        var vp = Core.GraphicsDevice.Viewport;
        var entries = new (Color Color, string Label)[]
        {
            (new Color(80, 80, 80),    "Rock"),
            (new Color(128, 0, 200),   "Floor"),
            (new Color(220, 50, 50),   "Shaft"),
            (Color.White,              "Stairs"),
            (new Color(30, 160, 60),   "Room"),
            (new Color(100, 180, 220), "Corridor"),
            (new Color(160, 100, 40),  "Door"),
            (new Color(255, 105, 180), "Cross Junction"),
            (new Color(255, 220, 50),  "T-Junction"),
            (new Color(255, 140, 0),   "Right Turn"),
            (new Color(0, 0, 139),     "Left Turn"),
            (new Color(180, 30, 30),   "Dead End"),
            (new Color(200, 200, 255), "Stair Junction"),
        };

        const int swatchSize = 14;
        const int padding = 4;
        const float textScale = 0.5f;
        var lineHeight = swatchSize + padding;
        var totalHeight = entries.Length * lineHeight + padding;
        var startY = vp.Height - totalHeight - padding;
        var startX = padding;

        var maxTextWidth = 0f;
        foreach (var (_, label) in entries)
        {
            var tw = _font.MeasureString(label).X * textScale;
            if (tw > maxTextWidth) maxTextWidth = tw;
        }
        var panelWidth = (int)(swatchSize + padding * 3 + maxTextWidth);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(_px, new Rectangle(startX, startY, panelWidth, totalHeight), Color.Black * 0.6f);

        for (var i = 0; i < entries.Length; i++)
        {
            var (color, label) = entries[i];
            var y = startY + padding + i * lineHeight;

            sb.Draw(_px, new Rectangle(startX + padding, y, swatchSize, swatchSize), color);
            sb.Draw(_px, new Rectangle(startX + padding, y, swatchSize, 1), Color.Black);
            sb.Draw(_px, new Rectangle(startX + padding, y + swatchSize - 1, swatchSize, 1), Color.Black);
            sb.Draw(_px, new Rectangle(startX + padding, y, 1, swatchSize), Color.Black);
            sb.Draw(_px, new Rectangle(startX + padding + swatchSize - 1, y, 1, swatchSize), Color.Black);

            var textPos = new Vector2(
                startX + padding + swatchSize + padding,
                y + (swatchSize - _font.MeasureString(label).Y * textScale) * 0.5f);
            sb.DrawString(_font, label, textPos + Vector2.One, Color.Black * 0.7f, 0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
            sb.DrawString(_font, label, textPos, Color.White, 0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
        }
        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Segment labels + tile coords
    // -----------------------------------------------------------------------

    public void DrawSegmentLabels(SpriteBatch sb, Vector2 origin)
    {
        if (_font is null || _sessionController.Spatial is null) return;

        var tileSize = _getTileSize();
        var currentSeg = _getWorld().Player.Position.Segment;
        var size = _sessionController.Session.Config.SegmentSizeTiles;
        var segSizePx = size * tileSize;
        const float labelScale = 3f;

        sb.Begin(samplerState: SamplerState.PointClamp);

        for (var dy = -1; dy <= 1; dy++)
        for (var dx = -1; dx <= 1; dx++)
        {
            var segAddr = currentSeg.Offset(dx, dy, 0);
            var label = $"({segAddr.SegX}, {segAddr.SegY}, {segAddr.SegZ})";
            var textSize = _font.MeasureString(label) * labelScale;

            var centerX = origin.X + (dx * segSizePx) + (segSizePx * 0.5f);
            var centerY = origin.Y + (dy * segSizePx) + (segSizePx * 0.5f);
            var textPos = new Vector2(centerX - textSize.X * 0.5f, centerY - textSize.Y * 0.5f);

            sb.DrawString(_font, label, textPos + new Vector2(2, 2), Color.Black, 0f, Vector2.Zero, labelScale, SpriteEffects.None, 0f);
            sb.DrawString(_font, label, textPos, (dx == 0 && dy == 0) ? Color.Yellow : Color.White, 0f, Vector2.Zero, labelScale, SpriteEffects.None, 0f);
        }

        sb.End();
    }

    public void DrawTileCoordinates(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        if (_font is null) return;

        var tileSize = _getTileSize();
        var vp = Core.GraphicsDevice.Viewport;
        var surfaceTiles = _sessionController.SurfaceTileTypes;
        var surfaceMode = _sessionController.IsSurfaceMode;
        var scale = Math.Max(0.35f, tileSize / 200f);

        var startX = Math.Max(0, (int)((-origin.X) / tileSize));
        var startY = Math.Max(0, (int)((-origin.Y) / tileSize));
        var endX = Math.Min(map.Width, (int)((vp.Width - origin.X) / tileSize) + 1);
        var endY = Math.Min(map.Height, (int)((vp.Height - origin.Y) / tileSize) + 1);

        if (startX >= endX || startY >= endY) return;

        sb.Begin(samplerState: SamplerState.PointClamp);

        for (var y = startY; y < endY; y++)
        for (var x = startX; x < endX; x++)
        {
            if (map.Sample(x, y) > 0) continue;

            var pos = new Vector2(origin.X + (x * tileSize) + 2, origin.Y + (y * tileSize) + 2);

            string label;
            Color textColor;

            if (surfaceMode)
            {
                var tileLats = _sessionController.SurfaceTileLat;
                var tileLons = _sessionController.SurfaceTileLon;
                if (tileLats is not null && tileLons is not null
                    && y < tileLats.GetLength(0) && x < tileLats.GetLength(1))
                {
                    label = $"{tileLats[y, x]:F0},{tileLons[y, x]:F0} {(surfaceTiles is not null && surfaceTiles[y, x] == 1 ? "G" : "R")}";
                    textColor = surfaceTiles is not null && surfaceTiles[y, x] == 1 ? Color.LimeGreen : Color.LightGray;
                }
                else
                {
                    label = $"{x},{y}";
                    textColor = Color.LightGray;
                }
            }
            else
            {
                label = $"{x},{y}";
                textColor = Color.LightGray;
            }

            sb.DrawString(_font, label, pos + Vector2.One, Color.Black, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            sb.DrawString(_font, label, pos, textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Private helpers
    // -----------------------------------------------------------------------

    private int GetPlayerLayer() => _sessionController.PlayerLayer;
}
