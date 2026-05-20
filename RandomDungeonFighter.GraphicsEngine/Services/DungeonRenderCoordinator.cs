using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Input;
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
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Services;

/// <summary>
/// Owns render path selection, camera smoothing, draw ordering, and delegation to
/// tile/player/monster/effects renderers. Receives all rendering resources via settable
/// properties (populated by Bootstrap/EnsureLoadedContent). Services and callbacks are
/// supplied at construction time.
/// </summary>
internal sealed class DungeonRenderCoordinator
{
    // ── Core services (supplied at construction) ────────────────────────────

    /// <summary>
    /// Always reads the current world from the session controller so that dungeon entry and
    /// segment transitions (which replace the world reference in the session controller) are
    /// reflected immediately without the coordinator holding a stale snapshot.
    /// </summary>
    private SegmentWorld _world => _sessionController.World;
    private readonly GameSessionController _sessionController;
    private readonly DungeonHudController _hud;
    private readonly ComponentRenderState _renderState;
    private readonly CharacterService _characterService;
    private readonly FloatingTextManager _floatingTextMgr;
    private readonly SeveredLimbManager _severedLimbMgr;
    private readonly Action<float, Vector2> _tickCreatureDrips;
    private readonly Action<Vector2> _consumeHitBursts;
    private readonly Func<string> _getSwingHudLabel;
    private readonly Func<bool> _getIsArenaMode;

    /// <summary>Current tile size in pixels. Written by DungeonInputController (zoom) and read everywhere else.</summary>
    internal float TileSize { get; set; } = 72f;

    // ── Camera smoothing ────────────────────────────────────────────────────
    internal const float CameraSmoothing = 8f;

    /// <summary>Top margin in pixels for the weapon / swing HUD overlay (<see cref="DrawSwingModeOverlay"/>).</summary>
    internal const float SwingHudTopMarginPixels = 20f;

    /// <summary>X offset so a measured full line draws horizontally centered on the viewport.</summary>
    internal static float ComputeCenteredHudTextX(int viewportWidth, float measuredTextWidth) =>
        (viewportWidth - measuredTextWidth) * 0.5f;

    private static void DrawFloorChunksAndPlayerInOrder(Action drawFloorChunks, Action drawPlayerPass)
    {
        drawFloorChunks();
        drawPlayerPass();
    }

    // ── Private rendering state ─────────────────────────────────────────────
    private Vector2 _cameraPx;
    private bool _wasSurfaceOrSpace;
    private DensityMap? _debugMap;
    private bool _debugMapDirty;
    private Vector2 _debugCameraOffsetTiles;

    // ── Mutable properties (set from Update.cs or Bootstrap) ───────────────

    /// <summary>Debug Z-layer offset (written by keyboard input in Update).</summary>
    internal int DebugZOffset { get; set; }

    /// <summary>Current camera pixel position (read by Combat.cs and Update.cs for screen coordinate math).</summary>
    internal Vector2 CameraPx => _cameraPx;

    /// <summary>
    /// The render-space origin used during the most recent <see cref="Draw"/> call.
    /// Equals <c>-CameraPx - debugCameraOffsetTiles * TileSize</c>.
    /// Safe to read during the subsequent Update() to convert cached monster screen anchors
    /// (which were stored relative to this origin) back into tile-space offsets.
    /// </summary>
    internal Vector2 LastRenderOrigin { get; private set; }

    /// <summary>Adjust the camera pixel position (called from Update when the player crosses a segment boundary).</summary>
    internal void AdjustCameraX(float delta) => _cameraPx.X += delta;

    /// <summary>Adjust the camera pixel position (called from Update when the player crosses a segment boundary).</summary>
    internal void AdjustCameraY(float delta) => _cameraPx.Y += delta;

    /// <summary>Tile currently under the mouse cursor (written by Update.cs, read by rendering and Combat.cs).</summary>
    internal (int X, int Y)? HoverTile { get; set; }

    // ── Rendering resources (set by EnsureLoadedContent / Bootstrap) ───────

