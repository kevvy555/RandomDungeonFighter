using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Handles all underground-tile, depth-layer, player-sprite, and monster rendering
/// for the dungeon game scene. Extracted from DungeonGameScene to keep rendering
/// logic separate from scene lifecycle and input handling.
/// </summary>
internal sealed class DungeonTileRenderer
{
    // ── Services / read-only dependencies ───────────────────────────────────
    private readonly GameSessionController _sessionController;
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore? _definitionStore;
    private readonly MonsterService? _monsterService;
    private readonly Func<SegmentWorld> _getWorld;
    private readonly MultiplayerManager _multiplayer;

    // ── Texture references (assigned via SetTextures) ────────────────────────
    private Texture2D? _px;
    private Texture2D? _wallTex;
    private Texture2D? _floorTex;
    private Texture2D? _stairsTex;
    private SpriteFont? _font;
    private Texture2D? _playerTex;

    // ── Arrays/complex texture state ─────────────────────────────────────────
    private readonly Texture2D?[] _brokenRockStages;
    private readonly Texture2D?[] _tileVariants;
    private readonly MaterialColorLookup? _materialColors;
    private DungeonTileTextureManager? _dungeonTextures;

    /// <summary>Optional blood pool manager for severed limb drain visuals.</summary>
    public BloodPoolManager? BloodPoolManager { get; set; }

    /// <summary>Wound drip emitters; drawn manually in <see cref="DrawMonsters"/> under the player.</summary>
    public CreatureDripManager? CreatureDripManager { get; set; }

    /// <summary>Screen-aligned camera for creature bleed particles (identity-style transform).</summary>
    public Camera? CreatureBleedScreenCamera { get; set; }

    private MonsterRenderer? _monsterRenderer;
    private CharacterBodyRenderer? _bodyRenderer;
    private CreatureLimbRenderer? _limbRenderer;
    private bool _playerBodyLayoutApplied;

    /// <summary>
    /// Optional receiver that is notified of the body offset computed by the leg
    /// foreshortening strategy each frame. Allows Core game logic to mirror the
    /// visual shift in hitboxes and interaction volumes.
    /// </summary>
    public IBodyOffsetReceiver? BodyOffsetReceiver { get; set; }

    /// <summary>
    /// Set of body part types to hide completely (debug panel).
    /// </summary>
    public HashSet<BodyPartType>? HiddenPartTypes { get; set; }

    // ── Per-frame flags ──────────────────────────────────────────────────────
    private readonly Func<float> _getTileSize;
    private readonly Func<bool> _getUseGameGraphics;
    /// <summary>Master visual scale for all creatures (player + monsters); not used for physics.</summary>
    private readonly Func<float> _getCreatureSpriteScale;
    private readonly Func<bool> _getShowBlood;
    private readonly Func<bool> _getShowCombatDebug;
    private readonly Func<bool> _getShowFloor;
    private readonly Func<bool> _getShowExteriorWalls;
    private readonly Func<bool> _getShowCorpses;
    private readonly Func<bool> _getIsCreatureDebugMode;

    // ── Pickup handler reference (for DrawDroppedWeapons inside DrawMonsters) ─
    private readonly ItemPickupHandler? _pickupHandler;
    private readonly Func<string, Texture2D?> _tryLoadTexture;

    // ── Swing animation (shared with MiningSwingHandler) ─────────────────────
    private readonly SwingAnimState _swingAnim;

    // ── Mutable weapon render cache ───────────────────────────────────────────
    private ItemRenderer? _itemRenderer;
    private RenderTarget2D? _weaponDisplayTex;
    private EntityId? _weaponDisplayCacheId;
    private int _weaponDisplayPartCount;
    private float _weaponDisplayScale = 1f;
    private EntityId? _weaponScaleLockedId;

    // ── Smoothed corpse scale ─────────────────────────────────────────────────
    private float _smoothCorpseScale = 1f;

    // ── Erosion effect cache for damaged rock tiles ───────────────────────────
    private readonly Dictionary<Texture2D, Color[]> _erosionSourcePixels = [];
    private readonly Dictionary<(long X, long Y, long Z, int SizePx), ErosionCompositeCacheEntry> _erosionCache = [];

    private sealed class ErosionCompositeCacheEntry
    {
        public required int Revision { get; init; }
        public required string MaterialKey { get; init; }
        public required Texture2D CompositeTexture { get; init; }
    }

    public DungeonTileRenderer(
        GameSessionController sessionController,
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        MonsterService? monsterService,
        Func<SegmentWorld> getWorld,
        MultiplayerManager multiplayer,
        Texture2D?[] brokenRockStages,
        Texture2D?[] tileVariants,
        MaterialColorLookup? materialColors,
        SwingAnimState swingAnim,
        ItemPickupHandler? pickupHandler,
        Func<string, Texture2D?> tryLoadTexture,
        Func<float> getTileSize,
        Func<bool> getUseGameGraphics,
        Func<float> getCreatureSpriteScale,
        Func<bool> getShowBlood,
        Func<bool> getShowCombatDebug,
        Func<bool> getShowFloor,
        Func<bool> getShowExteriorWalls,
        Func<bool>? getShowCorpses = null,
        Func<bool>? getIsCreatureDebugMode = null)
    {
        _sessionController = sessionController;
        _characterService = characterService;
        _definitionStore = definitionStore;
        _monsterService = monsterService;
        _getWorld = getWorld;
        _multiplayer = multiplayer;
        _brokenRockStages = brokenRockStages;
        _tileVariants = tileVariants;
        _materialColors = materialColors;
        _swingAnim = swingAnim;
        _pickupHandler = pickupHandler;
        _tryLoadTexture = tryLoadTexture;
        _getTileSize = getTileSize;
        _getUseGameGraphics = getUseGameGraphics;
        _getCreatureSpriteScale = getCreatureSpriteScale;
        _getShowBlood = getShowBlood;
        _getShowCombatDebug = getShowCombatDebug;
        _getShowFloor = getShowFloor;
        _getShowExteriorWalls = getShowExteriorWalls;
        _getShowCorpses = getShowCorpses ?? (() => true);
        _getIsCreatureDebugMode = getIsCreatureDebugMode ?? (() => false);
    }

    // ── Texture injection (called from EnsureLoadedContent) ──────────────────

