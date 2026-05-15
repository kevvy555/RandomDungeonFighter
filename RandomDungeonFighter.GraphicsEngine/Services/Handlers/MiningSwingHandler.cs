using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Nez;
using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.GraphicsEngine.Services.Models;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Handles all player mining and weapon-swing logic:
/// weapon resolution, swing execution, ore resistance, material deposit,
/// dropped-part spawning, and floating-text feedback.
/// </summary>
internal sealed class MiningSwingHandler
{
    // â”€â”€ Services (read-only references) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private readonly MiningYieldService? _miningYield;
    private readonly MiningDamageService? _combatDamage;
    private readonly IMiningSwingOrchestrator? _combatOrchestrator;
    private readonly IDefinitionStore? _definitionStore;
    private readonly CharacterService _characterService;
    private readonly GameSessionController _sessionController;
    private readonly FloatingTextManager _floatingTextMgr;

    // â”€â”€ Mutable scene state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private readonly SwingAnimState _swingAnim;
    private readonly List<DroppedPart> _droppedParts;

    // â”€â”€ Local mutable state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    public float DigCooldown;
    public float CurrentDigInterval = 0.15f;
    public float NoWeaponMessageCooldown;

    // â”€â”€ Callbacks into scene â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private readonly Func<bool> _isMouseOverHud;
    private readonly Action? _onMiningLimbSwingVisual;
    private readonly Action _invalidateWeaponCache;
    private readonly SoundService? _soundService;

    // â”€â”€ Rendering helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private ItemRenderer? _itemRenderer;

    public MiningSwingHandler(
        MiningYieldService? miningYield,
        MiningDamageService? combatDamage,
        IMiningSwingOrchestrator? combatOrchestrator,
        IDefinitionStore? definitionStore,
        CharacterService characterService,
        GameSessionController sessionController,
        FloatingTextManager floatingTextMgr,
        SwingAnimState swingAnim,
        List<DroppedPart> droppedParts,
        SoundService? soundService,
        Func<bool> isMouseOverHud,
        Action? onMiningLimbSwingVisual,
        Action invalidateWeaponCache)
    {
        _miningYield = miningYield;
        _combatDamage = combatDamage;
        _combatOrchestrator = combatOrchestrator;
        _definitionStore = definitionStore;
        _characterService = characterService;
        _sessionController = sessionController;
        _floatingTextMgr = floatingTextMgr;
        _swingAnim = swingAnim;
        _droppedParts = droppedParts;
        _soundService = soundService;
        _isMouseOverHud = isMouseOverHud;
        _onMiningLimbSwingVisual = onMiningLimbSwingVisual;
        _invalidateWeaponCache = invalidateWeaponCache;
    }

    // â”€â”€ Public entry points â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// Shared dig/swing logic for both underground and surface modes.
    /// </summary>
    public void ProcessDigSwing(MouseState mouse, bool underground, (int X, int Y)? hoverTile)
    {
        if (mouse.LeftButton == ButtonState.Pressed)
        {
            DigCooldown -= Time.DeltaTime;
            if (DigCooldown <= 0f)
            {
                var swingCtx = PrepareSwingContext(underground);
                if (!swingCtx.HasWeapon)
                {
                    DigCooldown = 0.25f;
                    ShowNoWeaponMessage();
                }
                else
                {
                    DigCooldown = swingCtx.Interval;
                    CurrentDigInterval = swingCtx.Interval;
                    if (!_isMouseOverHud() && hoverTile is { } digTarget)
                    {
                        var (effectiveDmg, oreRes) = ExecuteOrchestratedSwing(
                            swingCtx, digTarget.X, digTarget.Y, underground);

                        _soundService?.Play(GameSoundId.PlayerSwing);

                        if (effectiveDmg > 0)
                        {
                            var result = underground
                                ? _sessionController.TryDigVoxelAt(digTarget.X, digTarget.Y, effectiveDmg, oreRes)
                                : _sessionController.TryDigSurfaceTile(digTarget.X, digTarget.Y, effectiveDmg, oreRes);
                            HandleMineResult(result, digTarget.X, digTarget.Y);
                        }

                        if (effectiveDmg <= 0)
                            _soundService?.Play(GameSoundId.WeaponMiss);
                    }
                }
            }
        }
        else
        {
            DigCooldown = 0f;
        }
    }