    internal Texture2D? Px { get; set; }
    internal SpriteFont? Font { get; set; }
    internal Texture2D? FloorTex { get; set; }
    internal Texture2D? WallTex { get; set; }
    internal Texture2D? SnowTex { get; set; }
    internal Texture2D? GrassTex { get; set; }
    internal Texture2D? StairsTex { get; set; }
    internal Texture2D? StairsEntranceTex { get; set; }
    internal Texture2D?[] TileVariants { get; set; } = new Texture2D?[6];
    internal bool TileVariantsLoadAttempted { get; set; }
    internal Texture2D?[] BrokenRockStages { get; set; } = new Texture2D?[4];
    internal DungeonTileRenderer? TileRenderer { get; set; }
    internal ContourRenderer? Contour { get; set; }
    internal DebugOverlayRenderer? DebugOverlay { get; set; }
    internal SpaceRenderer? SpaceRenderer { get; set; }
    internal DungeonTileTextureManager? DungeonTextures { get; set; }
    internal ItemPickupHandler? PickupHandler { get; set; }

    internal Services.Rendering.FloorDropRenderer? FloorDropRenderer => PickupHandler?.FloorRenderer;
    internal DoorInteractionHandler? DoorHandler { get; set; }
    internal MiningSwingHandler? MiningHandler { get; set; }

    // ── Constructor ─────────────────────────────────────────────────────────

    internal DungeonRenderCoordinator(
        GameSessionController sessionController,
        DungeonHudController hud,
        ComponentRenderState renderState,
        CharacterService characterService,
        FloatingTextManager floatingTextMgr,
        SeveredLimbManager severedLimbMgr,
        Action<float, Vector2> tickCreatureDrips,
        Action<Vector2> consumeHitBursts,
        Func<string> getSwingHudLabel,
        Func<bool> getIsArenaMode)
    {
        _sessionController = sessionController;
        _hud = hud;
        _renderState = renderState;
        _characterService = characterService;
        _floatingTextMgr = floatingTextMgr;
        _severedLimbMgr = severedLimbMgr;
        _tickCreatureDrips = tickCreatureDrips;
        _consumeHitBursts = consumeHitBursts;
        _getSwingHudLabel = getSwingHudLabel;
        _getIsArenaMode = getIsArenaMode;
    }

    // ── Debug camera helpers (called from Update.cs) ────────────────────────

    internal void AdjustDebugCameraX(float delta) => _debugCameraOffsetTiles.X += delta;
    internal void AdjustDebugCameraY(float delta) => _debugCameraOffsetTiles.Y += delta;
    internal bool HasDebugCameraOffset => DebugZOffset != 0 || _debugCameraOffsetTiles != Vector2.Zero;

    internal void ResetDebugCamera()
    {
        DebugZOffset = 0;
        _debugCameraOffsetTiles = Vector2.Zero;
        _debugMapDirty = false;
    }

    internal void MarkDebugMapDirty() => _debugMapDirty = true;

    // ── Debug info (used as callbacks in Bootstrap) ─────────────────────────

    internal int GetPlayerLayer() => _sessionController.PlayerLayer;

    internal List<string> GetDebugLayerInfo()
    {
        var session = _sessionController.Session;
        var maxLayer = session.TotalLayers - 1;
        var currentLayer = _hud.DebugViewLayer >= 0 ? _hud.DebugViewLayer : GetPlayerLayer();
        var layerVariant = session.GetLayerTileVariant(currentLayer);
        var variantName = session.GetLayerTileVariantName(currentLayer);
        var map = session.LevelMaps[currentLayer];
        var tileCount = map is null ? 0 : map.Width * map.Height;
        var layerType = session.IsMapLayer(currentLayer) ? "Map" : "Rock";

        return new List<string>
        {
            $"View Layer: {currentLayer}/{maxLayer}",
            $"Type: {layerType}",
            $"Texture: {variantName} (#{layerVariant})",
            $"Tiles: {tileCount}"
        };
    }

    // ── Private helpers ─────────────────────────────────────────────────────

    private SamplerState TileSamplerState =>
        _renderState.Environment == ComponentRenderMode.FullGraphics
            ? SamplerState.LinearClamp
            : SamplerState.PointClamp;

    // ── Primary render entry point ───────────────────────────────────────────