    public void SetTextures(
        Texture2D? px, Texture2D? wallTex, Texture2D? floorTex,
        Texture2D? stairsTex, SpriteFont? font, Texture2D? playerTex,
        DungeonTileTextureManager? dungeonTextures,
        MonsterRenderer? monsterRenderer,
        CharacterBodyRenderer? bodyRenderer,
        CreatureLimbRenderer? limbRenderer = null)
    {
        _px = px;
        _wallTex = wallTex;
        _floorTex = floorTex;
        _stairsTex = stairsTex;
        _font = font;
        _playerTex = playerTex;
        _dungeonTextures = dungeonTextures;
        _monsterRenderer = monsterRenderer;
        _bodyRenderer = bodyRenderer;
        _limbRenderer = limbRenderer;

        // Wire up ground-contact provider so the leg strategy can determine
        // whether bilateral leg pitch should shift the whole body.
        if (_limbRenderer is not null)
            _limbRenderer.GroundContactProvider = new SimpleGroundContactProvider(
                () => _sessionController.IsJumping);

        // Apply data-driven body layout from character's body parts
        if (_bodyRenderer is not null && !_playerBodyLayoutApplied)
        {
            var character = _characterService.GetCurrentCharacter();
            if (character is not null && character.BodyParts.Count > 0)
            {
                _bodyRenderer.SetBodyLayout(character.BodyParts);
                _playerBodyLayoutApplied = true;
            }
        }
    }

    // ── Public entry points ──────────────────────────────────────────────────

    /// <summary>
    /// Renders 3 transparent depth layers below the current Z slice (sphere curvature effect).
    /// </summary>
    public void DrawSphereDepthLayers(SpriteBatch sb, Vector2 origin)
    {
        var sphere = _sessionController.FindSphereShape();
        var zSlice = _sessionController.ZSlice;
        if (sphere is null || double.IsNaN(zSlice) || _wallTex is null)
            return;

        var segAddr = _getWorld().Player.Position.Segment;
        var size = _sessionController.Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / size;
        var radiusSq = sphere.Radius * sphere.Radius;

        var dzCurrent = zSlice - sphere.CenterZ;
        var currentXYRadiusSq = radiusSq - (dzCurrent * dzCurrent);
        if (currentXYRadiusSq < 0)
            return;

        var depthStep = zSlice >= sphere.CenterZ ? -tileUnit : tileUnit;

        const int depthLayers = 3;
        ReadOnlySpan<float> opacities = [0.6f, 0.35f, 0.15f];

        Span<double> ringInner = stackalloc double[depthLayers];
        Span<double> ringOuter = stackalloc double[depthLayers];
        var prevBound = currentXYRadiusSq;
        var anyRings = false;

        for (var i = 0; i < depthLayers; i++)
        {
            var depthZ = zSlice + ((i + 1) * depthStep);
            var dz = depthZ - sphere.CenterZ;
            var xyRSq = radiusSq - (dz * dz);

            ringInner[i] = prevBound;
            ringOuter[i] = xyRSq > prevBound ? xyRSq : prevBound;

            if (ringOuter[i] > ringInner[i])
                anyRings = true;

            prevBound = ringOuter[i];
        }

        if (!anyRings)
            return;

        var tileSize = _getTileSize();
        sb.Begin(samplerState: SamplerState.PointClamp);

        for (var layer = depthLayers - 1; layer >= 0; layer--)
        {
            if (ringOuter[layer] <= ringInner[layer])
                continue;

            var tint = Color.White * opacities[layer];

            DrawDepthRing(sb, origin, segAddr, size, tileUnit, sphere,
                ringInner[layer], ringOuter[layer], tint, 0, 0, tileSize);

            if (_sessionController.Spatial is not null)
            {
                for (var ndy = -1; ndy <= 1; ndy++)
                for (var ndx = -1; ndx <= 1; ndx++)
                {
                    if (ndx == 0 && ndy == 0) continue;
                    var nAddr = segAddr.Offset(ndx, ndy, 0);
                    var nSeg = _sessionController.Spatial.TryGetSegment(nAddr);
                    if (nSeg?.Content is SegmentContent)
                    {
                        DrawDepthRing(sb, origin, nAddr, size, tileUnit, sphere,
                            ringInner[layer], ringOuter[layer], tint, ndx, ndy, tileSize);
                    }
                }
            }
        }

        sb.End();
    }

