using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using System;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Handles all door rendering (DrawDoorInstances) and door interaction
/// (click-to-open/close/unlock, attack/destroy). Pure presentation + interaction —
/// no tile or monster rendering.
/// </summary>
internal sealed class DoorInteractionHandler
{
    private readonly GameSessionController _sessionController;
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore? _definitionStore;
    private readonly FloatingTextManager _floatingTextMgr;
    private readonly MiningSwingHandler? _miningHandler;
    private readonly SoundService? _soundService;

    // Textures needed for door rendering (may be null if not loaded yet)
    private readonly Func<float> _getTileSize;
    private readonly Func<Vector2> _getCameraPx;
    private readonly Func<bool> _getUseGameGraphics;
    private readonly Func<Texture2D?> _getPx;
    private readonly Func<Texture2D?> _getDoorTex;

    public DoorInteractionHandler(
        GameSessionController sessionController,
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        FloatingTextManager floatingTextMgr,
        MiningSwingHandler? miningHandler,
        SoundService? soundService,
        Func<float> getTileSize,
        Func<Vector2> getCameraPx,
        Func<bool> getUseGameGraphics,
        Func<Texture2D?> getPx,
        Func<Texture2D?> getDoorTex)
    {
        _sessionController = sessionController;
        _characterService = characterService;
        _definitionStore = definitionStore;
        _floatingTextMgr = floatingTextMgr;
        _miningHandler = miningHandler;
        _soundService = soundService;
        _getTileSize = getTileSize;
        _getCameraPx = getCameraPx;
        _getUseGameGraphics = getUseGameGraphics;
        _getPx = getPx;
        _getDoorTex = getDoorTex;
    }

    // ── Public entry points ──────────────────────────────────────────────────

    public void DrawDoorInstances(SpriteBatch sb, Vector2 origin)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        var px = _getPx();
        if (px is null) return;

        var tileSize = _getTileSize();
        var cameraPx = _getCameraPx();
        var useGameGraphics = _getUseGameGraphics();
        var doorTex = _getDoorTex();
        var world = _sessionController.World;

        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var absZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var segOffsetX = seg.SegX * segSize;
        var segOffsetY = seg.SegY * segSize;

        sb.Begin(samplerState: useGameGraphics ? SamplerState.LinearClamp : SamplerState.PointClamp);
        foreach (var door in digState.Doors.AllDoors)
        {
            var localX = (float)(door.AbsX - segOffsetX);
            var localY = (float)(door.AbsY - segOffsetY);
            var screenX = origin.X + localX * tileSize;
            var screenY = origin.Y + localY * tileSize;

            if (door.State == DoorState.Destroyed)
            {
                if (!useGameGraphics)
                {
                    var r = new Rectangle(
                        (int)screenX, (int)screenY,
                        (int)(tileSize * door.Width), (int)(tileSize * 0.25f));
                    var outlineColor = new Color(128, 128, 128, 100);
                    sb.Draw(px, new Rectangle(r.X, r.Y, r.Width, 1), outlineColor);
                    sb.Draw(px, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), outlineColor);
                    sb.Draw(px, new Rectangle(r.X, r.Y, 1, r.Height), outlineColor);
                    sb.Draw(px, new Rectangle(r.Right - 1, r.Y, 1, r.Height), outlineColor);
                }
                continue;
            }