    internal void Render(SpriteBatch sb)
    {
        var map = _world.Map;

        // When inspecting a different Z layer, build a separate density map for that slice
        if (DebugZOffset != 0)
        {
            if (_debugMap is null || _debugMap.Width != map.Width || _debugMap.Height != map.Height)
            {
                _debugMap = new DensityMap(map.Width, map.Height);
                _debugMapDirty = true;
            }
            if (_debugMapDirty)
            {
                _sessionController.BuildDebugMap(DebugZOffset, _debugMap);
                _debugMapDirty = false;
            }
            map = _debugMap;
        }

        var vp = Core.GraphicsDevice.Viewport;
        var viewW = vp.Width;
        var viewH = vp.Height;
        var mapWpx = map.Width * TileSize;
        var mapHpx = map.Height * TileSize;

        var playerCenterPx = new Vector2(
            _world.Player.X * TileSize,
            _world.Player.Y * TileSize);

        var desiredCam = playerCenterPx - new Vector2(viewW * 0.5f, viewH * 0.5f);

        // Only clamp camera in legacy (non-spatial) mode; spatial mode uses continuous camera.
        // Arena mode skips clamping so the room stays centred even when smaller than the viewport.
        if (_sessionController.Spatial is null && !_getIsArenaMode())
        {
            var maxCam = new Vector2(
                MathF.Max(0, mapWpx - viewW),
                MathF.Max(0, mapHpx - viewH));
            desiredCam.X = Math.Clamp(desiredCam.X, 0f, maxCam.X);
            desiredCam.Y = Math.Clamp(desiredCam.Y, 0f, maxCam.Y);
        }

        // In surface mode the player position includes a sub-tile fractional offset
        // that wraps when a tile grid boundary is crossed. Camera smoothing would lag
        // behind that wrap, causing a visible hitch every tile. Instant tracking lets
        // the position-wrap and tile-shift cancel out perfectly.
        var isSurfaceOrSpace = _sessionController.IsSurfaceMode || _sessionController.IsSpaceMode;
        if (isSurfaceOrSpace)
        {
            _cameraPx = desiredCam;
        }
        else if (_wasSurfaceOrSpace)
        {
            // Snap camera on the first frame after leaving surface/space mode
            // (e.g., entering underground) so the transition is seamless.
            _cameraPx = desiredCam;
        }
        else
        {
            var smoothing = 1f - MathF.Exp(-CameraSmoothing * Time.DeltaTime);
            _cameraPx = Vector2.Lerp(_cameraPx, desiredCam, smoothing);
        }

        _wasSurfaceOrSpace = isSurfaceOrSpace;

        // Snap camera to whole-pixel coordinates so that (int)(origin + worldCoord * TileSize)
        // truncates consistently for ALL items regardless of fractional world positions.
        // Without this, sub-pixel camera drift from Lerp smoothing causes floor items with
        // fractional tile coords (blood, limbs, parts) to jitter +/-1px independently each frame.
        _cameraPx = new Vector2(MathF.Round(_cameraPx.X), MathF.Round(_cameraPx.Y));

        var origin = -_cameraPx - _debugCameraOffsetTiles * TileSize;
        LastRenderOrigin = origin;

        _tickCreatureDrips(Time.DeltaTime, origin);
        _consumeHitBursts(origin);

        if (_sessionController.IsSpaceMode)
        {
            SpaceRenderer?.DrawSpaceView(sb, origin, _renderState.ShowPlayer && TileRenderer is not null
                ? (Action<SpriteBatch, Vector2>)TileRenderer.DrawPlayerSprite
                : null);
            return;
        }

        if (_hud.DebugViewLayer >= 0)
        {
            DrawLayerDebugView(sb, origin, _hud.DebugViewLayer);
            DebugOverlay?.DrawTileDurability(sb, origin, _hud.ShowCellDebug, _hud.DebugViewLayer);
            DrawMiningRaycastDebugOverlay(sb, origin);
            DrawSeveredLimbs(sb);
            DrawFloatingTexts(sb);
            DrawCompletionOverlay(sb);
            return;
        }

        var playerLayer = GetPlayerLayer();
        if (playerLayer > 0 && !(_renderState.ShowContourMask && Contour is not null))
        {
            DrawLayerDebugView(sb, origin, playerLayer);

            if (_renderState.ShowContours && Contour is not null)
            {
                sb.Begin(samplerState: SamplerState.PointClamp);
                Contour.Draw(sb, _world, origin, TileSize);
                sb.End();
            }

            if (_renderState.ShowPlayer)
            {
                var seg2 = _world.Player.Position.Segment;
                var segSize2 = _sessionController.Session.Config.SegmentSizeTiles;
                var dl2 = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                    (long)System.Math.Round(_sessionController.ZSlice * segSize2)) ?? 0;
                sb.Begin(samplerState: SamplerState.PointClamp);
                PickupHandler?.DrawDroppedLimbs(sb, origin, seg2.SegX, seg2.SegY, segSize2, dl2);
                TileRenderer?.DrawMonsters(sb, origin, SamplerState.PointClamp);
                TileRenderer?.DrawPlayerSprite(sb, origin);
                sb.End();
            }

            DebugOverlay?.DrawTileDurability(sb, origin, _hud.ShowCellDebug, _hud.DebugViewLayer);
            DrawMiningRaycastDebugOverlay(sb, origin);
            DrawSeveredLimbs(sb);
            DrawFloatingTexts(sb);
            DrawCompletionOverlay(sb);
            return;
        }

