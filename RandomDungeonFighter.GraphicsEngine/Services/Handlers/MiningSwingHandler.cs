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
    // ── Services (read-only references) ─────────────────────────────────────
    private readonly MiningYieldService? _miningYield;
    private readonly MiningDamageService? _combatDamage;
    private readonly IMiningSwingOrchestrator? _combatOrchestrator;
    private readonly IDefinitionStore? _definitionStore;
    private readonly CharacterService _characterService;
    private readonly GameSessionController _sessionController;
    private readonly FloatingTextManager _floatingTextMgr;

    // ── Mutable scene state ─────────────────────────────────────────────────
    private readonly SwingAnimState _swingAnim;
    private readonly List<DroppedPart> _droppedParts;

    // ── Local mutable state ─────────────────────────────────────────────────
    public float DigCooldown;
    public float CurrentDigInterval = 0.15f;
    public float NoWeaponMessageCooldown;

    // ── Callbacks into scene ────────────────────────────────────────────────
    private readonly Func<bool> _isMouseOverHud;
    private readonly Action? _onMiningLimbSwingVisual;
    private readonly Action _invalidateWeaponCache;
    private readonly SoundService? _soundService;

    // ── Rendering helpers ────────────────────────────────────────────────────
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

    // ── Public entry points ──────────────────────────────────────────────────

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

    // ── Private helpers ──────────────────────────────────────────────────────

    private void HandleMineResult(MineVoxelResult result, int tileX, int tileY)
    {
        if (!result.Success) return;

        var tileSize = _sessionController.Session.Config.SegmentSizeTiles; // not pixel size — use cameraPx indirectly
        // floating text position is computed relative to canvas; pass raw tile coords
        // (the scene's _tileSize and _cameraPx are not available here; use screen-centre fallback)
        var hpText = result.VoxelBroken ? "0" : $"{result.RemainingHp:F0}";
        _floatingTextMgr.Spawn(hpText,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.45f), lifetime: 1.0f);

        // Every hit removes volume and yields material (dimension-based mining)
        RecordErosionProgress(result);

        if (result.RemovedVolume > 0)
            DepositMinedMaterial(result);
    }

    private void RecordErosionProgress(MineVoxelResult result)
    {
        if (result.RemovedVolume <= 0 || result.VoxelBroken)
            return;

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + world.Player.Y);
        var side = ResolveErosionSide(playerAbsX, playerAbsY, result.AbsX, result.AbsY);
        var stampBits = BuildErosionStampMask(result, side);
        _sessionController.ApplyVoxelErosionMask(
            result.AbsX, result.AbsY, result.AbsZ,
            GameSessionController.ErosionMaskResolutionPixels,
            GameSessionController.ErosionMaskResolutionPixels,
            stampBits);
    }

    internal static VoxelErosionSide ResolveErosionSide(float playerAbsX, float playerAbsY, long voxelAbsX, long voxelAbsY)
    {
        var centerX = voxelAbsX + 0.5f;
        var centerY = voxelAbsY + 0.5f;
        var dx = playerAbsX - centerX;
        var dy = playerAbsY - centerY;
        var absDx = Math.Abs(dx);
        var absDy = Math.Abs(dy);
        if (absDx < 1e-5f && absDy < 1e-5f)
            return VoxelErosionSide.South;

        // 8-way split using tangent boundaries at 22.5° and 67.5°.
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

    private const int ErosionStampMaskSize = 48;
    private const int ErosionStampVariants = 8;
    private static readonly byte[][] _erosionStampMasks =
        ProceduralSplatMaskFactory.BuildAlphaMasks(ErosionStampMaskSize, ErosionStampVariants);
    private static readonly System.Random _erosionStampRng = new();

    private byte[] BuildErosionStampMask(MineVoxelResult result, VoxelErosionSide side)
    {
        var maskSize = GameSessionController.ErosionMaskResolutionPixels;
        var packedSize = VoxelErosionState.PackedByteCount(maskSize, maskSize);
        var stampBits = new byte[packedSize];
        var quantum = GameSessionController.GetChunkEmissionQuantumVolumeForMiningVisuals();
        var stampCount = Math.Max(1, (int)Math.Round(result.RemovedVolume / Math.Max(quantum, 1e-12)));
        stampCount = Math.Min(stampCount, 16);

        var perStampVolume = result.RemovedVolume / stampCount;
        var sideMetres = Math.Cbrt(Math.Max(0.0, perStampVolume));
        var tileFraction = sideMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;
        var stampDiameter = Math.Max(2, (int)Math.Round(maskSize * tileFraction));
        stampDiameter = Math.Min(stampDiameter, maskSize);

        var fillRatio = 0.0f;
        if (_sessionController.TryGetVoxelErosionState(result.AbsX, result.AbsY, result.AbsZ, out var existing)
            && existing.Width > 0 && existing.Height > 0)
        {
            var total = existing.Width * existing.Height;
            if (total > 0)
                fillRatio = (float)Math.Clamp((double)existing.RemovedPixelCount / total, 0.0, 1.0);
        }

        var sideDepth = Math.Max(1, (int)Math.Round(maskSize * (0.18f + fillRatio * 0.62f)));
        sideDepth = Math.Min(sideDepth, maskSize);

        for (var i = 0; i < stampCount; i++)
        {
            var variant = _erosionStampRng.Next(ErosionStampVariants);
            var cx = 0;
            var cy = 0;
            switch (side)
            {
                case VoxelErosionSide.North:
                    cx = _erosionStampRng.Next(maskSize);
                    cy = _erosionStampRng.Next(sideDepth);
                    break;
                case VoxelErosionSide.NorthEast:
                    cx = maskSize - 1 - _erosionStampRng.Next(sideDepth);
                    cy = _erosionStampRng.Next(sideDepth);
                    break;
                case VoxelErosionSide.East:
                    cx = maskSize - 1 - _erosionStampRng.Next(sideDepth);
                    cy = _erosionStampRng.Next(maskSize);
                    break;
                case VoxelErosionSide.SouthEast:
                    cx = maskSize - 1 - _erosionStampRng.Next(sideDepth);
                    cy = maskSize - 1 - _erosionStampRng.Next(sideDepth);
                    break;
                case VoxelErosionSide.South:
                    cx = _erosionStampRng.Next(maskSize);
                    cy = maskSize - 1 - _erosionStampRng.Next(sideDepth);
                    break;
                case VoxelErosionSide.SouthWest:
                    cx = _erosionStampRng.Next(sideDepth);
                    cy = maskSize - 1 - _erosionStampRng.Next(sideDepth);
                    break;
                case VoxelErosionSide.West:
                    cx = _erosionStampRng.Next(sideDepth);
                    cy = _erosionStampRng.Next(maskSize);
                    break;
                case VoxelErosionSide.NorthWest:
                    cx = _erosionStampRng.Next(sideDepth);
                    cy = _erosionStampRng.Next(sideDepth);
                    break;
            }

            BlitStampIntoPackedMask(stampBits, maskSize, _erosionStampMasks[variant], ErosionStampMaskSize, cx, cy, stampDiameter);
        }

        return stampBits;
    }

    private static void BlitStampIntoPackedMask(
        byte[] destBits,
        int destSize,
        byte[] stampAlpha,
        int stampSize,
        int centerX,
        int centerY,
        int targetDiameter)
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

            VoxelErosionState.SetRemoved(destBits, destSize, dx, dy);
        }
    }

    private static readonly System.Random _depositRng = new();

    private void DepositMinedMaterial(MineVoxelResult result)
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
            result.AbsY);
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
        long voxelAbsY)
    {
        var side = ResolveErosionSide(playerAbsX, playerAbsY, voxelAbsX, voxelAbsY);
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

    // ── Private context struct ───────────────────────────────────────────────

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