            if (useGameGraphics && doorTex is not null)
            {
                var hingeScreen = GetDoorHingeScreen(door, origin, segOffsetX, segOffsetY, tileSize);
                var rotation = DoorSwingCalculator.GetRenderRotationRadians(door);
                var doorWidthPx = door.Width * tileSize;
                var doorHeightPx = tileSize * 0.25f;
                var spriteOrigin = new Vector2(0f, doorTex.Height * 0.5f);
                var destRect = new Rectangle(
                    (int)hingeScreen.X, (int)hingeScreen.Y,
                    (int)doorWidthPx, (int)doorHeightPx);
                sb.Draw(doorTex, destRect, null, Color.White, rotation, spriteOrigin,
                    SpriteEffects.None, 0f);
            }
            else
            {
                var debugColor = door.State == DoorState.Open || door.State == DoorState.Opening
                    ? new Color(30, 160, 60)
                    : door.IsLocked
                        ? new Color(200, 40, 40)
                        : new Color(160, 100, 40);

                var dhScreen = GetDoorHingeScreen(door, origin, segOffsetX, segOffsetY, tileSize);
                var dRotation = DoorSwingCalculator.GetRenderRotationRadians(door);
                var dWidthPx = door.Width * tileSize;
                var dHeightPx = tileSize * 0.25f;
                var dSpriteOrigin = new Vector2(0f, 0.5f);
                var dDestRect = new Rectangle(
                    (int)dhScreen.X, (int)dhScreen.Y,
                    (int)dWidthPx, (int)dHeightPx);
                sb.Draw(px, dDestRect, null, debugColor, dRotation, dSpriteOrigin,
                    SpriteEffects.None, 0f);
            }
        }

        // Green highlight on hovered door panel
        {
            var mouseWorldX = (Input.CurrentMouseState.X + cameraPx.X) / tileSize;
            var mouseWorldY = (Input.CurrentMouseState.Y + cameraPx.Y) / tileSize;
            var hoverAbsX = segOffsetX + mouseWorldX;
            var hoverAbsY = segOffsetY + mouseWorldY;
            var hoveredDoor = digState.Doors.GetDoorNearPoint(hoverAbsX, hoverAbsY, absZ, 0.6f);
            if (hoveredDoor is not null && hoveredDoor.IsAlive && hoveredDoor.State != DoorState.Destroyed)
            {
                var hingeHover = GetDoorHingeScreen(hoveredDoor, origin, segOffsetX, segOffsetY, tileSize);
                var hRot = DoorSwingCalculator.GetRenderRotationRadians(hoveredDoor);
                var hWpx = hoveredDoor.Width * tileSize;
                var hHpx = tileSize * 0.25f;
                const int hlBorder = 2;
                var highlightColor = new Color(0, 255, 0, 180);

                var cosR = MathF.Cos(hRot);
                var sinR = MathF.Sin(hRot);
                var halfH = hHpx * 0.5f;

                var hsx = hingeHover.X;
                var hsy = hingeHover.Y;
                var tl = new Vector2(hsx - (-halfH) * sinR, hsy + (-halfH) * cosR);
                var tr = new Vector2(hsx + hWpx * cosR - (-halfH) * sinR, hsy + hWpx * sinR + (-halfH) * cosR);
                var br = new Vector2(hsx + hWpx * cosR - halfH * sinR, hsy + hWpx * sinR + halfH * cosR);
                var bl = new Vector2(hsx - halfH * sinR, hsy + halfH * cosR);

                SpriteBatchExt.DrawLine(sb, tl, tr, highlightColor, thickness: hlBorder);
                SpriteBatchExt.DrawLine(sb, tr, br, highlightColor, thickness: hlBorder);
                SpriteBatchExt.DrawLine(sb, br, bl, highlightColor, thickness: hlBorder);
                SpriteBatchExt.DrawLine(sb, bl, tl, highlightColor, thickness: hlBorder);
            }
        }

        sb.End();
    }

    public bool TryClickDoor(float worldX, float worldY)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null) return false;

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var absZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var absX = seg.SegX * segSize + worldX;
        var absY = seg.SegY * segSize + worldY;

        var door = digState.Doors.GetDoorNearPoint(absX, absY, absZ, 0.6f);
        if (door is null || door.State == DoorState.Destroyed) return false;

        var playerAbsX = seg.SegX * segSize + world.Player.X;
        var playerAbsY = seg.SegY * segSize + world.Player.Y;
        var dx = playerAbsX - (door.AbsX + 0.5f);
        var dy = playerAbsY - (door.AbsY + 0.5f);
        if (dx * dx + dy * dy > 3.24f) return false;

        if (door.IsLocked)
        {
            if (door.LinkedKeyId is { } keyId)
            {
                var character = _characterService.GetCurrentCharacter();
                var hasKey = character is not null && character.OwnsItem(keyId);
                if (hasKey)
                {
                    digState.Doors.UnlockDoor(door.DoorId, keyId);
                    _characterService.RemoveItemFromInventory(keyId);
                    _characterService.ItemStorage!.RemoveItem(keyId);
                    SpawnMsg("Door unlocked");
                    return true;
                }
            }
            SpawnMsg("Locked, find a key...");
            return true;
        }

        if (door.State == DoorState.Closed || door.State == DoorState.Closing)
        {
            if (door.IsTwoWaySwing && door.CurrentAngleDegrees < 0.5f)
            {
                var onFaceSide = DoorSwingCalculator.IsPlayerOnFaceSide(
                    door, playerAbsX, playerAbsY);
                door.SwingDirection = onFaceSide
                    ? DoorSwingDirection.Left
                    : DoorSwingDirection.Right;
            }
            digState.Doors.OpenDoor(door.DoorId);
            _soundService?.PlayAt(GameSoundId.DoorOpen, door.AbsX + 0.5f, door.AbsY + 0.5f);
        }
        else if (door.State == DoorState.Opening)
        {
            digState.Doors.OpenDoor(door.DoorId);
            _soundService?.PlayAt(GameSoundId.DoorOpen, door.AbsX + 0.5f, door.AbsY + 0.5f);
        }
        else if (door.State == DoorState.Open)
        {
            digState.Doors.CloseDoor(door.DoorId);
            _soundService?.PlayAt(GameSoundId.DoorClose, door.AbsX + 0.5f, door.AbsY + 0.5f);
        }

        return true;
    }

    public bool TryAttackHoveredDoor(double damage)
    {
        if (damage <= 0) return false;

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return false;

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + world.Player.Y);
        var absZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);

        var facingAbsX = (long)MathF.Floor(playerAbsX) + (long)MathF.Round(MathF.Sin(_sessionController.FacingAngle));
        var facingAbsY = (long)MathF.Floor(playerAbsY) + (long)MathF.Round(-MathF.Cos(_sessionController.FacingAngle));
        var door = digState.Doors.GetDoorAt(facingAbsX, facingAbsY, absZ);
        door ??= digState.Doors.GetDoorAt((long)MathF.Floor(playerAbsX), (long)MathF.Floor(playerAbsY), absZ);

        if (door is null || !door.IsAlive || door.State == DoorState.Destroyed) return false;

        var dx = playerAbsX - (door.AbsX + 0.5f);
        var dy = playerAbsY - (door.AbsY + 0.5f);
        if (dx * dx + dy * dy > 3.24f) return false;

        AttackDoor(door, digState);
        return true;
    }

    // ── Hinge calculation (previously GetDoorHingeScreen in scene) ───────────

    public Vector2 GetDoorHingeScreen(DoorInstance door, Vector2 origin,
        long segOffsetX, long segOffsetY, float tileSize)
    {
        var (hx, hy) = DoorSwingCalculator.GetHingePosition(door);
        var (fnxi, fnyi) = DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
        var fnx = (float)fnxi;
        var fny = (float)fnyi;
        var afnx = MathF.Abs(fnx);
        var afny = MathF.Abs(fny);
        var localX = (float)(hx - segOffsetX) + (afnx - fnx) * 0.5f + System.Math.Max(0, fny);
        var localY = (float)(hy - segOffsetY) + (afny - fny) * 0.5f + System.Math.Max(0, -fnx);
        return new Vector2(origin.X + localX * tileSize, origin.Y + localY * tileSize);
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private void AttackDoor(DoorInstance door, CelestialBodyState digState)
    {
        if (_miningHandler is null) return;
        var ctx = _miningHandler.ResolveMiningSwingPublic();
        if (!ctx.HasWeapon || ctx.Damage <= 0)
        {
            _miningHandler.ShowNoWeaponMessage();
            return;
        }

        var tileSize = _getTileSize();
        var dealt = door.ApplyDamage(ctx.Damage);
        _soundService?.PlayAt(GameSoundId.WeaponHit, door.AbsX + 0.5f, door.AbsY + 0.5f);
        _floatingTextMgr.Spawn($"-{dealt:F0}",
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.5f - tileSize),
            lifetime: 1.0f, driftLeft: false);

        if (door.State == DoorState.Destroyed)
        {
            var materialId = digState.Doors.DestroyDoor(door.DoorId, digState);
            if (materialId.HasValue && _definitionStore is not null)
            {
                try
                {
                    var matDef = _definitionStore.GetMaterial(materialId.Value);
                    var chunk = ResourceChunkService.CreateFromMass(
                        materialId.Value, mass: 1.0, matDef.BaseProps.Density, purity: 0.7);
                    _characterService.AddResourceChunkToCurrentCharacter(chunk);
                }
                catch { /* Material definition not found — skip yield */ }
            }
            _floatingTextMgr.Spawn("Door destroyed",
                new Vector2(Screen.Width * 0.5f, Screen.Height * 0.5f - tileSize * 1.5f),
                lifetime: 1.5f, driftLeft: false);
        }
    }

    private void SpawnMsg(string msg) =>
        _floatingTextMgr.Spawn(msg,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.5f - _getTileSize()),
            lifetime: 1.5f, driftLeft: false);
}
