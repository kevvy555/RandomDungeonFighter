using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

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
    private readonly CreatureMeleeCombatService? _creatureMeleeCombat;
    private readonly MaterialColorLookup? _materialColors;

    // Delegate so the scene's GetDoorHingeScreen stays in the scene
    private readonly Func<DoorInstance, Vector2, long, long, Vector2> _getDoorHingeScreen;
    private readonly MonsterRenderer? _monsterRenderer;

    public DebugOverlayRenderer(
        Texture2D px,
        SpriteFont? font,
        Func<float> getTileSize,
        GameSessionController sessionController,
        Func<SegmentWorld> getWorld,
        MonsterService? monsterService,
        CreatureMeleeCombatService? creatureMeleeCombat,
        MaterialColorLookup? materialColors,
        Func<DoorInstance, Vector2, long, long, Vector2> getDoorHingeScreen,
        MonsterRenderer? monsterRenderer = null)
    {
        _px = px;
        _font = font;
        _getTileSize = getTileSize;
        _sessionController = sessionController;
        _getWorld = getWorld;
        _monsterService = monsterService;
        _creatureMeleeCombat = creatureMeleeCombat;
        _materialColors = materialColors;
        _getDoorHingeScreen = getDoorHingeScreen;
        _monsterRenderer = monsterRenderer;
    }

    // -----------------------------------------------------------------------
    //  Collision circles
    // -----------------------------------------------------------------------

    public void DrawCollisionDebug(SpriteBatch sb, Vector2 origin, bool showCollisionDebug, bool showCollisionDiagnostics = false)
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

        // Player torso collision (green) — same half-extents as simulation
        var playerScreenX = origin.X + world.Player.X * tileSize;
        var playerScreenY = origin.Y + world.Player.Y * tileSize;
        var (pHw, pHd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(world.Player);
        DrawTorsoCollisionOutline(sb, new Vector2(playerScreenX, playerScreenY), pHw * tileSize, pHd * tileSize,
            _sessionController.FacingAngle,
            new Color(0, 255, 0, 140), thickness: 2f);

        // Monsters and corpses — same depth/dungeon filter as DungeonTileRenderer.DrawMonsters
        if (_monsterService is not null
            && TryGetMonsterRenderDepthAndDungeon(digState, segSize, out var depthLevel, out var renderDungeonIndex))
        {
            foreach (var corpse in _monsterService.DeadMonsters)
            {
                if (corpse.DepthLevel != depthLevel || corpse.DungeonIndex != renderDungeonIndex
                    || !corpse.IsActive)
                    continue;
                var (chw, chd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(corpse);
                var cx = origin.X + (corpse.X - segOffsetX) * tileSize;
                var cy = origin.Y + (corpse.Y - segOffsetY) * tileSize;
                var cAng = corpse.DeathState is not null
                    ? corpse.DeathState.FacingAngleAtDeath
                    : corpse.FacingAngle;
                DrawTorsoCollisionOutline(sb, new Vector2(cx, cy), chw * tileSize, chd * tileSize, cAng,
                    new Color(180, 180, 180, 100), thickness: 2f);
            }

            foreach (var monster in _monsterService.Monsters)
            {
                if (monster.State != MonsterState.Alive
                    || monster.DepthLevel != depthLevel
                    || monster.DungeonIndex != renderDungeonIndex)
                    continue;
                var (mhw, mhd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(monster);
                var mx = origin.X + (monster.X - segOffsetX) * tileSize;
                var my = origin.Y + (monster.Y - segOffsetY) * tileSize;
                DrawTorsoCollisionOutline(sb, new Vector2(mx, my), mhw * tileSize, mhd * tileSize, monster.FacingAngle,
                    new Color(255, 40, 40, 120), thickness: 2f);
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

        if (showCollisionDiagnostics)
            DrawCollisionDiagnosticsContent(sb, origin, tileSize, world, digState, segSize, segOffsetX, segOffsetY);

        DrawMeleeWeaponHitboxes(sb, origin, tileSize, segOffsetX, segOffsetY, digState, segSize);
        DrawWeaponObbDebug(sb, origin, tileSize, world, segOffsetX, segOffsetY, digState, segSize);

        sb.End();
    }

    /// <summary>
    /// Draws per-part weapon collision OBBs for the player (teal) and armed monsters (orange).
    /// Called inside the <see cref="DrawCollisionDebug"/> Begin/End block when the collision
    /// overlay is active (F6 / CycleCollision).
    /// </summary>
    private void DrawWeaponObbDebug(
        SpriteBatch sb,
        Vector2 origin,
        float tileSize,
        SegmentWorld world,
        long segOffsetX,
        long segOffsetY,
        CelestialBodyState? digState,
        int segSize)
    {
        var defs = _sessionController.WeaponCollisionDefs;
        var facingAngle = _sessionController.FacingAngle;

        // ── Player weapon OBBs (teal) ────────────────────────────────────
        var playerWeapon = _sessionController.PlayerWeaponGetter?.Invoke();
        if (playerWeapon is not null)
        {
            var (hox, hoy) = _sessionController.PlayerHandTileOffset;
            var obbs = WeaponWorldObbBuilder.BuildRelativePartObbs(
                playerWeapon,
                defs,
                facingAngle,
                hox,
                hoy,
                _sessionController.PlayerWeaponWidthForeshorteningScale,
                _sessionController.PlayerWeaponForeshorteningScale,
                _sessionController.PlayerWeaponAnimationRotationOffset);
            var playerScreenX = origin.X + world.Player.X * tileSize;
            var playerScreenY = origin.Y + world.Player.Y * tileSize;
            var weaponObbColor = new Color(0, 220, 200, 200);

            foreach (var obb in obbs)
            {
                var cx = playerScreenX + obb.RelCenterX * tileSize;
                var cy = playerScreenY + obb.RelCenterY * tileSize;
                DrawTorsoCollisionOutline(sb, new Vector2(cx, cy),
                    obb.HalfW * tileSize, obb.HalfH * tileSize,
                    obb.RotationRad, weaponObbColor, thickness: 2f);
            }

            DrawWeaponObbTileCornerSamples(sb, origin, tileSize, world, world.Player.X, world.Player.Y, obbs);
        }

        // ── Monster weapon OBBs (orange) ─────────────────────────────────
        if (_monsterService is null) return;
        if (!TryGetMonsterRenderDepthAndDungeon(digState, segSize, out var depthLevel, out var renderDungeonIndex))
            return;

        var monsterWeaponObbColor = new Color(255, 160, 0, 180);
        foreach (var monster in _monsterService.Monsters)
        {
            if (monster.State != MonsterState.Alive
                || monster.DepthLevel != depthLevel
                || monster.DungeonIndex != renderDungeonIndex)
                continue;

            var mWeapon = _monsterService.GetEquippedWeapon(monster);
            if (mWeapon is null) continue;

            var mx = origin.X + (monster.X - segOffsetX) * tileSize;
            var my = origin.Y + (monster.Y - segOffsetY) * tileSize;
            float mhox = 0f, mhoy = 0f;
            _monsterRenderer?.TryGetCachedMonsterHandTileOffset(
                monster.Id, new Vector2(mx, my), tileSize, out mhox, out mhoy);
            var monsterWidthScale = MathF.Max(MathF.Cos(MathF.Abs(monster.GetWeaponHoldTilt(monster.DominantHandSideIndex))), 0f);
            var obbs = WeaponWorldObbBuilder.BuildRelativePartObbs(mWeapon, defs, monster.FacingAngle, mhox, mhoy, monsterWidthScale);
            var baseLocalX = monster.X - segOffsetX;
            var baseLocalY = monster.Y - segOffsetY;
            foreach (var obb in obbs)
            {
                var cx = mx + obb.RelCenterX * tileSize;
                var cy = my + obb.RelCenterY * tileSize;
                DrawTorsoCollisionOutline(sb, new Vector2(cx, cy),
                    obb.HalfW * tileSize, obb.HalfH * tileSize,
                    obb.RotationRad, monsterWeaponObbColor, thickness: 2f);
            }

            DrawWeaponObbTileCornerSamples(sb, origin, tileSize, world, baseLocalX, baseLocalY, obbs);
        }
    }

    /// <summary>
    /// Draws the four OBB corner sample points and the integer floor/wall tile each corner maps to
    /// (same rules as <see cref="WeaponWorldObbBuilder.IsObbClearOfTiles"/>).
    /// </summary>
    private void DrawWeaponObbTileCornerSamples(
        SpriteBatch sb,
        Vector2 origin,
        float tileSize,
        SegmentWorld world,
        float baseCxTiles,
        float baseCyTiles,
        IReadOnlyList<PartRelativeObb> obbs)
    {
        if (obbs.Count == 0) return;

        var drawnTiles = new HashSet<(int tx, int ty)>();
        foreach (var obb in obbs)
        {
            var cx = baseCxTiles + obb.RelCenterX;
            var cy = baseCyTiles + obb.RelCenterY;
            WeaponWorldObbBuilder.GetCorners(cx, cy, obb.HalfW, obb.HalfH, obb.RotationRad,
                out var c0, out var c1, out var c2, out var c3);
            foreach (var c in new[] { c0, c1, c2, c3 })
            {
                var tx = (int)MathF.Floor(c.X);
                var ty = (int)MathF.Floor(c.Y);
                var isFloor = world.IsFloorTile(tx, ty);

                if (drawnTiles.Add((tx, ty)))
                {
                    var r = new Rectangle(
                        (int)(origin.X + tx * tileSize),
                        (int)(origin.Y + ty * tileSize),
                        Math.Max(1, (int)tileSize),
                        Math.Max(1, (int)tileSize));
                    var fill = isFloor
                        ? new Color(0, 255, 100, 45)
                        : new Color(255, 60, 60, 55);
                    sb.Draw(_px, r, fill);
                    var edge = isFloor ? new Color(0, 200, 80, 160) : new Color(255, 80, 80, 200);
                    DrawAxisAlignedRectOutline(sb, r, edge, thickness: 1.25f);
                }

                var dotColor = isFloor ? new Color(0, 255, 140, 255) : new Color(255, 40, 40, 255);
                var screen = new Vector2(origin.X + c.X * tileSize, origin.Y + c.Y * tileSize);
                sb.DrawCircle(screen, 3.5f, dotColor, thickness: 2f, resolution: 12);
            }
        }
    }

    private static void DrawAxisAlignedRectOutline(SpriteBatch sb, Rectangle r, Color color, float thickness)
    {
        var tl = new Vector2(r.Left, r.Top);
        var tr = new Vector2(r.Right, r.Top);
        var br = new Vector2(r.Right, r.Bottom);
        var bl = new Vector2(r.Left, r.Bottom);
        SpriteBatchExt.DrawLine(sb, tl, tr, color, thickness);
        SpriteBatchExt.DrawLine(sb, tr, br, color, thickness);
        SpriteBatchExt.DrawLine(sb, br, bl, color, thickness);
        SpriteBatchExt.DrawLine(sb, bl, tl, color, thickness);
    }

    /// <summary>
    /// Extra collision readouts: absolute positions, circle vs OBB, intersect/MTV, AABB, wrong-dungeon outlines.
    /// Called between <c>Begin</c>/<c>End</c> of <see cref="DrawCollisionDebug"/> when enabled.
    /// </summary>
    private void DrawCollisionDiagnosticsContent(
        SpriteBatch sb, Vector2 origin, float tileSize, SegmentWorld world,
        CelestialBodyState? digState, int segSize, long segOffsetX, long segOffsetY)
    {
        var seg = world.Player.Position.Segment;
        var playerAbsX = seg.SegX * segSize + world.Player.X;
        var playerAbsY = seg.SegY * segSize + world.Player.Y;

        var playerScreenX = origin.X + world.Player.X * tileSize;
        var playerScreenY = origin.Y + world.Player.Y * tileSize;
        var playerScreen = new Vector2(playerScreenX, playerScreenY);
        var (pHw, pHd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(world.Player);
        var playerAng = _sessionController.FacingAngle;

        const float collisionDiagTextScale = 0.55f;
        const int maxArrowPx = 80;
        const float wrongDungeonRadiusTiles = 20f;
        const int maxTextMonsters = 16;
        // Match text list: spokes + AABB + MTV for every mob on the floor is noisy and implies false “linking”.
        var maxCollisionDiagMonsters = maxTextMonsters;

        var dungeonLabel = "—";
        var haveDepthDungeon = TryGetMonsterRenderDepthAndDungeon(digState, segSize, out var depthLevel, out var renderDungeonIndex);
        if (haveDepthDungeon)
            dungeonLabel = $"{renderDungeonIndex}";

        var lineList = new List<string>
        {
            $"P abs({playerAbsX:0.00},{playerAbsY:0.00}) hw={pHw:0.00} hd={pHd:0.00} " +
            $"ang={playerAng * 180f / MathF.PI:0.0}° r={world.Player.CollisionRadius:0.00} D={dungeonLabel}"
        };

        var colCyan = new Color(0, 220, 255, 130);
        sb.DrawCircle(playerScreen, world.Player.CollisionRadius * tileSize, colCyan, thickness: 2f, resolution: 24);
        DrawObbAxisAlignedBoundsDashed(sb, playerScreen, pHw * tileSize, pHd * tileSize, playerAng,
            new Color(255, 255, 0, 200), thickness: 1.25f);

        if (_monsterService is not null && haveDepthDungeon)
        {
            var filtered = new List<(MonsterInstance m, float distSq)>();
            foreach (var monster in _monsterService.Monsters)
            {
                if (monster.State != MonsterState.Alive
                    || monster.DepthLevel != depthLevel
                    || monster.DungeonIndex != renderDungeonIndex)
                    continue;
                var dx = monster.X - (float)playerAbsX;
                var dy = monster.Y - (float)playerAbsY;
                filtered.Add((monster, dx * dx + dy * dy));
            }

            filtered.Sort((a, b) => a.distSq.CompareTo(b.distSq));

            var spokeCount = System.Math.Min(maxCollisionDiagMonsters, filtered.Count);
            for (var si = 0; si < spokeCount; si++)
            {
                var monster = filtered[si].m;
                var (mhw, mhd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(monster);
                var mx = origin.X + (monster.X - segOffsetX) * tileSize;
                var my = origin.Y + (monster.Y - segOffsetY) * tileSize;
                var monsterScreen = new Vector2(mx, my);

                var intersects = ObbCollision2D.Intersects(
                    (float)playerAbsX, (float)playerAbsY, pHw, pHd, playerAng,
                    monster.X, monster.Y, mhw, mhd, monster.FacingAngle);

                var lineColor = intersects
                    ? new Color(255, 60, 60, 200)
                    : new Color(160, 160, 160, 140);
                SpriteBatchExt.DrawLine(sb, playerScreen, monsterScreen, lineColor, thickness: 1.5f);

                DrawObbAxisAlignedBoundsDashed(sb, monsterScreen, mhw * tileSize, mhd * tileSize, monster.FacingAngle,
                    new Color(255, 255, 0, 200), thickness: 1.25f);

                if (intersects
                    && ObbCollision2D.TryGetMtvToSeparateB(
                        (float)playerAbsX, (float)playerAbsY, pHw, pHd, playerAng,
                        monster.X, monster.Y, mhw, mhd, monster.FacingAngle,
                        out var mtvX, out var mtvY))
                {
                    var mtvLenTile = MathF.Sqrt(mtvX * mtvX + mtvY * mtvY);
                    if (mtvLenTile > 1e-5f)
                    {
                        var mtvPx = new Vector2(mtvX * tileSize, mtvY * tileSize);
                        var len = mtvPx.Length();
                        if (len > maxArrowPx)
                            mtvPx *= maxArrowPx / len;
                        var end = monsterScreen + mtvPx;
                        SpriteBatchExt.DrawLine(sb, monsterScreen, end, new Color(255, 160, 0, 255), thickness: 2.5f);
                    }
                }
            }

            for (var i = 0; i < System.Math.Min(maxTextMonsters, filtered.Count); i++)
            {
                var (monster, distSq) = filtered[i];
                var (mhw, mhd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(monster);
                var intersects = ObbCollision2D.Intersects(
                    (float)playerAbsX, (float)playerAbsY, pHw, pHd, playerAng,
                    monster.X, monster.Y, mhw, mhd, monster.FacingAngle);
                var tag = intersects ? "I" : "-";
                float mtvLen = 0f;
                if (intersects
                    && ObbCollision2D.TryGetMtvToSeparateB(
                        (float)playerAbsX, (float)playerAbsY, pHw, pHd, playerAng,
                        monster.X, monster.Y, mhw, mhd, monster.FacingAngle,
                        out var mvx, out var mvy))
                {
                    mtvLen = MathF.Sqrt(mvx * mvx + mvy * mvy);
                }

                var idShort = monster.Id.Value.ToString("N");
                if (idShort.Length > 6) idShort = idShort[..6];
                lineList.Add(
                    $"{i + 1}. {monster.SpeciesId} {idShort} d={MathF.Sqrt(distSq):0.00} {tag} |mtv|={mtvLen:0.00}");
            }

            if (digState?.DungeonLayout is not null)
            {
                var r2 = wrongDungeonRadiusTiles * wrongDungeonRadiusTiles;
                foreach (var monster in _monsterService.Monsters)
                {
                    if (monster.State != MonsterState.Alive
                        || monster.DepthLevel != depthLevel
                        || monster.DungeonIndex == renderDungeonIndex)
                        continue;
                    var dx = monster.X - (float)playerAbsX;
                    var dy = monster.Y - (float)playerAbsY;
                    if (dx * dx + dy * dy > r2) continue;

                    var (mhw, mhd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(monster);
                    var mx = origin.X + (monster.X - segOffsetX) * tileSize;
                    var my = origin.Y + (monster.Y - segOffsetY) * tileSize;
                    var center = new Vector2(mx, my);
                    DrawTorsoCollisionOutline(sb, center, mhw * tileSize, mhd * tileSize, monster.FacingAngle,
                        new Color(255, 0, 255, 60), thickness: 1.5f);
                    if (_font is not null)
                    {
                        var label = $"D{monster.DungeonIndex}";
                        var scale = 0.45f;
                        var size = _font.MeasureString(label) * scale;
                        sb.DrawString(_font, label, center + new Vector2(-size.X * 0.5f, -mhd * tileSize - size.Y - 2f),
                            new Color(255, 100, 255, 200), 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
                    }
                }
            }
        }

        if (_font is not null)
        {
            const float margin = 8f;
            var y = margin;
            foreach (var line in lineList)
            {
                sb.DrawString(_font, line, new Vector2(margin, y), Color.White, 0f, Vector2.Zero, collisionDiagTextScale,
                    SpriteEffects.None, 0f);
                y += _font.LineSpacing * collisionDiagTextScale;
            }
        }
    }

    private void DrawMeleeWeaponHitboxes(
        SpriteBatch sb,
        Vector2 origin,
        float tileSize,
        long segOffsetX,
        long segOffsetY,
        CelestialBodyState? digState,
        int segSize)
    {
        var snapshot = _creatureMeleeCombat?.LastMeleeHitboxDebugSnapshot;
        if (snapshot is null)
            return;

        if (digState?.DungeonLayout is not null
            && TryGetMonsterRenderDepthAndDungeon(digState, segSize, out var renderDepth, out var renderDungeonIndex))
        {
            if (snapshot.DepthLevel != renderDepth)
                return;
            if (snapshot.DungeonIndex >= 0 && snapshot.DungeonIndex != renderDungeonIndex)
                return;
        }

        var contacted = new HashSet<Guid>();
        for (var i = 0; i < snapshot.ContactedDefenderIds.Count; i++)
            contacted.Add(snapshot.ContactedDefenderIds[i].Value);

        for (var i = 0; i < snapshot.WeaponPartHitboxes.Count; i++)
        {
            var part = snapshot.WeaponPartHitboxes[i];
            var x = origin.X + (part.CenterX - segOffsetX) * tileSize;
            var y = origin.Y + (part.CenterY - segOffsetY) * tileSize;
            DrawTorsoCollisionOutline(
                sb,
                new Vector2(x, y),
                part.HalfWidth * tileSize,
                part.HalfDepth * tileSize,
                part.RotationRadians,
                new Color(255, 215, 0, 165),
                thickness: 1.8f);
        }

        for (var i = 0; i < snapshot.DefenderBodyHitboxes.Count; i++)
        {
            var body = snapshot.DefenderBodyHitboxes[i];
            var x = origin.X + (body.CenterX - segOffsetX) * tileSize;
            var y = origin.Y + (body.CenterY - segOffsetY) * tileSize;
            var color = contacted.Contains(body.CreatureId.Value)
                ? new Color(255, 70, 220, 180)
                : new Color(120, 70, 220, 120);
            DrawTorsoCollisionOutline(
                sb,
                new Vector2(x, y),
                body.HalfWidth * tileSize,
                body.HalfDepth * tileSize,
                body.RotationRadians,
                color,
                thickness: 1.6f);
        }
    }

    private static void DrawDashedLineHorizontal(SpriteBatch sb, float x0, float x1, float y, Color color, float thickness)
    {
        if (x0 > x1) (x0, x1) = (x1, x0);
        const float dash = 5f;
        const float gap = 3f;
        var x = x0;
        while (x < x1 - 0.5f)
        {
            var xe = System.MathF.Min(x + dash, x1);
            SpriteBatchExt.DrawLine(sb, new Vector2(x, y), new Vector2(xe, y), color, thickness);
            x = xe + gap;
        }
    }

    private static void DrawDashedLineVertical(SpriteBatch sb, float x, float y0, float y1, Color color, float thickness)
    {
        if (y0 > y1) (y0, y1) = (y1, y0);
        const float dash = 5f;
        const float gap = 3f;
        var y = y0;
        while (y < y1 - 0.5f)
        {
            var ye = System.MathF.Min(y + dash, y1);
            SpriteBatchExt.DrawLine(sb, new Vector2(x, y), new Vector2(x, ye), color, thickness);
            y = ye + gap;
        }
    }

    private static void DrawObbAxisAlignedBoundsDashed(
        SpriteBatch sb, Vector2 centerPx, float halfWPx, float halfDPx, float bodyAngleRad,
        Color color, float thickness)
    {
        if (halfWPx < 0.5f || halfDPx < 0.5f) return;
        var c = MathF.Cos(bodyAngleRad);
        var s = MathF.Sin(bodyAngleRad);
        Vector2 Rw(float lx, float ly) => new(
            centerPx.X + c * lx - s * ly,
            centerPx.Y + s * lx + c * ly);

        var p0 = Rw(-halfWPx, -halfDPx);
        var p1 = Rw(halfWPx, -halfDPx);
        var p2 = Rw(halfWPx, halfDPx);
        var p3 = Rw(-halfWPx, halfDPx);
        var minX = System.MathF.Min(System.MathF.Min(p0.X, p1.X), System.MathF.Min(p2.X, p3.X));
        var maxX = System.MathF.Max(System.MathF.Max(p0.X, p1.X), System.MathF.Max(p2.X, p3.X));
        var minY = System.MathF.Min(System.MathF.Min(p0.Y, p1.Y), System.MathF.Min(p2.Y, p3.Y));
        var maxY = System.MathF.Max(System.MathF.Max(p0.Y, p1.Y), System.MathF.Max(p2.Y, p3.Y));

        DrawDashedLineHorizontal(sb, minX, maxX, minY, color, thickness);
        DrawDashedLineHorizontal(sb, minX, maxX, maxY, color, thickness);
        DrawDashedLineVertical(sb, minX, minY, maxY, color, thickness);
        DrawDashedLineVertical(sb, maxX, minY, maxY, color, thickness);
    }

    /// <summary>
    /// Same depth and dungeon index rules as <see cref="DungeonTileRenderer.DrawMonsters"/>.
    /// </summary>
    private bool TryGetMonsterRenderDepthAndDungeon(
        CelestialBodyState? digState, int segSize,
        out int depthLevel, out int renderDungeonIndex)
    {
        depthLevel = 0;
        renderDungeonIndex = 0;
        if (digState?.DungeonLayout is not null)
        {
            var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
            var levelInfo = digState.DungeonLayout.ResolveLevelInfo(playerAbsZ);
            if (levelInfo is null)
            {
                return false;
            }

            depthLevel = levelInfo.Value.Index;
            renderDungeonIndex = levelInfo.Value.DungeonIndex;
            return true;
        }

        if (!_sessionController.IsUndergroundMode)
        {
            depthLevel = 0;
            renderDungeonIndex = 0;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Rounded rectangle matching torso OBB half sizes in screen pixels (same basis as
    /// <see cref="ObbCollision2D"/>: +X = width, +Y = depth, then body rotation), with a small fillet.
    /// </summary>
    private static void DrawTorsoCollisionOutline(
        SpriteBatch sb, Vector2 centerPx, float halfWPx, float halfDPx, float bodyAngleRad,
        Color color, float thickness)
    {
        if (halfWPx < 0.5f || halfDPx < 0.5f) return;
        var minHalf = MathF.Min(halfWPx, halfDPx);
        var maxR = minHalf * 0.45f;
        var r = minHalf * 0.1f;
        // Fillet radius: prefer at least 1px on large OBBs, but never clamp with min > max
        // (narrow weapon hitboxes in px can make maxR < 1).
        var lo = maxR < 1f ? 0f : 1f;
        r = MathHelper.Clamp(r, lo, maxR);
        var c = MathF.Cos(bodyAngleRad);
        var s = MathF.Sin(bodyAngleRad);

        // Local offset (torso +X, +Y in layout space) to screen, matching ObbCollision2D basis.
        Vector2 Rw(float lx, float ly) => new(
            centerPx.X + c * lx - s * ly,
            centerPx.Y + s * lx + c * ly);

        void Line(Vector2 a, Vector2 b) => SpriteBatchExt.DrawLine(sb, a, b, color, thickness);

        // Straights (between arc tangents)
        Line(Rw(-halfWPx + r, -halfDPx), Rw(halfWPx - r, -halfDPx));
        Line(Rw(-halfWPx + r, halfDPx), Rw(halfWPx - r, halfDPx));
        Line(Rw(-halfWPx, -halfDPx + r), Rw(-halfWPx, halfDPx - r));
        Line(Rw(halfWPx, -halfDPx + r), Rw(halfWPx, halfDPx - r));

        void Arc(Vector2 cornerCenterLocal, float a0, float a1, int segs)
        {
            if (segs < 1) return;
            var span = a1 - a0;
            for (var i = 0; i < segs; i++)
            {
                var t0 = a0 + span * (i / (float)segs);
                var t1 = a0 + span * ((i + 1) / (float)segs);
                var o0x = MathF.Cos(t0) * r;
                var o0y = MathF.Sin(t0) * r;
                var o1x = MathF.Cos(t1) * r;
                var o1y = MathF.Sin(t1) * r;
                Line(
                    Rw(cornerCenterLocal.X + o0x, cornerCenterLocal.Y + o0y),
                    Rw(cornerCenterLocal.X + o1x, cornerCenterLocal.Y + o1y));
            }
        }

        // Quarter arcs in local space around each corner, then Rw()
        Arc(new Vector2(-halfWPx + r, -halfDPx + r), MathF.PI, MathF.PI * 1.5f, 4);
        Arc(new Vector2(halfWPx - r, -halfDPx + r), MathF.PI * 1.5f, MathF.PI * 2f, 4);
        Arc(new Vector2(halfWPx - r, halfDPx - r), 0f, MathF.PI * 0.5f, 4);
        Arc(new Vector2(-halfWPx + r, halfDPx - r), MathF.PI * 0.5f, MathF.PI, 4);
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