    private void DrawDepthRing(
        SpriteBatch sb, Vector2 origin,
        SegmentAddress segAddr, int size, double tileUnit,
        SphereRegionShape sphere, double innerRadiusSq, double outerRadiusSq,
        Color color, int segDx, int segDy, float tileSize)
    {
        var segSizePx = size * tileSize;
        var segOriginX = origin.X + (segDx * segSizePx);
        var segOriginY = origin.Y + (segDy * segSizePx);

        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var worldX = segAddr.SegX + (x + 0.5) * tileUnit;
            var worldY = segAddr.SegY + (y + 0.5) * tileUnit;
            var dx = worldX - sphere.CenterX;
            var dy = worldY - sphere.CenterY;
            var distSq = dx * dx + dy * dy;

            if (distSq <= innerRadiusSq || distSq > outerRadiusSq)
                continue;

            var r = new Rectangle(
                (int)(segOriginX + (x * tileSize)),
                (int)(segOriginY + (y * tileSize)),
                (int)tileSize,
                (int)tileSize);

            sb.Draw(_wallTex!, r, color);
        }
    }

    /// <summary>
    /// Draws basic tiles from visible neighbour segments for seamless multi-segment rendering.
    /// </summary>
    public void DrawNeighborSegments(SpriteBatch sb, Vector2 origin)
    {
        var spatial = _sessionController.Spatial;
        if (spatial is null || _px is null)
            return;

        var tileSize = _getTileSize();
        var useGameGraphics = _getUseGameGraphics();
        var currentSeg = _getWorld().Player.Position.Segment;
        var size = _sessionController.Session.Config.SegmentSizeTiles;
        var segSizePx = size * tileSize;
        var vp = Core.GraphicsDevice.Viewport;
        var rockMode = _sessionController.Session.Layout is null;

        ReadOnlySpan<(int dx, int dy)> directions =
        [
            (-1, -1), (0, -1), (1, -1),
            (-1,  0),          (1,  0),
            (-1,  1), (0,  1), (1,  1)
        ];

        var underground = _sessionController.IsUndergroundMode;
        var samplerState = useGameGraphics ? SamplerState.LinearClamp : SamplerState.PointClamp;

        sb.Begin(samplerState: samplerState);
        foreach (var (dx, dy) in directions)
        {
            var neighborAddr = currentSeg.Offset(dx, dy, 0);
            var neighborSeg = spatial.TryGetSegment(neighborAddr);
            if (neighborSeg?.Content is not SegmentContent neighborContent)
                continue;

            var neighborMap = neighborContent.Map;
            var offsetX = dx * segSizePx;
            var offsetY = dy * segSizePx;
            var neighborOriginX = origin.X + offsetX;
            var neighborOriginY = origin.Y + offsetY;

            var startX = System.Math.Max(0, (int)((-neighborOriginX) / tileSize));
            var startY = System.Math.Max(0, (int)((-neighborOriginY) / tileSize));
            var endX = System.Math.Min(neighborMap.Width, (int)((vp.Width - neighborOriginX) / tileSize) + 1);
            var endY = System.Math.Min(neighborMap.Height, (int)((vp.Height - neighborOriginY) / tileSize) + 1);

            if (startX >= endX || startY >= endY)
                continue;

            for (var y = startY; y < endY; y++)
            for (var x = startX; x < endX; x++)
            {
                var density = neighborMap.Sample(x, y);
                var solid = density > 0;

                if (underground)
                {
                    var tileType = neighborMap.SampleType(x, y);
                    if (tileType == VoxelTileType.OutsideSphere)
                        continue;

                    var r = new Rectangle(
                        (int)(neighborOriginX + (x * tileSize)),
                        (int)(neighborOriginY + (y * tileSize)),
                        (int)tileSize,
                        (int)tileSize);

                    if (useGameGraphics && _dungeonTextures is not null && _dungeonTextures.IsLoaded)
                    {
                        DrawUndergroundGameTile(sb, neighborMap, x, y, r, tileType, neighborAddr, tileSize);
                        continue;
                    }

                    if (tileType == VoxelTileType.Stairs)
                    {
                        DrawStairTile(sb, r, neighborMap.SampleDirection(x, y), neighborMap.SampleMarker(x, y));
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionEntrance)
                    {
                        DrawStairTile(sb, r, neighborMap.SampleDirection(x, y), (byte)6);
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionStairs)
                    {
                        DrawStairTile(sb, r, neighborMap.SampleDirection(x, y), neighborMap.SampleMarker(x, y));
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionRoomStairs)
                    {
                        DrawStairTile(sb, r, neighborMap.SampleDirection(x, y), (byte)7);
                        continue;
                    }

                    var tileColor = GetVoxelTileDebugColor(tileType, neighborMap, x, y);
                    sb.Draw(_px, r, tileColor);

                    var nMarker = neighborMap.SampleMarker(x, y);
                    if (nMarker == 1 && _font is not null)
                        DrawDirectionArrow(sb, r, neighborMap.SampleDirection(x, y));
                    else if (nMarker >= 2 && nMarker <= 3 && _px is not null)
                    {
                        var mSize = System.Math.Max(2, (int)(tileSize * 0.2f));
                        var mRect = new Rectangle(
                            r.X + (r.Width - mSize) / 2,
                            r.Y + (r.Height - mSize) / 2,
                            mSize, mSize);
                        sb.Draw(_px, mRect, nMarker == 2 ? Color.Black : Color.LightGray);
                    }
                    {
                        var jEdgeSides = JunctionConnectedSides(tileType, neighborMap.SampleDirection(x, y));
                        if (jEdgeSides != 0) DrawEdgeLines(sb, r, jEdgeSides);
                    }
                    continue;
                }

                if (rockMode && solid) continue;
                if (solid && !_getShowExteriorWalls()) continue;
                if (!solid && !_getShowFloor()) continue;

                var rect = new Rectangle(
                    (int)(neighborOriginX + (x * tileSize)),
                    (int)(neighborOriginY + (y * tileSize)),
                    (int)tileSize,
                    (int)tileSize);

                var tex2 = (solid || rockMode) ? _wallTex : _floorTex;
                if (tex2 is not null)
                    sb.Draw(tex2, rect, Color.White);
                else
                    sb.Draw(_px, rect, solid ? new Color(35, 35, 45) : new Color(15, 15, 20));
            }
        }
        sb.End();
    }

    public void DrawDirectionArrow(SpriteBatch sb, Rectangle r, byte direction)
    {
        if (_font is null || direction > 3) return;
        var arrowStr = direction switch
        {
            0 => "N",
            1 => "E",
            2 => "S",
            _ => "W",
        };
        var tileSize = _getTileSize();
        var arrowSize = _font.MeasureString(arrowStr);
        var arrowScale = (tileSize * 0.4f) / System.Math.Max(arrowSize.X, arrowSize.Y);
        var scaledSize = arrowSize * arrowScale;
        var arrowPos = new Vector2(
            r.X + (r.Width - scaledSize.X) * 0.5f,
            r.Y + (r.Height - scaledSize.Y) * 0.5f);
        sb.DrawString(_font, arrowStr, arrowPos + Vector2.One, Color.Black * 0.5f,
            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
        sb.DrawString(_font, arrowStr, arrowPos, Color.White * 0.8f,
            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
    }

    public Color GetVoxelTileDebugColor(VoxelTileType tileType, DensityMap map, int x, int y) =>
        tileType switch
        {
            VoxelTileType.Rock              => MaterialTileColor(map, x, y, new Color(80, 80, 80)),
            VoxelTileType.Floor             => new Color(128, 0, 200),
            VoxelTileType.Shaft             => new Color(220, 50, 50),
            VoxelTileType.Room              => new Color(30, 160, 60),
            VoxelTileType.Corridor          => new Color(100, 180, 220),
            VoxelTileType.Door              => new Color(100, 180, 220),
            VoxelTileType.JunctionCross     => new Color(255, 105, 180),
            VoxelTileType.JunctionT         => new Color(255, 220, 50),
            VoxelTileType.JunctionRight     => new Color(255, 140, 0),
            VoxelTileType.JunctionLeft      => new Color(0, 0, 139),
            VoxelTileType.JunctionDeadEnd   => new Color(180, 30, 30),
            _                               => new Color(50, 50, 50),
        };

    private Color MaterialTileColor(DensityMap map, int x, int y, Color fallback)
    {
        if (_materialColors is null)
            return fallback;

        var matId = map.SampleMaterialId(x, y);
        if (matId == default)
            return fallback;

        var packed = _materialColors.GetColor(matId);
        if (packed == _materialColors.DefaultColor)
            return fallback;

        var a = (byte)((packed >> 24) & 0xFF);
        var r = (byte)((packed >> 16) & 0xFF);
        var g = (byte)((packed >> 8) & 0xFF);
        var b = (byte)(packed & 0xFF);
        return new Color(r, g, b, a);
    }

    public void DrawUndergroundGameTile(SpriteBatch sb, DensityMap map, int x, int y, Rectangle r,
        VoxelTileType tileType, SegmentAddress segAddr, float tileSize)
    {
        var depthLevel = _sessionController.UndergroundDepthLevel;
        var size = _sessionController.Session.Config.SegmentSizeTiles;
        var absX = segAddr.SegX * size + x;
        var absY = segAddr.SegY * size + y;

        switch (tileType)
        {
            case VoxelTileType.Stairs:
            case VoxelTileType.JunctionEntrance:
            case VoxelTileType.JunctionStairs:
            case VoxelTileType.JunctionRoomStairs:
            {
                var stairTex = _dungeonTextures!.DungeonStairsTexture ?? _stairsTex;
                if (stairTex is not null)
                {
                    var direction = map.SampleDirection(x, y);
                    var rotation = direction <= 3 ? direction * MathF.PI / 2f : 0f;
                    var center = new Vector2(r.X + r.Width / 2f, r.Y + r.Height / 2f);
                    var texOrigin = new Vector2(stairTex.Width / 2f, stairTex.Height / 2f);
                    var scale = new Vector2(r.Width / (float)stairTex.Width, r.Height / (float)stairTex.Height);
                    sb.Draw(stairTex, center, null, Color.White, rotation, texOrigin, scale, SpriteEffects.None, 0f);
                }
                else if (_px is not null)
                    sb.Draw(_px, r, Color.White);
                break;
            }

            case VoxelTileType.Corridor:
            {
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY);
                if (tex is not null)       sb.Draw(tex, r, Color.White);
                else if (_floorTex is not null) sb.Draw(_floorTex, r, Color.White);
                else if (_px is not null)  sb.Draw(_px, r, new Color(100, 180, 220));
                break;
            }

            case VoxelTileType.Room:
            {
                var structureId = map.SampleStructureId(x, y);
                var tex = structureId >= 0 ? _dungeonTextures!.GetRoomTile(structureId) : null;
                if (tex is not null)       sb.Draw(tex, r, Color.White);
                else if (_floorTex is not null) sb.Draw(_floorTex, r, Color.White);
                else if (_px is not null)  sb.Draw(_px, r, new Color(30, 160, 60));
                break;
            }

            case VoxelTileType.Rock:
            {
                var matId = map.SampleMaterialId(x, y);
                var tex = _dungeonTextures!.GetMaterialTexture(matId);
                var fallbackTex = _dungeonTextures.DefaultRockTexture ?? _wallTex;
                var sourceRockTex = tex ?? fallbackTex;

                var absZ = (long)System.Math.Round(_sessionController.ZSlice * size);
                var hpFrac = _sessionController.GetVoxelHpFraction(absX, absY, absZ);

                DrawRockRevealBase(sb, r, depthLevel, absX, absY);

                if (sourceRockTex is null)
                {
                    if (_px is not null)
                        sb.Draw(_px, r, new Color(80, 80, 80));
                    break;
                }

                if (hpFrac < 1.0 && _sessionController.TryGetVoxelErosionState(absX, absY, absZ, out var erosionState))
                {
                    var materialKey = !string.IsNullOrWhiteSpace(matId.Value) ? matId.Value : "_fallback";
                    var eroded = GetOrBuildErodedRockTexture(
                        sb.GraphicsDevice, sourceRockTex, absX, absY, absZ, r.Width, materialKey, erosionState);
                    sb.Draw(eroded, r, Color.White);
                    break;
                }

                sb.Draw(sourceRockTex, r, Color.White);
                break;
            }

            case VoxelTileType.Door:
            {
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY);
                if (tex is not null)       sb.Draw(tex, r, Color.White);
                else if (_floorTex is not null) sb.Draw(_floorTex, r, Color.White);
                else if (_px is not null)  sb.Draw(_px, r, new Color(100, 180, 220));
                break;
            }

            case VoxelTileType.Shaft:
            {
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY);
                if (tex is not null)
                {
                    sb.Draw(tex, r, Color.White);
                    if (_px is not null) sb.Draw(_px, r, new Color(220, 50, 50, 80));
                }
                else if (_px is not null)
                    sb.Draw(_px, r, new Color(220, 50, 50));

                if (_font is not null)
                {
                    var tileSize2 = _getTileSize();
                    var arrow = "v";
                    var arrowSize = _font.MeasureString(arrow);
                    var arrowScale = (tileSize2 * 0.5f) / System.Math.Max(arrowSize.X, arrowSize.Y);
                    var scaledSize = arrowSize * arrowScale;
                    var arrowPos = new Vector2(
                        r.X + (r.Width - scaledSize.X) * 0.5f,
                        r.Y + (r.Height - scaledSize.Y) * 0.5f);
                    sb.DrawString(_font, arrow, arrowPos + Vector2.One, Color.Black * 0.5f,
                        0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                    sb.DrawString(_font, arrow, arrowPos, Color.White * 0.7f,
                        0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                }
                break;
            }

            case VoxelTileType.Floor:
            {
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY) ?? _floorTex;
                if (tex is not null) sb.Draw(tex, r, Color.White);
                else if (_px is not null) sb.Draw(_px, r, new Color(128, 0, 200));
                break;
            }

            case VoxelTileType.JunctionCross:
            case VoxelTileType.JunctionT:
            case VoxelTileType.JunctionRight:
            case VoxelTileType.JunctionLeft:
            case VoxelTileType.JunctionDeadEnd:
            {
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY);
                if (tex is not null)       sb.Draw(tex, r, Color.White);
                else if (_floorTex is not null) sb.Draw(_floorTex, r, Color.White);
                else if (_px is not null)  sb.Draw(_px, r, new Color(100, 180, 220));
                break;
            }

            default:
            {
                if (_wallTex is not null)  sb.Draw(_wallTex, r, Color.White);
                else if (_px is not null)  sb.Draw(_px, r, new Color(50, 50, 50));
                break;
            }
        }
    }

    private void DrawRockRevealBase(SpriteBatch sb, Rectangle r, int depthLevel, long absX, long absY)
    {
        var baseTex = _dungeonTextures?.GetCorridorTile(depthLevel, absX, absY) ?? _floorTex;
        if (baseTex is not null)
            sb.Draw(baseTex, r, Color.White);
        else if (_px is not null)
            sb.Draw(_px, r, new Color(100, 180, 220));
    }

    private Texture2D GetOrBuildErodedRockTexture(
        GraphicsDevice device,
        Texture2D sourceRockTexture,
        long absX,
        long absY,
        long absZ,
        int tileSizePx,
        string materialKey,
        VoxelErosionState erosionState)
    {
        var key = (absX, absY, absZ, tileSizePx);
        if (_erosionCache.TryGetValue(key, out var cached)
            && cached.Revision == erosionState.Revision
            && cached.MaterialKey == materialKey)
        {
            return cached.CompositeTexture;
        }

        if (!_erosionSourcePixels.TryGetValue(sourceRockTexture, out var sourcePixels))
        {
            sourcePixels = new Color[sourceRockTexture.Width * sourceRockTexture.Height];
            sourceRockTexture.GetData(sourcePixels);
            _erosionSourcePixels[sourceRockTexture] = sourcePixels;
        }

        var alphaMask = BuildErosionAlphaMask(tileSizePx, erosionState);
        var composited = new Color[tileSizePx * tileSizePx];
        for (var i = 0; i < composited.Length; i++)
        {
            var tx = i % tileSizePx;
            var ty = i / tileSizePx;
            var sx = tx * sourceRockTexture.Width / tileSizePx;
            var sy = ty * sourceRockTexture.Height / tileSizePx;
            var src = sourcePixels[sy * sourceRockTexture.Width + sx];
            var alpha = (byte)(src.A * alphaMask[i] / 255);
            composited[i] = new Color(src.R, src.G, src.B, alpha);
        }

        var tex = new Texture2D(device, tileSizePx, tileSizePx);
        tex.SetData(composited);
        _erosionCache[key] = new ErosionCompositeCacheEntry
        {
            Revision = erosionState.Revision,
            MaterialKey = materialKey,
            CompositeTexture = tex
        };
        return tex;
    }

    internal static byte[] BuildErosionAlphaMask(int tileSizePx, VoxelErosionState state)
    {
        var alpha = new byte[tileSizePx * tileSizePx];
        Array.Fill(alpha, (byte)255);
        if (tileSizePx <= 1 || state.ChipSteps <= 0)
            return alpha;

        var chipSteps = Math.Max(1, state.ChipSteps);
        var maxStepsForTile = Math.Max(1, tileSizePx * 3);
        var effectiveSteps = Math.Min(chipSteps, maxStepsForTile);
        var rng = new System.Random(state.Seed);
        var totalHits = Math.Max(1, state.NorthHits + state.EastHits + state.SouthHits + state.WestHits);
        var minRadius = Math.Max(1, tileSizePx / 14);
        var maxRadius = Math.Max(minRadius + 1, tileSizePx / 8);

        for (var step = 0; step < effectiveSteps; step++)
        {
            var side = PickWeightedSide(rng, state, totalHits);
            var progress = Math.Clamp((step + 1f) / effectiveSteps, 0.05f, 1f);
            var edgeDepth = Math.Max(1, (int)Math.Round((tileSizePx - 1) * progress));
            var radius = minRadius + rng.Next(Math.Max(1, maxRadius - minRadius + 1));

            var cx = 0;
            var cy = 0;
            switch (side)
            {
                case VoxelErosionSide.North:
                    cx = rng.Next(tileSizePx);
                    cy = rng.Next(edgeDepth);
                    break;
                case VoxelErosionSide.East:
                    cx = tileSizePx - 1 - rng.Next(edgeDepth);
                    cy = rng.Next(tileSizePx);
                    break;
                case VoxelErosionSide.South:
                    cx = rng.Next(tileSizePx);
                    cy = tileSizePx - 1 - rng.Next(edgeDepth);
                    break;
                default:
                    cx = rng.Next(edgeDepth);
                    cy = rng.Next(tileSizePx);
                    break;
            }

            CarveCircle(alpha, tileSizePx, cx, cy, radius);
            if (radius > 1 && rng.NextDouble() < 0.45)
                CarveCircle(alpha, tileSizePx, cx + rng.Next(-radius, radius + 1), cy + rng.Next(-radius, radius + 1), Math.Max(1, radius - 1));
        }

        return alpha;
    }

    private static VoxelErosionSide PickWeightedSide(System.Random rng, VoxelErosionState state, int totalHits)
    {
        if (state.NorthHits <= 0 && state.EastHits <= 0 && state.SouthHits <= 0 && state.WestHits <= 0)
            return (VoxelErosionSide)rng.Next(4);

        var roll = rng.Next(totalHits);
        if (roll < state.NorthHits) return VoxelErosionSide.North;
        roll -= state.NorthHits;
        if (roll < state.EastHits) return VoxelErosionSide.East;
        roll -= state.EastHits;
        if (roll < state.SouthHits) return VoxelErosionSide.South;
        return VoxelErosionSide.West;
    }

    private static void CarveCircle(byte[] alpha, int size, int cx, int cy, int radius)
    {
        var minX = Math.Max(0, cx - radius);
        var maxX = Math.Min(size - 1, cx + radius);
        var minY = Math.Max(0, cy - radius);
        var maxY = Math.Min(size - 1, cy + radius);
        var radiusSq = radius * radius;

        for (var y = minY; y <= maxY; y++)
        for (var x = minX; x <= maxX; x++)
        {
            var dx = x - cx;
            var dy = y - cy;
            if (dx * dx + dy * dy <= radiusSq)
                alpha[y * size + x] = 0;
        }
    }

    public void DrawStairTile(SpriteBatch sb, Rectangle r, byte direction, byte originMarker)
    {
        var tex = _stairsTex;
        if (tex is null)
        {
            if (_px is not null) sb.Draw(_px, r, Color.White);
            return;
        }

        var rotation = direction <= 3 ? direction * MathF.PI / 2f : 0f;
        var center = new Vector2(r.X + r.Width / 2f, r.Y + r.Height / 2f);
        var texOrigin = new Vector2(tex.Width / 2f, tex.Height / 2f);
        var scale = new Vector2(r.Width / (float)tex.Width, r.Height / (float)tex.Height);
        sb.Draw(tex, center, null, Color.White, rotation, texOrigin, scale, SpriteEffects.None, 0f);

        if (_px is not null)
        {
            var tintColor = originMarker switch
            {
                4 => new Color(0, 200, 0, 100),
                6 => new Color(255, 105, 180, 100),
                7 => new Color(255, 0, 0, 100),
                8 => new Color(0, 200, 200, 100),
                _ => new Color(255, 255, 255, 60),
            };
            sb.Draw(_px, r, tintColor);
        }

        DrawDirectionArrow(sb, r, direction);

        if (direction <= 3)
        {
            var sides = (1 << direction) | (1 << ((direction + 2) % 4));
            DrawEdgeLines(sb, r, sides);
        }
    }

    public void DrawEdgeLines(SpriteBatch sb, Rectangle r, int sidesMask)
    {
        if (_px is null || sidesMask == 0) return;
        const int t = 2;
        var c = new Color(0, 80, 255);
        if ((sidesMask & 1) != 0) sb.Draw(_px, new Rectangle(r.X,         r.Y,          r.Width, t),       c);
        if ((sidesMask & 2) != 0) sb.Draw(_px, new Rectangle(r.Right - t, r.Y,          t,       r.Height), c);
        if ((sidesMask & 4) != 0) sb.Draw(_px, new Rectangle(r.X,         r.Bottom - t, r.Width, t),       c);
        if ((sidesMask & 8) != 0) sb.Draw(_px, new Rectangle(r.X,         r.Y,          t,       r.Height), c);
    }

    public static int JunctionConnectedSides(VoxelTileType tileType, byte incomingDir)
    {
        if (incomingDir > 3) return 0;
        var inc = 1 << incomingDir;
        var fwd = 1 << ((incomingDir + 2) % 4);
        var rgt = 1 << ((incomingDir + 1) % 4);
        var lft = 1 << ((incomingDir + 3) % 4);
        return tileType switch
        {
            VoxelTileType.JunctionCross      => inc | fwd | rgt | lft,
            VoxelTileType.JunctionT          => inc | rgt | lft,
            VoxelTileType.JunctionRight      => inc | rgt,
            VoxelTileType.JunctionLeft       => inc | lft,
            VoxelTileType.JunctionDeadEnd    => inc,
            VoxelTileType.JunctionEntrance   => inc | fwd,
            VoxelTileType.JunctionStairs     => inc,
            VoxelTileType.JunctionRoomStairs => inc,
            _ => 0,
        };
    }

    public void DrawPlayerSprite(SpriteBatch sb, Vector2 origin)
    {
        var tileSize = _getTileSize();
        var creatureScale = _getCreatureSpriteScale();
        var px = origin.X + (_getWorld().Player.X * tileSize);
        var py = origin.Y + (_getWorld().Player.Y * tileSize);

        var targetScale = _getWorld().LastCollisionScaleMultiplier;
        var lerpSpeed = 4f * Time.DeltaTime;
        _smoothCorpseScale += (targetScale - _smoothCorpseScale) * System.Math.Clamp(lerpSpeed, 0f, 1f);

        var walkBob = _limbRenderer?.WalkBobScale ?? 1f;
        var bodySize = CreatureSpriteSizing.PlayerLimbBodyPixelSize(
            tileSize, creatureScale, _smoothCorpseScale, walkBob);
        var centre = new Vector2(px, py);

        float swingRot = 0f;
        if (_swingAnim.IsActive)
        {
            var t = _swingAnim.NormalizedTime01;
            var halfArc = MathHelper.ToRadians(SwingAnimState.ArcDeg * 0.5f);
            swingRot = MathHelper.Lerp(-halfArc, halfArc, t);
        }

        var weaponTex = GetOrRenderWeaponTexture();

        // Per-limb renderer is the primary path; legacy CharacterBodyRenderer is fallback.
        var character = _characterService.GetCurrentCharacter();
        if (_limbRenderer is not null && character is not null && character.BodyParts.Count > 0)
        {
            var speciesId = string.IsNullOrEmpty(character.SpeciesId) ? "generic" : character.SpeciesId;
            // Body parts can change at runtime (sever/regrow). Ensure layout reflects current severed state.
            _limbRenderer.InvalidateLayout();

            Vector2? gripOriginPx = null;
            if (weaponTex is not null && _definitionStore is not null && character.MainHandItemId is { } wId)
            {
                var wItem = _characterService.GetItem(wId);
                if (wItem is not null
                    && WeaponAssemblyLayout.TryResolvePrimaryGripTexturePixels(
                        wItem, _definitionStore, weaponTex.Width, weaponTex.Height, out var gx, out var gy))
                    gripOriginPx = new Vector2(gx, gy);
            }

            // Pass held-weapon texture to the articulated renderer.
            _limbRenderer.SetHeldItemTexture(weaponTex, _weaponDisplayScale, gripOriginPx);

            _limbRenderer.Draw(sb, centre, bodySize, _sessionController.FacingAngle,
                character.BodyParts, speciesId, _getIsCreatureDebugMode(), HiddenPartTypes);

            // Notify body-offset receiver so hitboxes can mirror the visual shift.
            BodyOffsetReceiver?.ApplyBodyOffset(_limbRenderer.LastBodyOffset.X, _limbRenderer.LastBodyOffset.Y);
        }
        else if (_bodyRenderer is not null && _bodyRenderer.IsLoaded)
        {
            // Legacy fallback
            if (character is not null && character.BodyParts.Count > 0)
            {
                _bodyRenderer.SetWoundState(character.BodyParts);

                if (!_playerBodyLayoutApplied)
                {
                    _bodyRenderer.SetBodyLayout(character.BodyParts);
                    _playerBodyLayoutApplied = true;
                }
            }

            var jumpProgress = _sessionController.IsJumping ? _sessionController.JumpProgress : 0f;
            _bodyRenderer.Draw(sb, centre, bodySize,
                _sessionController.FacingAngle, weaponTex, _weaponDisplayScale,
                swingRot, _px, jumpProgress);
        }
        else
        {
            var playerRect = new Rectangle(
                (int)(px - bodySize * 0.5f),
                (int)(py - bodySize * 0.5f),
                (int)bodySize, (int)bodySize);

            if (_playerTex is not null)
                sb.Draw(_playerTex, playerRect, Color.White);
            else if (_px is not null)
                sb.Draw(_px, playerRect, Color.Orange);
        }
    }

    public bool TryGetCreaturePartScreenAnchor(
        EntityId creatureId,
        BodyPartType partType,
        int sideIndex,
        BodyPartAnchorPoint anchorPoint,
        Func<float, float, Vector2> worldToScreen,
        out Vector2 screenPos)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is not null && character.Id == creatureId && _limbRenderer is not null)
        {
            var tileSize = _getTileSize();
            var creatureScale = _getCreatureSpriteScale();
            var walkBob = _limbRenderer.WalkBobScale;
            var bodySize = CreatureSpriteSizing.PlayerLimbBodyPixelSize(
                tileSize, creatureScale, _smoothCorpseScale, walkBob);
            var seg = _getWorld().Player.Position.Segment;
            var segSize = _sessionController.Session.Config.SegmentSizeTiles;
            var absX = seg.SegX * segSize + _getWorld().Player.X;
            var absY = seg.SegY * segSize + _getWorld().Player.Y;
            var centre = worldToScreen(absX, absY);

            if (_limbRenderer.TryGetCurrentScreenAnchor(
                centre,
                bodySize,
                _sessionController.FacingAngle,
                character.BodyParts,
                partType,
                sideIndex,
                anchorPoint,
                out screenPos,
                HiddenPartTypes))
            {
                return true;
            }
        }

        if (_monsterService is not null && _monsterRenderer is not null)
        {
            var bodySize = CreatureSpriteSizing.BaseBodyPixelSize(_getTileSize(), _getCreatureSpriteScale());
            foreach (var monster in _monsterService.Monsters)
            {
                if (monster.Id != creatureId || monster.State != MonsterState.Alive)
                    continue;

                var monsterScreenPos = worldToScreen(monster.X, monster.Y);
                if (_monsterRenderer.TryGetLiveMonsterPartAnchor(
                    monster,
                    monsterScreenPos,
                    bodySize,
                    partType,
                    sideIndex,
                    anchorPoint,
                    out screenPos))
                {
                    return true;
                }

                if (_monsterRenderer.TryGetMonsterPartAnchor(creatureId, partType, sideIndex, anchorPoint, out screenPos))
                    return true;
            }
        }

        screenPos = default;
        return false;
    }

    /// <summary>
    /// World tile position of the main-hand grip (hand centre), derived from the same limb layout as drawing.
    /// </summary>
    public bool TryGetPlayerWeaponGripWorldTiles(
        CreatureEntity character,
        float playerAbsX,
        float playerAbsY,
        double segOffsetX,
        double segOffsetY,
        float facingRadians,
        float tileSize,
        Vector2 cameraPx,
        out float gripWorldX,
        out float gripWorldY)
    {
        gripWorldX = playerAbsX;
        gripWorldY = playerAbsY;
        if (_limbRenderer is null || character.BodyParts.Count == 0)
            return false;

        var creatureScale = _getCreatureSpriteScale();
        var walkBob = _limbRenderer.WalkBobScale;
        var bodySize = CreatureSpriteSizing.PlayerLimbBodyPixelSize(
            tileSize, creatureScale, _smoothCorpseScale, walkBob);

        var centreScreen = new Vector2(
            (float)((playerAbsX - segOffsetX) * tileSize - cameraPx.X),
            (float)((playerAbsY - segOffsetY) * tileSize - cameraPx.Y - tileSize * 0.5f));

        var sides = _limbRenderer.ParticipatingHandSideIndexes;
        var handSide = sides.Count > 0 ? sides[0] : 0;

        _limbRenderer.InvalidateLayout();
        if (!_limbRenderer.TryGetCurrentScreenAnchor(
                centreScreen,
                bodySize,
                facingRadians,
                character.BodyParts,
                BodyPartType.Hand,
                handSide,
                BodyPartAnchorPoint.Center,
                out var handScreen,
                HiddenPartTypes))
            return false;

        var dpx = handScreen.X - centreScreen.X;
        var dpy = handScreen.Y - centreScreen.Y;
        gripWorldX = playerAbsX + dpx / tileSize;
        gripWorldY = playerAbsY + dpy / tileSize;
        return true;
    }

    private RenderTarget2D? GetOrRenderWeaponTexture()
    {
        if (_definitionStore is null)
            return null;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return null;

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
        {
            _weaponDisplayTex?.Dispose();
            _weaponDisplayTex = null;
            _weaponDisplayCacheId = null;
            _weaponScaleLockedId = null;
            return null;
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null || weapon.Parts.Count == 0)
        {
            _weaponDisplayTex?.Dispose();
            _weaponDisplayTex = null;
            _weaponDisplayCacheId = null;
            _weaponScaleLockedId = null;
            return null;
        }

        if (_weaponDisplayTex is not null
            && _weaponDisplayCacheId == weaponId.Value
            && _weaponDisplayPartCount == weapon.Parts.Count)
        {
            return _weaponDisplayTex;
        }

        _itemRenderer ??= new ItemRenderer(_definitionStore);

        if (_weaponScaleLockedId != weaponId.Value)
        {
            // Use metresPerTile as the reference denominator so the rendered weapon
            // spans the same tile-space as the melee hitbox geometry (both derived
            // from part dimensions in metres divided by DefinitionMetresPerWorldTile).
            _weaponDisplayScale = HeldItemLimbDisplayScale.Compute(
                _definitionStore, weapon, WorldLayoutConstants.DefinitionMetresPerWorldTile);
            _weaponScaleLockedId = weaponId.Value;
        }

        const int texSize = 128;
        _weaponDisplayTex?.Dispose();
        _weaponDisplayTex = _itemRenderer.RenderItem(weapon, texSize, texSize);
        _weaponDisplayCacheId = weaponId.Value;
        _weaponDisplayPartCount = weapon.Parts.Count;

        return _weaponDisplayTex;
    }

    /// <summary>
    /// Clears the cached weapon render texture. Call when the equipped weapon changes.
    /// </summary>
    public void InvalidateWeaponCache()
    {
        _weaponDisplayTex?.Dispose();
        _weaponDisplayTex = null;
        _weaponDisplayCacheId = null;
    }

    public void DrawRemotePlayers(SpriteBatch sb, Vector2 origin)
    {
        var tileSize = _getTileSize();
        var bodyPx = CreatureSpriteSizing.BaseBodyPixelSize(tileSize, _getCreatureSpriteScale());
        var half = bodyPx * 0.5f;
        foreach (var player in _multiplayer.RemotePlayerStates)
        {
            if (player.PlayerId == _multiplayer.LocalPlayerId)
                continue;

            var remoteRect = new Rectangle(
                (int)(origin.X + (player.X * tileSize) - half),
                (int)(origin.Y + (player.Y * tileSize) - half),
                (int)bodyPx,
                (int)bodyPx);

            if (_playerTex is not null)
                sb.Draw(_playerTex, remoteRect, Color.LightBlue);
            else if (_px is not null)
                sb.Draw(_px, remoteRect, Color.CornflowerBlue);
        }
    }

    /// <summary>
    /// Draws all visible monsters, corpses, blood splatters, and dropped weapons.
    /// Must be called inside an active SpriteBatch.Begin/End block.
    /// </summary>
    /// <param name="resumeParentSpriteSampler">
    /// Sampler to restore on <see cref="SpriteBatch"/> after drawing creature bleed particles when no floor blood pools were drawn
    /// (the outer batch is still open with that sampler).
    /// </param>
    public void DrawMonsters(SpriteBatch sb, Vector2 origin, SamplerState resumeParentSpriteSampler)
    {
        if (_monsterService is null || _monsterRenderer is null)
            return;

        var showBlood = _getShowBlood();
        var showCombatDebug = _getShowCombatDebug();
        var tileSize = _getTileSize();

        _monsterRenderer.ShowBlood = showBlood;

        var bodySize = CreatureSpriteSizing.BaseBodyPixelSize(tileSize, _getCreatureSpriteScale());
        var seg = _getWorld().Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;

        // Resolve depth level + dungeon index for filtering.
        // Arena mode has no dig state or dungeon layout — treat as depth 0, dungeon 0.
        int depthLevel;
        int renderDungeonIndex;
        var digState = _sessionController.CurrentDigState;
        if (digState?.DungeonLayout is not null)
        {
            var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
            var levelInfo = digState.DungeonLayout.ResolveLevelInfo(playerAbsZ);
            if (levelInfo is null) return;
            depthLevel = levelInfo.Value.Index;
            renderDungeonIndex = levelInfo.Value.DungeonIndex;
        }
        else if (!_sessionController.IsUndergroundMode)
        {
            // Arena or flat-room mode — no dungeon hierarchy
            depthLevel = 0;
            renderDungeonIndex = 0;
        }
        else
        {
            return;
        }

        foreach (var corpse in _monsterService.DeadMonsters)
        {
            if (!_getShowCorpses()) break;
            if (corpse.DepthLevel != depthLevel || corpse.DungeonIndex != renderDungeonIndex || !corpse.IsActive)
                continue;

            var localX = corpse.X - seg.SegX * segSize;
            var localY = corpse.Y - seg.SegY * segSize;
            var screenPos = new Vector2(
                origin.X + localX * tileSize,
                origin.Y + localY * tileSize);

            _monsterRenderer.DrawCorpse(sb, corpse, screenPos, bodySize, _getIsCreatureDebugMode());

            if (showCombatDebug)
                _monsterRenderer.DrawCorpseDebug(sb, corpse, screenPos, bodySize);
        }

        var drewBloodPools = false;
        if (showBlood)
        {
            var segXOffset = seg.SegX * segSize;
            var segYOffset = seg.SegY * segSize;

            if (BloodPoolManager is not null)
            {
                drewBloodPools = BloodPoolManager.Draw(sb, depthLevel, renderDungeonIndex,
                    (wx, wy) => new Vector2(
                        origin.X + (wx - segXOffset) * tileSize,
                        origin.Y + (wy - segYOffset) * tileSize),
                    tileSize);
            }
        }

        if (showBlood && CreatureDripManager is not null && CreatureBleedScreenCamera is not null
            && CreatureDripManager.HasActiveEmitters)
        {
            sb.End();
            CreatureDripManager.RenderBloodDripsBelowSpritePass(Graphics.Instance.Batcher, CreatureBleedScreenCamera);
            var resumeSampler = drewBloodPools ? SamplerState.PointClamp : resumeParentSpriteSampler;
            sb.Begin(samplerState: resumeSampler);
        }

        // Draw dropped world objects after floor blood so severed limbs sit above the pool.
        _pickupHandler?.DrawDroppedParts(sb, origin, seg.SegX, seg.SegY, segSize, depthLevel, renderDungeonIndex);
        _pickupHandler?.DrawDroppedWeapons(sb, origin, depthLevel, seg.SegX, seg.SegY, segSize, _tryLoadTexture);

        foreach (var monster in _monsterService.Monsters)
        {
            if (monster.State != MonsterState.Alive || monster.DepthLevel != depthLevel || monster.DungeonIndex != renderDungeonIndex)
                continue;

            var localX = monster.X - seg.SegX * segSize;
            var localY = monster.Y - seg.SegY * segSize;
            var screenPos = new Vector2(
                origin.X + localX * tileSize,
                origin.Y + localY * tileSize);

            _monsterRenderer.DrawMonster(sb, monster, screenPos, bodySize, _getIsCreatureDebugMode());

            if (showCombatDebug)
                _monsterRenderer.DrawMonsterDebug(sb, monster, screenPos, bodySize);
        }
    }

    public void DrawFloorHoles(SpriteBatch sb, Vector2 origin, int playerLayer, DepthStencilState? stencilState = null)
    {
        var tileSize = _getTileSize();
        var tileLayer = _sessionController.Session.TileLayer;
        var exposedLayerDepth = _sessionController.Session.ExposedLayerDepth;
        if (tileLayer.Tiles.Count == 0)
            return;

        var depthState = stencilState ?? DepthStencilState.None;
        sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: depthState);
        foreach (var tile in tileLayer.Tiles.Values)
        {
            if (tile.ObjectType != "Floor" && tile.ObjectType != "Wall" && tile.ObjectType != "Door" && tile.ObjectType != "BrokenRock")
                continue;

            var currentExposed = exposedLayerDepth[tile.GridY][tile.GridX];
            if (tile.LayerDepth != currentExposed)
                continue;

            if (tile.LayerDepth == 0)
                continue;

            var brightness = MathF.Max(0.15f, 0.6f - (tile.LayerDepth * 0.25f));
            var color = new Color(brightness, brightness, brightness);

            var r = new Rectangle(
                (int)(origin.X + (tile.GridX * tileSize)),
                (int)(origin.Y + (tile.GridY * tileSize)),
                (int)tileSize,
                (int)tileSize);

            var isMapLayer = _sessionController.Session.IsMapLayer(tile.LayerDepth);
            if (tile.ObjectType == "BrokenRock")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null) sb.Draw(brokenTex, r, color);
            }
            else if (isMapLayer && tile.ObjectType == "Floor" && tile.LayerDepth == playerLayer)
            {
                var layerVariant = _sessionController.Session.GetLayerTileVariant(tile.LayerDepth);
                var variantTex = _tileVariants[layerVariant] ?? _wallTex;
                if (variantTex is not null) sb.Draw(variantTex, r, color);
            }
            else if (isMapLayer && tile.ObjectType == "Floor")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null) sb.Draw(brokenTex, r, color);
            }
            else if (!isMapLayer && tile.ObjectType == "Floor")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null) sb.Draw(brokenTex, r, color);
            }
            else if (!isMapLayer && tile.ObjectType == "Wall")
            {
                var damageTex = GetRockDamageTexture(tile) ?? _wallTex;
                if (damageTex is not null) sb.Draw(damageTex, r, color);
            }
            else
            {
                if (_wallTex is not null) sb.Draw(_wallTex, r, color);
            }
        }
        sb.End();
    }

    public Texture2D? GetRockDamageTexture(Tile tile)
    {
        if (tile.MaxDurability <= 0)
            return _wallTex;

        var percent = tile.Durability / tile.MaxDurability;
        if (percent <= 0.25f) return _brokenRockStages[3] ?? _wallTex;
        if (percent <= 0.5f)  return _brokenRockStages[2] ?? _wallTex;
        if (percent <= 0.75f) return _brokenRockStages[1] ?? _wallTex;
        if (percent <= 0.99f) return _brokenRockStages[0] ?? _wallTex;

        return _wallTex;
    }
}
