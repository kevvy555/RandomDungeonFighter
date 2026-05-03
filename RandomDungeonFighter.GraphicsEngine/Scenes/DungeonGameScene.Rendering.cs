using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Primary render entry point
    // -----------------------------------------------------------------------

    internal void RenderDungeon(SpriteBatch sb)
    {
        EnsureLoadedContent();

        var map = _world.Map;

        // When inspecting a different Z layer, build a separate density map for that slice
        if (_debugZOffset != 0)
        {
            if (_debugMap is null || _debugMap.Width != map.Width || _debugMap.Height != map.Height)
            {
                _debugMap = new DensityMap(map.Width, map.Height);
                _debugMapDirty = true;
            }
            if (_debugMapDirty)
            {
                _sessionController.BuildDebugMap(_debugZOffset, _debugMap);
                _debugMapDirty = false;
            }
            map = _debugMap;
        }

        var vp = Core.GraphicsDevice.Viewport;

        var viewW = vp.Width;
        var viewH = vp.Height;
        var mapWpx = map.Width * _tileSize;
        var mapHpx = map.Height * _tileSize;

        var playerCenterPx = new Vector2(
            _world.Player.X * _tileSize,
            _world.Player.Y * _tileSize);

        var desiredCam = playerCenterPx - new Vector2(viewW * 0.5f, viewH * 0.5f);

        // Only clamp camera in legacy (non-spatial) mode; spatial mode uses continuous camera.
        // Arena mode skips clamping so the room stays centred even when smaller than the viewport.
        if (_sessionController.Spatial is null && !IsArenaMode)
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

        // Snap camera to whole-pixel coordinates so that (int)(origin + worldCoord * tileSize)
        // truncates consistently for ALL items regardless of fractional world positions.
        // Without this, sub-pixel camera drift from Lerp smoothing causes floor items with
        // fractional tile coords (blood, limbs, parts) to jitter ±1px independently each frame.
        _cameraPx = new Vector2(MathF.Round(_cameraPx.X), MathF.Round(_cameraPx.Y));

        var origin = -_cameraPx - _debugCameraOffsetTiles * _tileSize;

        TickCreatureDrips(Time.DeltaTime, origin);
        ConsumeHitBursts(origin);

        if (_sessionController.IsSpaceMode)
        {
            _spaceRenderer?.DrawSpaceView(sb, origin, _renderState.ShowPlayer && _tileRenderer is not null
                ? (Action<SpriteBatch, Vector2>)_tileRenderer.DrawPlayerSprite
                : null);
            return;
        }

        if (_debugViewLayer >= 0)
        {
            DrawLayerDebugView(sb, origin, _debugViewLayer);
            _debugOverlay?.DrawTileDurability(sb, origin, _showCellDebug, _debugViewLayer);
            DrawSeveredLimbs(sb);
            DrawFloatingTexts(sb);
            DrawCompletionOverlay(sb);
            return;
        }

        var playerLayer = GetPlayerLayer();
        if (playerLayer > 0 && !(_renderState.ShowContourMask && _contour is not null))
        {
            DrawLayerDebugView(sb, origin, playerLayer);

            if (_renderState.ShowContours && _contour is not null)
            {
                sb.Begin(samplerState: SamplerState.PointClamp);
                _contour.Draw(sb, _world, origin, _tileSize);
                sb.End();
            }

            if (_renderState.ShowPlayer)
            {
                var seg2 = _world.Player.Position.Segment;
                var segSize2 = _sessionController.Session.Config.SegmentSizeTiles;
                var dl2 = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                    (long)System.Math.Round(_sessionController.ZSlice * segSize2)) ?? 0;
                sb.Begin(samplerState: SamplerState.PointClamp);
                _tileRenderer?.DrawMonsters(sb, origin, SamplerState.PointClamp);
                _tileRenderer?.DrawPlayerSprite(sb, origin);
                _pickupHandler?.DrawDroppedLimbs(sb, origin, seg2.SegX, seg2.SegY, segSize2, dl2);
                sb.End();
            }

            _debugOverlay?.DrawTileDurability(sb, origin, _showCellDebug, _debugViewLayer);
            DrawSeveredLimbs(sb);
            DrawFloatingTexts(sb);
            DrawCompletionOverlay(sb);
            return;
        }

        if (_renderState.ShowContourMask && _contour is not null)
        {
            DrawContourMaskPath(sb, origin, map);
            DrawCompletionOverlay(sb);
            return;
        }

        DrawBasicTilePath(sb, origin, map);
        DrawCompletionOverlay(sb);
    }

    // -----------------------------------------------------------------------
    //  Contour mask rendering path
    // -----------------------------------------------------------------------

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
        _contour!.DrawStencilMask(_world, origin, _tileSize, isExterior: true);

        device.DepthStencilState = stencilClear;
        _contour.DrawStencilMask(_world, origin, _tileSize, isExterior: false);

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
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _floorTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(_px, r, new Color(15, 15, 20));
                }
            }
            sb.End();
        }

        if (_renderState.ShowInteriorWalls)
        {
            sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var isSolid = map.Sample(x, y) > 0;
                    if (!isSolid)
                        continue;

                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _wallTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(_px, r, new Color(35, 35, 45));
                }
            }
            sb.End();
        }

        if (_renderState.ShowExteriorWalls)
        {
            sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilOutside);
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _wallTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(_px, r, new Color(35, 35, 45));
                }
            }
            sb.End();
        }

        if (_renderState.ShowDistanceField && _px is not null)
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
                    (int)(origin.X + (x * _tileSize)),
                    (int)(origin.Y + (y * _tileSize)),
                    (int)_tileSize,
                    (int)_tileSize);

                sb.Draw(_px, r, new Color(1f, 0f, 0f, t * 0.6f));
            }
            sb.End();
        }

        _tileRenderer?.DrawFloorHoles(sb, origin, GetPlayerLayer(), stencilInside);

        if (_sessionController.IsUndergroundMode)
            _doorHandler?.DrawDoorInstances(sb, origin);

        if (_renderState.ShowPlayer)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            _tileRenderer?.DrawMonsters(sb, origin, SamplerState.PointClamp);
            _tileRenderer?.DrawPlayerSprite(sb, origin);
            _tileRenderer?.DrawRemotePlayers(sb, origin);
            sb.End();
            if (_pickupHandler is not null)
            {
                var dlSeg = _world.Player.Position.Segment;
                var dlSegSize = _sessionController.Session.Config.SegmentSizeTiles;
                var dlDepth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                    (long)System.Math.Round(_sessionController.ZSlice * dlSegSize)) ?? 0;
                sb.Begin(samplerState: SamplerState.PointClamp);
                _pickupHandler.DrawDroppedLimbs(sb, origin, dlSeg.SegX, dlSeg.SegY, dlSegSize, dlDepth);
                _pickupHandler.DrawFloorChunks(sb, origin);
                sb.End();
            }
        }

        device.DepthStencilState = DepthStencilState.None;

        if (_renderState.ShowContours)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            _contour.Draw(sb, _world, origin, _tileSize);
            sb.End();
        }

        _debugOverlay?.DrawCollisionDebug(sb, origin, _renderState.Collision != ComponentRenderMode.Invisible,
            _renderState.Collision != ComponentRenderMode.Invisible && _renderState.ShowCollisionDiagnostics);
        _debugOverlay?.DrawLosDebug(sb, origin, _renderState.Los != ComponentRenderMode.Invisible);
        _debugOverlay?.DrawTileDurability(sb, origin, _showCellDebug, _debugViewLayer);
    }

    // -----------------------------------------------------------------------
    //  Basic tile rendering path
    // -----------------------------------------------------------------------

    private void DrawBasicTilePath(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        // Skip neighbor rendering in surface mode — neighbors have non-projected density maps
        if (!_sessionController.IsSurfaceMode)
            _tileRenderer?.DrawNeighborSegments(sb, origin);

        // In celestial body mode (no dungeon layout), use rock texture for all tiles
        var rockMode = _sessionController.Session.Layout is null && _sessionController.Spatial is not null;
        var surfaceTiles = _sessionController.SurfaceTileTypes;
        var underground = _sessionController.IsUndergroundMode;

        // Render transparent depth layers showing the sphere curving away
        // (only in cross-section mode, not surface or underground mode)
        if (rockMode && !_sessionController.IsSurfaceMode && !underground)
            _tileRenderer?.DrawSphereDepthLayers(sb, origin);

        // Draw departure transition layers (stars + planet disc) behind the fading surface tiles
        if (_sessionController.IsSurfaceMode && _sessionController.SurfaceAltitude > 0)
            _spaceRenderer?.DrawDepartureTransition(sb);

        sb.Begin(samplerState: TileSamplerState);

        // Compute altitude-based opacity so surface fades as the player flies up
        var altitudeOpacity = 1f;
        if (_sessionController.IsSurfaceMode && _sessionController.SurfaceAltitude > 0)
        {
            const float maxFadeAltitude = 10f;
            altitudeOpacity = Math.Max(0f, 1f - (float)(_sessionController.SurfaceAltitude / maxFadeAltitude));
        }
        var tint = Color.White * altitudeOpacity;

        if (_px is not null)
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
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    // Game graphics mode: textured tiles instead of debug colours
                    if (_renderState.Environment == ComponentRenderMode.FullGraphics && _dungeonTextures is not null && _dungeonTextures.IsLoaded)
                    {
                        _tileRenderer?.DrawUndergroundGameTile(sb, map, x, y, r, tileType, _world.Player.Position.Segment, _tileSize);
                        continue;
                    }

                    // Stairs get a dedicated texture with rotation and subtype tint
                    if (tileType == VoxelTileType.Stairs)
                    {
                        _tileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), map.SampleMarker(x, y));
                        continue;
                    }

                    // Stair-related junctions: use the stair texture with the
                    // appropriate subtype tint instead of a flat colour block.
                    if (tileType == VoxelTileType.JunctionEntrance)
                    {
                        _tileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), (byte)6);
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionStairs)
                    {
                        // Could be CorridorToStairsTop (4) or CorridorToStairsBottom (8);
                        // use the marker stored on the tile for the correct tint.
                        _tileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), map.SampleMarker(x, y));
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionRoomStairs)
                    {
                        _tileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), (byte)7);
                        continue;
                    }

                    var tileColor = _tileRenderer is not null
                        ? _tileRenderer.GetVoxelTileDebugColor(tileType, map, x, y)
                        : new Color(50, 50, 50);
                    sb.Draw(_px, r, tileColor);

                    if (tileType == VoxelTileType.Shaft && _font is not null)
                    {
                        var arrow = "v";
                        var arrowSize = _font.MeasureString(arrow);
                        var arrowScale = (_tileSize * 0.5f) / Math.Max(arrowSize.X, arrowSize.Y);
                        var scaledSize = arrowSize * arrowScale;
                        var arrowPos = new Vector2(
                            r.X + (r.Width - scaledSize.X) * 0.5f,
                            r.Y + (r.Height - scaledSize.Y) * 0.5f);
                        sb.DrawString(_font, arrow, arrowPos + Vector2.One, Color.Black * 0.5f,
                            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                        sb.DrawString(_font, arrow, arrowPos, Color.White * 0.7f,
                            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                    }

                    var tileMarker = map.SampleMarker(x, y);
                    if (tileMarker == 1 && _font is not null)
                    {
                        _tileRenderer?.DrawDirectionArrow(sb, r, map.SampleDirection(x, y));
                    }
                    else if (tileMarker >= 2 && tileMarker <= 3 && _px is not null)
                    {
                        var mSize = Math.Max(2, (int)(_tileSize * 0.2f));
                        var mRect = new Rectangle(
                            r.X + (r.Width - mSize) / 2,
                            r.Y + (r.Height - mSize) / 2,
                            mSize, mSize);
                        sb.Draw(_px, mRect, tileMarker == 2 ? Color.Black : Color.LightGray);
                    }
                    {
                        var jEdgeSides = DungeonTileRenderer.JunctionConnectedSides(tileType, map.SampleDirection(x, y));
                        if (jEdgeSides != 0) _tileRenderer?.DrawEdgeLines(sb, r, jEdgeSides);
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
                    (int)(origin.X + (x * _tileSize)),
                    (int)(origin.Y + (y * _tileSize)),
                    (int)_tileSize,
                    (int)_tileSize);

                Texture2D? tex2;
                if (rockMode && surfaceTiles is not null && !solid && surfaceTiles[y, x] == 2 && _snowTex is not null)
                    tex2 = _snowTex;
                else if (rockMode && surfaceTiles is not null && !solid && surfaceTiles[y, x] == 1 && _grassTex is not null)
                    tex2 = _grassTex;
                else
                    tex2 = (solid || rockMode) ? _wallTex : _floorTex;

                if (tex2 is not null)
                    sb.Draw(tex2, rect, tint);
                else
                    sb.Draw(_px, rect, (solid ? new Color(35, 35, 45) : new Color(15, 15, 20)) * altitudeOpacity);

                // Draw surface dungeon entries as stairs entrance graphic
                if (!solid
                    && _sessionController.SurfaceEntryOverlay is { } entryOverlay
                    && y < entryOverlay.GetLength(0) && x < entryOverlay.GetLength(1)
                    && entryOverlay[y, x])
                {
                    var entranceTex = _stairsEntranceTex ?? _px;
                    if (entranceTex is not null)
                        sb.Draw(entranceTex, rect, Color.White * altitudeOpacity);
                }
                // Highlight other dug surface areas with gold overlay (non-entry digs)
                else if (!solid && _px is not null
                    && _sessionController.SurfaceDugOverlay is { } dugOverlay
                    && y < dugOverlay.GetLength(0) && x < dugOverlay.GetLength(1)
                    && dugOverlay[y, x])
                {
                    sb.Draw(_px, rect, new Color(255, 200, 30, 200) * altitudeOpacity);
                }
            }

            if (_renderState.ShowPlayer)
            {
                _tileRenderer?.DrawMonsters(sb, origin, TileSamplerState);
                _tileRenderer?.DrawPlayerSprite(sb, origin);
                _tileRenderer?.DrawRemotePlayers(sb, origin);
            }

            var limbSeg = _world.Player.Position.Segment;
            var limbSegSize = _sessionController.Session.Config.SegmentSizeTiles;
            var limbDepth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                (long)System.Math.Round(_sessionController.ZSlice * limbSegSize)) ?? 0;
            _pickupHandler?.DrawDroppedLimbs(sb, origin, limbSeg.SegX, limbSeg.SegY, limbSegSize, limbDepth);
            _pickupHandler?.DrawFloorChunks(sb, origin);
        }

        sb.End();

        if (underground)
        {
            _tileRenderer?.DrawFloorHoles(sb, origin, GetPlayerLayer());
            _doorHandler?.DrawDoorInstances(sb, origin);
        }

        if (_renderState.ShowContours && _contour is not null)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            _contour.Draw(sb, _world, origin, _tileSize);
            sb.End();
        }

        _debugOverlay?.DrawCollisionDebug(sb, origin, _renderState.Collision != ComponentRenderMode.Invisible,
            _renderState.Collision != ComponentRenderMode.Invisible && _renderState.ShowCollisionDiagnostics);
        _debugOverlay?.DrawLosDebug(sb, origin, _renderState.Los != ComponentRenderMode.Invisible);
        _debugOverlay?.DrawTileDurability(sb, origin, _showCellDebug, _debugViewLayer);

        if (underground)
        {
            if (_renderState.Environment != ComponentRenderMode.FullGraphics)
                _debugOverlay?.DrawStructureHoverOutline(sb, origin, map, _hoverTile);
            _debugOverlay?.DrawStructureInfoPanel(sb, map, _hoverTile);
            if (_renderState.Environment != ComponentRenderMode.FullGraphics)
                _debugOverlay?.DrawTileLegend(sb);
        }

        if (_renderState.ShowTileCoords)
        {
            _debugOverlay?.DrawSegmentLabels(sb, origin);
            _debugOverlay?.DrawTileCoordinates(sb, origin, map);
        }

        DrawSeveredLimbs(sb);
        DrawFloatingTexts(sb);
    }

    // -----------------------------------------------------------------------
    //  Overlay and particle rendering helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// Draws active floating damage text on screen.
    /// </summary>
    private void DrawFloatingTexts(SpriteBatch sb) => _floatingTextMgr.Draw(sb);

    /// <summary>
    /// Draws active severed limb projectiles on screen.
    /// </summary>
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

        if (_completionOverlayTimer <= 0f || _font is null)
            return;

        var alpha = _completionOverlayTimer <= CompletionFadeStart
            ? _completionOverlayTimer / CompletionFadeStart
            : 1f;

        var text = "Dungeon Completed!";
        var size = _font.MeasureString(text);
        var scale = 3f;
        var vp = Core.GraphicsDevice.Viewport;
        var pos = new Vector2(
            (vp.Width - size.X * scale) * 0.5f,
            (vp.Height - size.Y * scale) * 0.5f);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.DrawString(_font, text, pos + Vector2.One * 2f, Color.Black * alpha * 0.5f,
            0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.DrawString(_font, text, pos, Color.LimeGreen * alpha,
            0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.End();
    }

    private void DrawSwingModeOverlay(SpriteBatch sb)
    {
        if (_font is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        var weaponName = "Unarmed";
        if (character?.MainHandItemId is { } weaponId)
        {
            var item = _characterService.GetItem(weaponId);
            if (!string.IsNullOrWhiteSpace(item?.Name))
                weaponName = item.Name;
        }

        var swingText = _playerSelectedAttackId switch
        {
            AttackId.Side => "Side",
            AttackId.Whirl => "Whirl",
            _ => "Forward"
        };
        var text = $"Weapon: {weaponName}  Swing: {swingText}";
        var pos = new Vector2(20f, 20f);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.DrawString(_font, text, pos + Vector2.One, Color.Black * 0.6f);
        sb.DrawString(_font, text, pos, Color.LightCyan);
        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Layer and debug view helpers
    // -----------------------------------------------------------------------

    private int GetPlayerLayer()
    {
        return _sessionController.PlayerLayer;
    }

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
            ? (_tileVariants[layerVariant] ?? _floorTex ?? _wallTex)
            : (_brokenRockStages[3] ?? _wallTex ?? _floorTex);
        var wallTex = _wallTex ?? _floorTex;

        _tileRenderer?.DrawNeighborSegments(sb, origin);

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            var solid = map.Sample(x, y) > 0f;
            var tex = solid ? wallTex : floorTex;
            if (!solid && session.TileLayer.TryGetTile(x, y, clampedLayer, out var overrideTile) && overrideTile.ObjectType == "BrokenRock")
                tex = _brokenRockStages[3] ?? wallTex;
            if (tex is null)
                continue;

            var r = new Rectangle(
                (int)(origin.X + (x * _tileSize)),
                (int)(origin.Y + (y * _tileSize)),
                (int)_tileSize,
                (int)_tileSize);

            sb.Draw(tex, r, Color.White);
        }
        sb.End();
    }

    private List<string> GetDebugLayerInfo()
    {
        var session = _sessionController.Session;
        var maxLayer = session.TotalLayers - 1;
        var currentLayer = _debugViewLayer >= 0 ? _debugViewLayer : GetPlayerLayer();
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
}