        if (_renderState.ShowContourMask && Contour is not null)
        {
            DrawContourMaskPath(sb, origin, map);
            DrawCompletionOverlay(sb);
            return;
        }

        DrawBasicTilePath(sb, origin, map);
        DrawCompletionOverlay(sb);
    }

    // ── Contour mask rendering path ──────────────────────────────────────────

    private void DrawContourMaskPath(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        var device = Core.GraphicsDevice;
        device.Clear(ClearOptions.Target | ClearOptions.Stencil, Color.Black, 0f, 0);

        var stencilWrite = new DepthStencilState
        {
            StencilEnable = true,
            StencilFunction = CompareFunction.Always,
            StencilPass = StencilOperation.Replace,
            ReferenceStencil = 1,
            StencilMask = 0xFF,
            StencilWriteMask = 0xFF,
            DepthBufferEnable = false
        };

        var stencilClear = new DepthStencilState
        {
            StencilEnable = true,
            StencilFunction = CompareFunction.Always,
            StencilPass = StencilOperation.Replace,
            ReferenceStencil = 0,
            StencilMask = 0xFF,
            StencilWriteMask = 0xFF,
            DepthBufferEnable = false
        };

        device.BlendState = BlendState.Opaque;
        device.RasterizerState = RasterizerState.CullNone;

        device.DepthStencilState = stencilWrite;
        Contour!.DrawStencilMask(_world, origin, TileSize, isExterior: true);

        device.DepthStencilState = stencilClear;
        Contour.DrawStencilMask(_world, origin, TileSize, isExterior: false);

        var stencilInside = new DepthStencilState
        {
            StencilEnable = true,
            StencilFunction = CompareFunction.Equal,
            StencilPass = StencilOperation.Keep,
            ReferenceStencil = 1,
            DepthBufferEnable = false
        };

        var stencilOutside = new DepthStencilState
        {
            StencilEnable = true,
            StencilFunction = CompareFunction.NotEqual,
            StencilPass = StencilOperation.Keep,
            ReferenceStencil = 1,
            DepthBufferEnable = false
        };

        if (_renderState.ShowFloor)
        {
            sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
            if (Px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var r = new Rectangle(
                        (int)(origin.X + (x * TileSize)),
                        (int)(origin.Y + (y * TileSize)),
                        (int)TileSize,
                        (int)TileSize);

                    var tex = FloorTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(Px, r, new Color(15, 15, 20));
                }
            }
            sb.End();
        }

        if (_renderState.ShowInteriorWalls)
        {
            sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
            if (Px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var isSolid = map.Sample(x, y) > 0;
                    if (!isSolid)
                        continue;

                    var r = new Rectangle(
                        (int)(origin.X + (x * TileSize)),
                        (int)(origin.Y + (y * TileSize)),
                        (int)TileSize,
                        (int)TileSize);

                    var tex = WallTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(Px, r, new Color(35, 35, 45));
                }
            }
            sb.End();
        }

        if (_renderState.ShowExteriorWalls)
        {
            sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilOutside);
            if (Px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var r = new Rectangle(
                        (int)(origin.X + (x * TileSize)),
                        (int)(origin.Y + (y * TileSize)),
                        (int)TileSize,
                        (int)TileSize);

                    var tex = WallTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(Px, r, new Color(35, 35, 45));
                }
            }
            sb.End();
        }

        if (_renderState.ShowDistanceField && Px is not null)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            const float maxDist = 3f;
            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var cx = x + 0.5f;
                var cy = y + 0.5f;
                var dist = _world.GetDistanceToWall(cx, cy);
                var t = Math.Clamp(1f - (dist / maxDist), 0f, 1f);
                if (t <= 0f)
                    continue;

                var r = new Rectangle(
                    (int)(origin.X + (x * TileSize)),
                    (int)(origin.Y + (y * TileSize)),
                    (int)TileSize,
                    (int)TileSize);

                sb.Draw(Px, r, new Color(1f, 0f, 0f, t * 0.6f));
            }
            sb.End();
        }

        TileRenderer?.DrawFloorHoles(sb, origin, GetPlayerLayer(), stencilInside);

        if (_sessionController.IsUndergroundMode)
            DoorHandler?.DrawDoorInstances(sb, origin);

        if (_renderState.ShowPlayer)
        {
            DrawFloorChunksAndPlayerInOrder(
                drawFloorChunks: () =>
                {
                    if (PickupHandler is null) return;
                    var dlSeg = _world.Player.Position.Segment;
                    var dlSegSize = _sessionController.Session.Config.SegmentSizeTiles;
                    var dlDepth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                        (long)System.Math.Round(_sessionController.ZSlice * dlSegSize)) ?? 0;
                    sb.Begin(samplerState: SamplerState.PointClamp);
                    PickupHandler.DrawFloorChunks(sb, origin);
                    PickupHandler.DrawDroppedLimbs(sb, origin, dlSeg.SegX, dlSeg.SegY, dlSegSize, dlDepth);
                    sb.End();
                },
                drawPlayerPass: () =>
                {
                    sb.Begin(samplerState: SamplerState.PointClamp);
                    TileRenderer?.DrawMonsters(sb, origin, SamplerState.PointClamp);
                    TileRenderer?.DrawPlayerSprite(sb, origin);
                    TileRenderer?.DrawRemotePlayers(sb, origin);
                    sb.End();
                });
        }

        device.DepthStencilState = DepthStencilState.None;

        if (_renderState.ShowContours)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            Contour.Draw(sb, _world, origin, TileSize);
            sb.End();
        }

        DebugOverlay?.DrawCollisionDebug(sb, origin, _renderState.Collision != ComponentRenderMode.Invisible,
            _renderState.Collision != ComponentRenderMode.Invisible && _renderState.ShowCollisionDiagnostics);
        DebugOverlay?.DrawLosDebug(sb, origin, _renderState.Los != ComponentRenderMode.Invisible);
        DebugOverlay?.DrawTileDurability(sb, origin, _hud.ShowCellDebug, _hud.DebugViewLayer);
    }

    // ── Basic tile rendering path ─────────────────────────────────────────────

    private void DrawBasicTilePath(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        // Skip neighbor rendering in surface mode — neighbors have non-projected density maps
        if (!_sessionController.IsSurfaceMode)
            TileRenderer?.DrawNeighborSegments(sb, origin);

        // In celestial body mode (no dungeon layout), use rock texture for all tiles
        var rockMode = _sessionController.Session.Layout is null && _sessionController.Spatial is not null;
        var surfaceTiles = _sessionController.SurfaceTileTypes;
        var underground = _sessionController.IsUndergroundMode;

        // Render transparent depth layers showing the sphere curving away
        // (only in cross-section mode, not surface or underground mode)
        if (rockMode && !_sessionController.IsSurfaceMode && !underground)
            TileRenderer?.DrawSphereDepthLayers(sb, origin);

        // Draw departure transition layers (stars + planet disc) behind the fading surface tiles
        if (_sessionController.IsSurfaceMode && _sessionController.SurfaceAltitude > 0)
            SpaceRenderer?.DrawDepartureTransition(sb);

        sb.Begin(samplerState: TileSamplerState);

        // Compute altitude-based opacity so surface fades as the player flies up
        var altitudeOpacity = 1f;
        if (_sessionController.IsSurfaceMode && _sessionController.SurfaceAltitude > 0)
        {
            const float maxFadeAltitude = 10f;
            altitudeOpacity = Math.Max(0f, 1f - (float)(_sessionController.SurfaceAltitude / maxFadeAltitude));
        }
        var tint = Color.White * altitudeOpacity;

        if (Px is not null)
        {
            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var density = map.Sample(x, y);
                var solid = density > 0;

                if (underground)
                {
                    var tileType = map.SampleType(x, y);
                    if (tileType == VoxelTileType.OutsideSphere)
                        continue;

                    var r = new Rectangle(
                        (int)(origin.X + (x * TileSize)),
                        (int)(origin.Y + (y * TileSize)),
                        (int)TileSize,
                        (int)TileSize);

                    // Game graphics mode: textured tiles instead of debug colours
                    if (_renderState.Environment == ComponentRenderMode.FullGraphics && DungeonTextures is not null && DungeonTextures.IsLoaded)
                    {
                        TileRenderer?.DrawUndergroundGameTile(sb, map, x, y, r, tileType, _world.Player.Position.Segment, TileSize);
                        continue;
                    }

                    // Stairs get a dedicated texture with rotation and subtype tint
                    if (tileType == VoxelTileType.Stairs)
                    {
                        TileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), map.SampleMarker(x, y));
                        continue;
                    }

                    // Stair-related junctions: use the stair texture with the
                    // appropriate subtype tint instead of a flat colour block.
                    if (tileType == VoxelTileType.JunctionEntrance)
                    {
                        TileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), (byte)6);
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionStairs)
                    {
                        // Could be CorridorToStairsTop (4) or CorridorToStairsBottom (8);
                        // use the marker stored on the tile for the correct tint.
                        TileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), map.SampleMarker(x, y));
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionRoomStairs)
                    {
                        TileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), (byte)7);
                        continue;
                    }

                    var tileColor = TileRenderer is not null
                        ? TileRenderer.GetVoxelTileDebugColor(tileType, map, x, y)
                        : new Color(50, 50, 50);
                    sb.Draw(Px, r, tileColor);

                    if (tileType == VoxelTileType.Shaft && Font is not null)
                    {
                        var arrow = "v";
                        var arrowSize = Font.MeasureString(arrow);
                        var arrowScale = (TileSize * 0.5f) / Math.Max(arrowSize.X, arrowSize.Y);
                        var scaledSize = arrowSize * arrowScale;
                        var arrowPos = new Vector2(
                            r.X + (r.Width - scaledSize.X) * 0.5f,
                            r.Y + (r.Height - scaledSize.Y) * 0.5f);
                        sb.DrawString(Font, arrow, arrowPos + Vector2.One, Color.Black * 0.5f,
                            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                        sb.DrawString(Font, arrow, arrowPos, Color.White * 0.7f,
                            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                    }

                    var tileMarker = map.SampleMarker(x, y);
                    if (tileMarker == 1 && Font is not null)
                    {
                        TileRenderer?.DrawDirectionArrow(sb, r, map.SampleDirection(x, y));
                    }
                    else if (tileMarker >= 2 && tileMarker <= 3 && Px is not null)
                    {
                        var mSize = Math.Max(2, (int)(TileSize * 0.2f));
                        var mRect = new Rectangle(
                            r.X + (r.Width - mSize) / 2,
                            r.Y + (r.Height - mSize) / 2,
                            mSize, mSize);
                        sb.Draw(Px, mRect, tileMarker == 2 ? Color.Black : Color.LightGray);
                    }
                    {
                        var jEdgeSides = DungeonTileRenderer.JunctionConnectedSides(tileType, map.SampleDirection(x, y));
                        if (jEdgeSides != 0) TileRenderer?.DrawEdgeLines(sb, r, jEdgeSides);
                    }
                    continue;
                }

                // In rockMode, solid tiles are void (outside sphere) — don't render them
                if (rockMode && solid)
                    continue;

                if (solid && !_renderState.ShowExteriorWalls)
                    continue;
                if (!solid && !_renderState.ShowFloor)
                    continue;

                var rect = new Rectangle(
                    (int)(origin.X + (x * TileSize)),
                    (int)(origin.Y + (y * TileSize)),
                    (int)TileSize,
                    (int)TileSize);

                Texture2D? tex2;
                if (rockMode && surfaceTiles is not null && !solid && surfaceTiles[y, x] == 2 && SnowTex is not null)
                    tex2 = SnowTex;
                else if (rockMode && surfaceTiles is not null && !solid && surfaceTiles[y, x] == 1 && GrassTex is not null)
                    tex2 = GrassTex;
                else
                    tex2 = (solid || rockMode) ? WallTex : FloorTex;

                if (tex2 is not null)
                    sb.Draw(tex2, rect, tint);
                else
                    sb.Draw(Px, rect, (solid ? new Color(35, 35, 45) : new Color(15, 15, 20)) * altitudeOpacity);

                // Draw surface dungeon entries as stairs entrance graphic
                if (!solid
                    && _sessionController.SurfaceEntryOverlay is { } entryOverlay
                    && y < entryOverlay.GetLength(0) && x < entryOverlay.GetLength(1)
                    && entryOverlay[y, x])
                {
                    var entranceTex = StairsEntranceTex ?? Px;
                    if (entranceTex is not null)
                        sb.Draw(entranceTex, rect, Color.White * altitudeOpacity);
                }
                // Highlight other dug surface areas with gold overlay (non-entry digs)
                else if (!solid && Px is not null
                    && _sessionController.SurfaceDugOverlay is { } dugOverlay
                    && y < dugOverlay.GetLength(0) && x < dugOverlay.GetLength(1)
                    && dugOverlay[y, x])
                {
                    sb.Draw(Px, rect, new Color(255, 200, 30, 200) * altitudeOpacity);
                }
            }

            DrawFloorChunksAndPlayerInOrder(
                drawFloorChunks: () =>
                {
                    if (PickupHandler is null) return;
                    var limbSeg = _world.Player.Position.Segment;
                    var limbSegSize = _sessionController.Session.Config.SegmentSizeTiles;
                    var limbDepth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                        (long)System.Math.Round(_sessionController.ZSlice * limbSegSize)) ?? 0;
                    PickupHandler.DrawFloorChunks(sb, origin);
                    PickupHandler.DrawDroppedLimbs(sb, origin, limbSeg.SegX, limbSeg.SegY, limbSegSize, limbDepth);
                },
                drawPlayerPass: () =>
                {
                    if (!_renderState.ShowPlayer) return;
                    TileRenderer?.DrawMonsters(sb, origin, TileSamplerState);
                    TileRenderer?.DrawPlayerSprite(sb, origin);
                    TileRenderer?.DrawRemotePlayers(sb, origin);
                });
        }

        sb.End();

        if (underground)
        {
            TileRenderer?.DrawFloorHoles(sb, origin, GetPlayerLayer());
            DoorHandler?.DrawDoorInstances(sb, origin);
        }

        if (_renderState.ShowContours && Contour is not null)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            Contour.Draw(sb, _world, origin, TileSize);
            sb.End();
        }

        DebugOverlay?.DrawCollisionDebug(sb, origin, _renderState.Collision != ComponentRenderMode.Invisible,
            _renderState.Collision != ComponentRenderMode.Invisible && _renderState.ShowCollisionDiagnostics);
        DebugOverlay?.DrawLosDebug(sb, origin, _renderState.Los != ComponentRenderMode.Invisible);
        DebugOverlay?.DrawTileDurability(sb, origin, _hud.ShowCellDebug, _hud.DebugViewLayer);

        if (underground)
        {
            if (_renderState.Environment != ComponentRenderMode.FullGraphics)
                DebugOverlay?.DrawStructureHoverOutline(sb, origin, map, HoverTile);
            DebugOverlay?.DrawStructureInfoPanel(sb, map, HoverTile);
            if (_renderState.Environment != ComponentRenderMode.FullGraphics)
                DebugOverlay?.DrawTileLegend(sb);
        }

        if (_renderState.ShowTileCoords)
        {
            DebugOverlay?.DrawSegmentLabels(sb, origin);
            DebugOverlay?.DrawTileCoordinates(sb, origin, map);
        }

        DrawMiningRaycastDebugOverlay(sb, origin);
        DrawSeveredLimbs(sb);
        DrawFloatingTexts(sb);
    }

    // ── Layer and debug view ──────────────────────────────────────────────────

    private void DrawLayerDebugView(SpriteBatch sb, Vector2 origin, int layerDepth)
    {
        var session = _sessionController.Session;
        var maxLayer = session.TotalLayers - 1;
        var clampedLayer = Math.Clamp(layerDepth, 0, maxLayer);

        if (!session.GeneratedLayers[clampedLayer])
            session.GenerateLayer(clampedLayer);

        var map = session.LevelMaps[clampedLayer];
        if (map is null)
            return;

        var isMapLayer = session.IsMapLayer(clampedLayer);
        var layerVariant = session.GetLayerTileVariant(clampedLayer);
        var floorTex = isMapLayer
            ? (TileVariants[layerVariant] ?? FloorTex ?? WallTex)
            : (BrokenRockStages[3] ?? WallTex ?? FloorTex);
        var wallTex = WallTex ?? FloorTex;

        TileRenderer?.DrawNeighborSegments(sb, origin);

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            var solid = map.Sample(x, y) > 0f;
            var tex = solid ? wallTex : floorTex;
            if (!solid && session.TileLayer.TryGetTile(x, y, clampedLayer, out var overrideTile) && overrideTile.ObjectType == "BrokenRock")
                tex = BrokenRockStages[3] ?? wallTex;
            if (tex is null)
                continue;

            var r = new Rectangle(
                (int)(origin.X + (x * TileSize)),
                (int)(origin.Y + (y * TileSize)),
                (int)TileSize,
                (int)TileSize);

            sb.Draw(tex, r, Color.White);
        }
        sb.End();
    }

    // ── Overlay and particle rendering helpers ───────────────────────────────

    private void DrawFloatingTexts(SpriteBatch sb) => _floatingTextMgr.Draw(sb);

    private void DrawMiningRaycastDebugOverlay(SpriteBatch sb, Vector2 origin)
    {
        if (!_sessionController.IsUndergroundMode || Px is null || MiningHandler is null || !MiningHandler.ShowRaycastDebug)
            return;

        sb.Begin(samplerState: SamplerState.PointClamp);
        MiningHandler.DrawRaycastDebug(sb, Px, origin, TileSize);
        sb.End();
    }

    private void DrawSeveredLimbs(SpriteBatch sb)
    {
        if (_severedLimbMgr.Projectiles.Count == 0)
            return;

        sb.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp);
        _severedLimbMgr.Draw(sb, _renderState.IsCreatureDebugMode);
        sb.End();
    }

    private void DrawCompletionOverlay(SpriteBatch sb)
    {
        DrawSwingModeOverlay(sb);

        if (_hud.CompletionOverlayTimer <= 0f || Font is null)
            return;

        var alpha = _hud.CompletionOverlayTimer <= DungeonHudController.CompletionFadeStart
            ? _hud.CompletionOverlayTimer / DungeonHudController.CompletionFadeStart
            : 1f;

        var text = "Dungeon Completed!";
        var size = Font.MeasureString(text);
        var scale = 3f;
        var vp = Core.GraphicsDevice.Viewport;
        var pos = new Vector2(
            (vp.Width - size.X * scale) * 0.5f,
            (vp.Height - size.Y * scale) * 0.5f);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.DrawString(Font, text, pos + Vector2.One * 2f, Color.Black * alpha * 0.5f,
            0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.DrawString(Font, text, pos, Color.LimeGreen * alpha,
            0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.End();
    }

    private void DrawSwingModeOverlay(SpriteBatch sb)
    {
        if (Font is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        var weaponName = "Unarmed";
        if (character?.MainHandItemId is { } weaponId)
        {
            var item = _characterService.GetItem(weaponId);
            if (!string.IsNullOrWhiteSpace(item?.Name))
                weaponName = item.Name;
        }

        var swingText = _getSwingHudLabel();
        var miningDebug = MiningHandler?.ShowRaycastDebug == true ? "  MiningRays: ON" : string.Empty;
        var miningDetail = MiningHandler?.GetMiningDebugSummary() ?? string.Empty;
        var text = $"Weapon: {weaponName}  Swing: {swingText}{miningDebug}{miningDetail}";
        var size = Font.MeasureString(text);
        var vp = Core.GraphicsDevice.Viewport;
        var pos = new Vector2(ComputeCenteredHudTextX(vp.Width, size.X), SwingHudTopMarginPixels);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.DrawString(Font, text, pos + Vector2.One, Color.Black * 0.6f);
        sb.DrawString(Font, text, pos, Color.LightCyan);
        sb.End();
    }
}