    public void ShowNoWeaponMessage()
    {
        if (NoWeaponMessageCooldown > 0f) return;
        NoWeaponMessageCooldown = 1.5f;
        var screenX = Screen.Width * 0.5f;
        var screenY = Screen.Height * 0.4f;
        _floatingTextMgr.Spawn("Need a weapon to mine!",
            new Vector2(screenX, screenY), lifetime: 1.5f, driftLeft: false);
    }

    /// <summary>Exposes a minimal weapon resolve for door-attack callers in the scene.</summary>
    public (double Damage, bool HasWeapon) ResolveMiningSwingPublic()
    {
        var r = ResolveMiningSwing();
        return (r.Damage, r.HasWeapon);
    }

    // â”€â”€ Private helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void HandleMineResult(MineVoxelResult result, int tileX, int tileY)
    {
        if (!result.Success) return;

        var tileSize = _sessionController.Session.Config.SegmentSizeTiles; // not pixel size â€” use cameraPx indirectly
        // floating text position is computed relative to canvas; pass raw tile coords
        // (the scene's _tileSize and _cameraPx are not available here; use screen-centre fallback)
        var hpText = result.VoxelBroken ? "0" : $"{result.RemainingHp:F0}";
        _floatingTextMgr.Spawn(hpText,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.45f), lifetime: 1.0f);

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + world.Player.Y);

        // Every hit removes volume and yields material (dimension-based mining)
        var operationSide = RecordErosionProgress(result, playerAbsX, playerAbsY);

        if (result.RemovedVolume > 0)
            DepositMinedMaterial(result, operationSide);
    }

    private VoxelErosionSide RecordErosionProgress(MineVoxelResult result, float playerAbsX, float playerAbsY)
    {
        var side = ResolveErosionSide(playerAbsX, playerAbsY, result.AbsX, result.AbsY);
        if (result.RemovedVolume <= 0 || result.VoxelBroken)
            return side;

        var centerX = result.AbsX + 0.5f;
        var centerY = result.AbsY + 0.5f;
        var request = new ErosionOperationRequest(
            AbsX: result.AbsX,
            AbsY: result.AbsY,
            AbsZ: result.AbsZ,
            RemovedVolume: result.RemovedVolume,
            Face: ErosionFace.Horizontal8,
            Mode: ErosionOperationMode.FrontierBiased,
            MaxStamps: 16,
            Reverse: false,
            DirectionX: playerAbsX - centerX,
            DirectionY: playerAbsY - centerY);

        _sessionController.TryGetVoxelErosionState(result.AbsX, result.AbsY, result.AbsZ, out var existing);
        var built = ErosionMaskOperationBuilder.BuildMask(
            request,
            existing,
            GameSessionController.ErosionMaskResolutionPixels,
            GameSessionController.GetChunkEmissionQuantumVolumeForMiningVisuals(),
            _erosionStampMasks,
            ErosionStampMaskSize,
            _erosionStampRng);

        var cappedDelta = CapDeltaByCurrentHp(
            built.MaskBits,
            existing,
            result.AbsX,
            result.AbsY,
            result.AbsZ,
            GameSessionController.ErosionMaskResolutionPixels);

        _sessionController.ApplyVoxelErosionMask(
            result.AbsX, result.AbsY, result.AbsZ,
            GameSessionController.ErosionMaskResolutionPixels,
            GameSessionController.ErosionMaskResolutionPixels,
            cappedDelta);
        return built.PrimarySide;
    }

    internal static VoxelErosionSide ResolveErosionSide(float playerAbsX, float playerAbsY, long voxelAbsX, long voxelAbsY)
    {
        var centerX = voxelAbsX + 0.5f;
        var centerY = voxelAbsY + 0.5f;
        var dx = playerAbsX - centerX;
        var dy = playerAbsY - centerY;
        return ResolveErosionSideFromVector(dx, dy);
    }

    private const int ErosionStampMaskSize = 48;
    private const int ErosionStampVariants = 8;
    private static readonly byte[][] _erosionStampMasks =
        ProceduralSplatMaskFactory.BuildAlphaMasks(ErosionStampMaskSize, ErosionStampVariants);
    private static readonly System.Random _erosionStampRng = new();

    internal static VoxelErosionSide ResolveErosionSideFromVector(float dx, float dy)
    {
        var absDx = Math.Abs(dx);
        var absDy = Math.Abs(dy);
        if (absDx < 1e-5f && absDy < 1e-5f)
            return VoxelErosionSide.South;

        const float tan22_5 = 0.41421356f;
        const float tan67_5 = 2.41421356f;
        if (absDy <= absDx * tan22_5)
            return dx >= 0 ? VoxelErosionSide.East : VoxelErosionSide.West;
        if (absDy >= absDx * tan67_5)
            return dy >= 0 ? VoxelErosionSide.South : VoxelErosionSide.North;
        if (dx >= 0 && dy < 0) return VoxelErosionSide.NorthEast;
        if (dx >= 0 && dy >= 0) return VoxelErosionSide.SouthEast;
        if (dx < 0 && dy >= 0) return VoxelErosionSide.SouthWest;
        return VoxelErosionSide.NorthWest;
    }

    private readonly record struct ErosionMaskBuildResult(
        byte[] MaskBits,
        VoxelErosionSide PrimarySide);

    private static class ErosionMaskOperationBuilder
    {
        public static ErosionMaskBuildResult BuildMask(
            ErosionOperationRequest request,
            VoxelErosionState? existing,
            int maskSize,
            double quantum,
            byte[][] stampMasks,
            int stampMaskSize,
            System.Random rng)
        {
            var side = ResolveSideForRequest(request);
            var packedSize = VoxelErosionState.PackedByteCount(maskSize, maskSize);
            var deltaBits = new byte[packedSize];
            if (request.RemovedVolume <= 0.0)
                return new ErosionMaskBuildResult(deltaBits, side);

            var filled = BuildFilledMap(maskSize, existing);
            var stampCount = Math.Max(1, (int)Math.Round(request.RemovedVolume / Math.Max(quantum, 1e-12)));
            stampCount = Math.Min(stampCount, Math.Max(1, request.MaxStamps));
            var perStampVolume = request.RemovedVolume / stampCount;
            var sideMetres = Math.Cbrt(Math.Max(0.0, perStampVolume));
            var tileFraction = sideMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;
            var stampDiameter = Math.Clamp((int)Math.Round(maskSize * tileFraction), 2, maskSize);

            if (request.Mode == ErosionOperationMode.InstantDestroy)
            {
                for (var y = 0; y < maskSize; y++)
                for (var x = 0; x < maskSize; x++)
                {
                    if (!filled[y * maskSize + x])
                        VoxelErosionState.SetRemoved(deltaBits, maskSize, x, y);
                }

                return new ErosionMaskBuildResult(deltaBits, side);
            }

            for (var i = 0; i < stampCount; i++)
            {
                var center = PickStampCenter(maskSize, filled, request.Mode, side, rng);
                if (center.X < 0)
                    break;

                var variant = rng.Next(stampMasks.Length);
                BlitStampIntoDeltaMask(
                    deltaBits,
                    filled,
                    maskSize,
                    stampMasks[variant],
                    stampMaskSize,
                    center.X,
                    center.Y,
                    stampDiameter,
                    request.Reverse);
            }

            return new ErosionMaskBuildResult(deltaBits, side);
        }

        private static VoxelErosionSide ResolveSideForRequest(ErosionOperationRequest request)
            => request.DirectionX.HasValue && request.DirectionY.HasValue
                ? ResolveErosionSideFromVector(request.DirectionX.Value, request.DirectionY.Value)
                : VoxelErosionSide.South;

        private static bool[] BuildFilledMap(int size, VoxelErosionState? existing)
        {
            var filled = new bool[size * size];
            if (existing is null || existing.Width <= 0 || existing.Height <= 0 || existing.MaskBits.Length == 0)
                return filled;

            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var mx = x * existing.Width / size;
                var my = y * existing.Height / size;
                filled[y * size + x] = VoxelErosionState.IsRemoved(existing.MaskBits, existing.Width, mx, my);
            }

            return filled;
        }

        private static Point PickStampCenter(int size, bool[] filled, ErosionOperationMode mode, VoxelErosionSide side, System.Random rng)
        {
            var frontier = new List<Point>(size);
            var fallbackSideBand = new List<Point>(size);
            var all = new List<Point>(size * size);
            var removedCount = 0;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                if (filled[y * size + x])
                {
                    removedCount++;
                    continue;
                }

                all.Add(new Point(x, y));
                if (IsInSideBand(x, y, size, side, Math.Max(1, size / 5)))
                    fallbackSideBand.Add(new Point(x, y));
                if (IsFrontierSolid(x, y, size, filled))
                    frontier.Add(new Point(x, y));
            }

            List<Point> pool;
            switch (mode)
            {
                case ErosionOperationMode.InteriorAllowed:
                    pool = all;
                    break;
                case ErosionOperationMode.FrontierOnly:
                    pool = frontier.Count > 0 ? frontier : fallbackSideBand;
                    break;
                default:
                    pool = frontier.Count > 0 ? frontier : fallbackSideBand;
                    break;
            }

            if (pool.Count == 0)
                return new Point(-1, -1);

            if (mode == ErosionOperationMode.FrontierBiased)
            {
                // Constrain early progression tightly to the mined side, then gradually widen inward.
                var fillRatio = (float)removedCount / Math.Max(1, size * size);
                var sideDepth = Math.Clamp((int)Math.Round(size * (0.15f + fillRatio * 0.75f)), 1, size);
                var sideFrontier = new List<Point>(pool.Count);
                foreach (var p in pool)
                {
                    if (IsInSideBand(p.X, p.Y, size, side, sideDepth))
                        sideFrontier.Add(p);
                }

                if (sideFrontier.Count > 0)
                    pool = sideFrontier;

                var normal = GetSideUnitVector(side);
                var center = size * 0.5f;
                var weights = new float[pool.Count];
                var totalWeight = 0f;
                for (var i = 0; i < pool.Count; i++)
                {
                    var p = pool[i];
                    var vx = p.X + 0.5f - center;
                    var vy = p.Y + 0.5f - center;
                    var dot = vx * normal.X + vy * normal.Y;
                    var normalized = dot / Math.Max(1f, center);
                    var w = Math.Clamp(1.0f + normalized, 0.2f, 2.4f);
                    weights[i] = w;
                    totalWeight += w;
                }

                if (totalWeight <= 1e-6f)
                    return pool[rng.Next(pool.Count)];

                var roll = (float)rng.NextDouble() * totalWeight;
                for (var i = 0; i < pool.Count; i++)
                {
                    roll -= weights[i];
                    if (roll <= 0f)
                        return pool[i];
                }

                return pool[^1];
            }

            return pool[rng.Next(pool.Count)];
        }

        private static bool IsInSideBand(int x, int y, int size, VoxelErosionSide side, int depth)
        {
            var eastMinX = size - depth;
            var westMaxX = depth - 1;
            var southMinY = size - depth;
            var northMaxY = depth - 1;
            return side switch
            {
                VoxelErosionSide.North => y <= northMaxY,
                VoxelErosionSide.NorthEast => x >= eastMinX && y <= northMaxY,
                VoxelErosionSide.East => x >= eastMinX,
                VoxelErosionSide.SouthEast => x >= eastMinX && y >= southMinY,
                VoxelErosionSide.South => y >= southMinY,
                VoxelErosionSide.SouthWest => x <= westMaxX && y >= southMinY,
                VoxelErosionSide.West => x <= westMaxX,
                VoxelErosionSide.NorthWest => x <= westMaxX && y <= northMaxY,
                _ => false
            };
        }

        private static bool IsFrontierSolid(int x, int y, int size, bool[] filled)
        {
            if (filled[y * size + x])
                return false;

            for (var oy = -1; oy <= 1; oy++)
            for (var ox = -1; ox <= 1; ox++)
            {
                if (ox == 0 && oy == 0)
                    continue;

                var nx = x + ox;
                var ny = y + oy;
                if (nx < 0 || ny < 0 || nx >= size || ny >= size)
                    return true;
                if (filled[ny * size + nx])
                    return true;
            }

            return false;
        }

        private static void BlitStampIntoDeltaMask(
            byte[] deltaBits,
            bool[] filled,
            int destSize,
            byte[] stampAlpha,
            int stampSize,
            int centerX,
            int centerY,
            int targetDiameter,
            bool reverse)
        {
            var targetSize = Math.Max(1, targetDiameter);
            var half = targetSize / 2;
            var startX = centerX - half;
            var startY = centerY - half;
            for (var y = 0; y < targetSize; y++)
            for (var x = 0; x < targetSize; x++)
            {
                var dx = startX + x;
                var dy = startY + y;
                if (dx < 0 || dy < 0 || dx >= destSize || dy >= destSize)
                    continue;

                var sx = x * stampSize / targetSize;
                var sy = y * stampSize / targetSize;
                if (stampAlpha[sy * stampSize + sx] == 0)
                    continue;

                var idx = dy * destSize + dx;
                if (!reverse)
                {
                    if (filled[idx])
                        continue;
                    if (VoxelErosionState.SetRemoved(deltaBits, destSize, dx, dy))
                        filled[idx] = true;
                }
                else
                {
                    if (!filled[idx])
                        continue;
                    if (VoxelErosionState.SetRemoved(deltaBits, destSize, dx, dy))
                        filled[idx] = false;
                }
            }
        }
    }

    internal static byte[] BuildErosionDeltaForTest(
        ErosionOperationRequest request,
        VoxelErosionState? existing,
        int maskSize,
        double quantum,
        int randomSeed = 123,
        byte[][]? stampMasks = null,
        int? stampMaskSize = null)
    {
        var rng = new System.Random(randomSeed);
        var masks = stampMasks ?? ProceduralSplatMaskFactory.BuildAlphaMasks(ErosionStampMaskSize, ErosionStampVariants);
        var maskSizePx = stampMaskSize ?? ErosionStampMaskSize;
        return ErosionMaskOperationBuilder.BuildMask(
            request,
            existing,
            maskSize,
            quantum,
            masks,
            maskSizePx,
            rng).MaskBits;
    }

    private byte[] CapDeltaByCurrentHp(
        byte[] deltaBits,
        VoxelErosionState? existing,
        long absX,
        long absY,
        long absZ,
        int maskSize)
    {
        var hpFraction = _sessionController.GetVoxelHpFraction(absX, absY, absZ);
        if (hpFraction <= 0.0)
            return deltaBits;

        var totalPixels = maskSize * maskSize;
        var existingRemoved = Math.Clamp(existing?.RemovedPixelCount ?? 0, 0, totalPixels);

        // Keep at least one solid pixel while voxel HP is still above zero.
        var capFraction = Math.Clamp(1.0 - hpFraction + 0.01, 0.0, 0.999);
        var maxRemovedWhileAlive = Math.Min(totalPixels - 1, (int)Math.Floor(totalPixels * capFraction));
        if (existingRemoved >= maxRemovedWhileAlive)
            return new byte[deltaBits.Length];

        var remainingBudget = maxRemovedWhileAlive - existingRemoved;
        var capped = new byte[deltaBits.Length];
        var added = 0;
        for (var y = 0; y < maskSize; y++)
        for (var x = 0; x < maskSize; x++)
        {
            if (!VoxelErosionState.IsRemoved(deltaBits, maskSize, x, y))
                continue;

            if (added >= remainingBudget)
                continue;

            if (VoxelErosionState.SetRemoved(capped, maskSize, x, y))
                added++;
        }

        return capped;
    }

    private static readonly System.Random _depositRng = new();

    private void DepositMinedMaterial(MineVoxelResult result, VoxelErosionSide side)
    {
        if (_miningYield is null) return;
        var chunk = _miningYield.CreateChunkYield(result);
        if (chunk is null) return;

        var digState = _sessionController.CurrentDigState;
        if (digState is null)
        {
            _characterService.AddResourceChunkToCurrentCharacter(chunk);
            return;
        }

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + world.Player.Y);
        var chunkWorldPos = ComputeChunkSpawnPosition(
            _depositRng,
            playerAbsX,
            playerAbsY,
            result.AbsX,
            result.AbsY,
            side);
        chunk.X = chunkWorldPos.X;
        chunk.Y = chunkWorldPos.Y;
        chunk.Z = (float)result.AbsZ;
        chunk.IsActive = true;
        digState.ResourceChunks.Add(chunk);
    }

    internal static Vector2 ComputeChunkSpawnPosition(
        System.Random rng,
        float playerAbsX,
        float playerAbsY,
        long voxelAbsX,
        long voxelAbsY,
        VoxelErosionSide? preferredSide = null)
    {
        var side = preferredSide ?? ResolveErosionSide(playerAbsX, playerAbsY, voxelAbsX, voxelAbsY);
        var normal = GetSideUnitVector(side);
        var tangent = new Vector2(-normal.Y, normal.X);
        var tileCenter = new Vector2(voxelAbsX + 0.5f, voxelAbsY + 0.5f);

        var normalOffset = 0.46f + (float)(rng.NextDouble() - 0.5) * 0.06f;
        var tangentOffset = (float)(rng.NextDouble() - 0.5) * 0.18f;
        var candidate = tileCenter + normal * normalOffset + tangent * tangentOffset;
        return ClampToEdgeBand(candidate, voxelAbsX, voxelAbsY, side, 0.18f);
    }

    private static Vector2 GetSideUnitVector(VoxelErosionSide side)
        => side switch
        {
            VoxelErosionSide.North => new Vector2(0f, -1f),
            VoxelErosionSide.NorthEast => Vector2.Normalize(new Vector2(1f, -1f)),
            VoxelErosionSide.East => new Vector2(1f, 0f),
            VoxelErosionSide.SouthEast => Vector2.Normalize(new Vector2(1f, 1f)),
            VoxelErosionSide.South => new Vector2(0f, 1f),
            VoxelErosionSide.SouthWest => Vector2.Normalize(new Vector2(-1f, 1f)),
            VoxelErosionSide.West => new Vector2(-1f, 0f),
            VoxelErosionSide.NorthWest => Vector2.Normalize(new Vector2(-1f, -1f)),
            _ => new Vector2(0f, 1f)
        };

    private static Vector2 ClampToEdgeBand(Vector2 point, long voxelAbsX, long voxelAbsY, VoxelErosionSide side, float bandDepth)
    {
        var minX = voxelAbsX;
        var maxX = voxelAbsX + 1f;
        var minY = voxelAbsY;
        var maxY = voxelAbsY + 1f;
        var edgeMinX = maxX - bandDepth;
        var edgeMaxX = minX + bandDepth;
        var edgeMinY = maxY - bandDepth;
        var edgeMaxY = minY + bandDepth;

        var x = Math.Clamp(point.X, minX, maxX);
        var y = Math.Clamp(point.Y, minY, maxY);
        switch (side)
        {
            case VoxelErosionSide.North:
                y = Math.Clamp(y, minY, edgeMaxY);
                break;
            case VoxelErosionSide.NorthEast:
                x = Math.Clamp(x, edgeMinX, maxX);
                y = Math.Clamp(y, minY, edgeMaxY);
                break;
            case VoxelErosionSide.East:
                x = Math.Clamp(x, edgeMinX, maxX);
                break;
            case VoxelErosionSide.SouthEast:
                x = Math.Clamp(x, edgeMinX, maxX);
                y = Math.Clamp(y, edgeMinY, maxY);
                break;
            case VoxelErosionSide.South:
                y = Math.Clamp(y, edgeMinY, maxY);
                break;
            case VoxelErosionSide.SouthWest:
                x = Math.Clamp(x, minX, edgeMaxX);
                y = Math.Clamp(y, edgeMinY, maxY);
                break;
            case VoxelErosionSide.West:
                x = Math.Clamp(x, minX, edgeMaxX);
                break;
            case VoxelErosionSide.NorthWest:
                x = Math.Clamp(x, minX, edgeMaxX);
                y = Math.Clamp(y, minY, edgeMaxY);
                break;
        }

        return new Vector2(x, y);
    }

    private (double Damage, float Interval, bool HasWeapon) ResolveMiningSwing()
    {
        if (_combatDamage is null || _definitionStore is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: services not initialised");
            return (0, 0.15f, false);
        }

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: no current character");
            return (0, 0.15f, false);
        }

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: no weapon in MainHand slot");
            return (0, 0.15f, false);
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null)
        {
            System.Diagnostics.Debug.WriteLine($"ResolveMiningSwing: weapon item {weaponId.Value} not found in item storage");
            return (0, 0.15f, false);
        }

        var wielder = character;
        var injStr = _sessionController.GetPlayerInjuryModifiers().StrengthMultiplier;
        var damage = _combatDamage.ComputeSwingDamage(weapon, wielder, injStr);
        var interval = _combatDamage.ComputeSwingInterval(weapon, wielder);
        System.Diagnostics.Debug.WriteLine($"ResolveMiningSwing: damage={damage:F2} interval={interval:F3}");
        return (damage, interval, true);
    }

    private double ResolveOreResistance(int tileX, int tileY, bool underground)
    {
        if (_combatDamage is null)
            throw new InvalidOperationException("MiningDamageService is not initialised.");
        var materialId = _sessionController.PeekMaterialAt(tileX, tileY, underground);
        if (materialId == default)
            throw new InvalidOperationException($"Missing material id for dig target ({tileX},{tileY}) underground={underground}.");
        return _combatDamage.ComputeOreResistance(materialId);
    }

    private SwingContext PrepareSwingContext(bool underground)
    {
        if (_combatDamage is null || _definitionStore is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var wielder = character;
        var injStr = _sessionController.GetPlayerInjuryModifiers().StrengthMultiplier;
        var damage = _combatDamage.ComputeSwingDamage(weapon, wielder, injStr);
        var interval = _combatDamage.ComputeSwingInterval(weapon, wielder);
        // Injury: slower attack rate (longer interval), not less damage
        var injAtk = _sessionController.GetPlayerInjuryAttackSpeedMultiplier();
        interval = interval / MathF.Max(injAtk, 0.1f);
        interval = MathF.Max(0.08f, MathF.Min(interval, 1.5f));

        return new SwingContext
        {
            HasWeapon = true,
            Interval = interval,
            FallbackDamage = damage,
            Character = character,
            Weapon = weapon,
            Wielder = wielder
        };
    }

    private (double EffectiveDamage, double OreResistance) ExecuteOrchestratedSwing(
        SwingContext ctx, int tileX, int tileY, bool underground)
    {
        var oreRes = ResolveOreResistance(tileX, tileY, underground);

        if (_combatOrchestrator is null || ctx.Character is null || ctx.Weapon is null || ctx.Wielder is null)
            throw new InvalidOperationException("Mining swing orchestrator context is not fully initialised.");
        if (_combatDamage is null)
            throw new InvalidOperationException("MiningDamageService is not initialised.");

        var materialId = _sessionController.PeekMaterialAt(tileX, tileY, underground);
        if (materialId == default)
            throw new InvalidOperationException($"Missing material id for orchestrated swing target ({tileX},{tileY}) underground={underground}.");
        var hardness = _combatDamage.GetOreHardness(materialId);

        var injStr = _sessionController.GetPlayerInjuryModifiers().StrengthMultiplier;
        var request = new MiningSwingRequest(
            ctx.Wielder,
            ctx.Weapon,
            materialId,
            hardness,
            Tick: Environment.TickCount64,
            InjuryStrengthMultiplier: injStr);

        var swingResult = _combatOrchestrator.ExecuteSwing(request);

        ctx.Character.StaminaCurrent = swingResult.UpdatedWielder.StaminaCurrent;
        ctx.Character.LifeforceCurrent = swingResult.UpdatedWielder.LifeforceCurrent;
        _characterService.ItemStorage.StoreItem(swingResult.UpdatedWeapon);

        if (!swingResult.Succeeded)
        {
            var blockMsg = swingResult.BlockReason switch
            {
                SwingBlockReason.WeaponBroken => "Weapon broken!",
                SwingBlockReason.HandlingTooLow => "Can't control weapon!",
                SwingBlockReason.InsufficientStamina => "Too exhausted!",
                _ => "Can't swing!"
            };
            ShowSwingFloatingText(blockMsg, Color.OrangeRed);
            return (0, oreRes);
        }

        var vis = SwingAnimState.Duration / MathF.Max(_sessionController.GetPlayerInjuryAttackSpeedMultiplier(), 0.1f);
        _swingAnim.Activate(vis, AttackId.Forward);
        _onMiningLimbSwingVisual?.Invoke();

        if (swingResult.WeaponBroken)
        {
            ShowSwingFloatingText("Weapon broken!", Color.Red);
            _invalidateWeaponCache();
        }
        else if (swingResult.PartsDetached.Count > 0)
        {
            ShowSwingFloatingText($"Part detached! ({swingResult.PartsDetached.Count})", Color.Orange);
            SpawnDroppedParts(swingResult.DetachedPartSnapshots);
            _invalidateWeaponCache();
        }
        else if (swingResult.WeaponConditionAfter < 0.25 && swingResult.WeaponConditionBefore >= 0.25)
        {
            ShowSwingFloatingText("Weapon critical!", Color.OrangeRed);
        }
        else if (swingResult.WeaponConditionAfter < 0.5 && swingResult.WeaponConditionBefore >= 0.5)
        {
            ShowSwingFloatingText("Weapon damaged", Color.Yellow);
        }

        ProcessSwingEvents(swingResult.Events);

        return (swingResult.EffectiveDamage, oreRes);
    }

    private void ProcessSwingEvents(IReadOnlyList<IGameEvent> events)
    {
        foreach (var evt in events)
        {
            switch (evt.EventType)
            {
                case "PART_SPENT":       ShowSwingFloatingText("Blade dulled!", Color.Orange); break;
                case "ITEM_BROKEN":      ShowSwingFloatingText("Weapon broken!", Color.Red); break;
                case "JOINT_FAILED":     ShowSwingFloatingText("Part detached!", Color.Orange); break;
                case "INSTABILITY_CRITICAL":  ShowSwingFloatingText("Magic unstable!", Color.MediumPurple); break;
                case "INSTABILITY_COLLAPSE":  ShowSwingFloatingText("Magic collapsed!", Color.DarkViolet); break;
                case "MAGIC_EXHAUSTED":  ShowSwingFloatingText("Magic fading!", Color.MediumPurple); break;
                case "CASCADE_DETACH":   ShowSwingFloatingText("Cascade failure!", Color.OrangeRed); break;
            }
        }
    }

    private void ShowSwingFloatingText(string message, Color color)
    {
        _floatingTextMgr.Spawn(message,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f), lifetime: 1.2f);
    }

    private void SpawnDroppedParts(IReadOnlyList<DetachedPartSnapshot> snapshots)
    {
        if (snapshots.Count == 0 || _definitionStore is null) return;

        _itemRenderer ??= new ItemRenderer(_definitionStore);

        var rng = new System.Random();
        var seg = _sessionController.World.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + _sessionController.World.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + _sessionController.World.Player.Y);

        var digState = _sessionController.CurrentDigState;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = digState?.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? 0;
        var dungeonIndex = digState?.DungeonLayout?.ResolveLevelInfo(playerAbsZ)?.DungeonIndex ?? 0;

        foreach (var snap in snapshots)
        {
            var offsetX = (float)(rng.NextDouble() * 2.0 - 1.0) * 1.5f;
            var offsetY = (float)(rng.NextDouble() * 2.0 - 1.0) * 1.5f;
            var rt = _itemRenderer.RenderPart(snap.Part, 48, 48);

            _droppedParts.Add(new DroppedPart
            {
                Part = snap.Part,
                WorldX = playerAbsX + offsetX,
                WorldY = playerAbsY + offsetY,
                Texture = rt,
                DepthLevel = depthLevel,
                DungeonIndex = dungeonIndex,
                IsActive = true
            });
        }
    }

    // â”€â”€ Private context struct â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private readonly struct SwingContext
    {
        public bool HasWeapon { get; init; }
        public float Interval { get; init; }
        public double FallbackDamage { get; init; }
        public Character? Character { get; init; }
        public ItemInstance? Weapon { get; init; }
        public ICreatureStats? Wielder { get; init; }
    }
}
