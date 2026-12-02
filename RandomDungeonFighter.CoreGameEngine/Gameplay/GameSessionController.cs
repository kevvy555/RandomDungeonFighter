using System;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>
/// Result of a player-initiated voxel mining action.
/// <see cref="MaterialId"/> identifies the material that was at the voxel; callers
/// can use it to create a <see cref="Items.Processing.Records.MaterialInstance"/>
/// and add it to the player's inventory.
/// <see cref="VoxelBroken"/> indicates whether the voxel was fully destroyed this hit.
/// <see cref="RemainingHp"/> is the HP left on the voxel (0 when broken).
/// <see cref="RemovedVolume"/> is the volume (m) removed this hit, used to size the resource chunk.
/// </summary>
public readonly record struct MineVoxelResult(
    bool Success,
    DefinitionId MaterialId,
    long AbsX, long AbsY, long AbsZ,
    bool VoxelBroken = true,
    double RemainingHp = 0.0,
    double RemovedVolume = 0.0);

public sealed class GameSessionController
{
    private readonly MultiplayerManager _multiplayer;
    private PhysicalPlayerMotion? _physicalMotion;
    private PhysicalExcavation? _physicalExcavation;
    private PhysicalMovementSnapshot? _restoredPhysical;
    private float _physicalJumpHeight;
    private float _physicalJumpFacing;
    private float _physicalJumpSpeed;
    private bool _physicalJumpHeld;
    private readonly CharacterService? _characterService;
    private InjuryEffectService? _injuryEffectService;
    private IInjuryEffectDefinitionService? _injuryDefService;
    private int _activeMapLayer;
    private int _playerLayer;
    private double _zSliceZ = double.NaN;

    // Rolling-ball surface mode: player position on sphere as spherical coordinates
    private bool _surfaceMode;
    private bool _surfaceModeChecked;
    private bool _undergroundMode; // true when inside a sphere (cross-section mining view)
    private double _sphereTheta = double.NaN; // polar angle (0 = north pole, ? = south pole)
    private double _spherePhi;                // azimuthal angle (longitude)
    private byte[,]? _surfaceTileTypes;       // 0 = rock, 1 = grass (per density-map tile)
    private float[,]? _surfaceTileLat;         // per-tile latitude on sphere (debug display)
    private float[,]? _surfaceTileLon;         // per-tile longitude on sphere (debug display)
    private double _surfaceAltitude;           // tiles above sphere surface (0 = on ground)
    private float _surfaceCollisionRadius;      // stored when entering underground, restored on exit
    private bool[,]? _surfaceDugOverlay;        // per-tile overlay: true if dug area below surface
    private bool[,]? _surfaceEntryOverlay;      // per-tile overlay: true if surface dungeon entry (stairs)
    private int _currentSurfaceEntryIndex = -1; // index into VoxelDigState.SurfaceEntryPositions for Q/E cycling
    private int _lastDigInwardTiles;              // depth in tiles from surface to dig Z-slice (0 = never entered)
    private double _digEntryTheta;                // ? at underground entry point (for surface overlay)
    private double _digEntryPhi;                  // ? at underground entry point (for surface overlay)
    private long _digEntrySegX;                    // segment X of underground entry
    private long _digEntrySegY;                    // segment Y of underground entry
    private int _digEntryCenterTileX;              // tile X of underground entry within segment
    private int _digEntryCenterTileY;              // tile Y of underground entry within segment
    private double _digEntryZSlice;                 // Z-slice value at underground entry point
    private int _digEntryDepthSign;                  // +1 or -1: sign to orient depth so positive = deeper into planet
    private float _surfaceFracPhi;                    // fractional grid offset (phi) computed inside ApplySurfaceProjection
    private float _surfaceFracTheta;                  // fractional grid offset (theta) computed inside ApplySurfaceProjection
    private double _unwrappedPhi;                      // cumulative phi without Atan2 branch-cut jumps (for grid computation)
    private double _unwrappedTheta;                    // cumulative theta without branch-cut jumps (for grid computation)
    private double _digEntryUnwrappedPhi;               // unwrapped phi at underground entry (for branch-cut-safe exit)
    private double _digEntryUnwrappedTheta;             // unwrapped theta at underground entry (for branch-cut-safe exit)

    // Free-flight space mode
    private bool _spaceMode;
    private double _spaceX, _spaceY, _spaceZ;
    private double _spaceVX, _spaceVY, _spaceVZ; // velocity (segment-coordinate units/sec)
    private double _spaceEntryGraceTimer;            // seconds remaining before re-entry is allowed
    private const double SpaceTransitionAltitude = 10.0;
    private const double SurfaceReentryDistance = 0.3;
    private const double SpaceSpeedMultiplier = SpaceFlightPhysics.ThrustMultiplier;
    private const double SpaceEntryGracePeriod = 2.0; // seconds after entering space before re-entry can trigger
    private const double EscapeVelocityMultiplier = 0.5; // outward velocity given on space entry (segment-units/sec)

    // Voxel HP tracking for multi-hit mining: current HP and max HP per voxel
    private readonly System.Collections.Generic.Dictionary<(long, long, long), (double Current, double Max)> _voxelHp = new();

    /// <summary>
    /// Returns the remaining HP fraction (0.01.0) for the voxel at the given absolute
    /// coordinates. Returns 1.0 if the voxel has never been hit or is not tracked.
    /// </summary>
    public double GetVoxelHpFraction(long absX, long absY, long absZ)
    {
        var key = (absX, absY, absZ);
        if (!_voxelHp.TryGetValue(key, out var entry) || entry.Max <= 0)
            return 1.0;
        return System.Math.Clamp(entry.Current / entry.Max, 0.0, 1.0);
    }

    public RandomDungeonFighter.CoreGameEngine.Pathfinding.PhysicalPathfinder PhysicalNavigation =>
        _physicalMotion?.Navigation ?? throw new InvalidOperationException("Physical movement is not enabled.");

    public GameSession Session { get; }
    public SegmentWorld World { get; private set; }

    /// <summary>
    /// The spatial manager for this session. Null when using the legacy (non-spatial) path.
    /// </summary>
    public SpatialManager? Spatial { get; }

    public int PlayerLayer => _playerLayer;
    public bool IsPlaying { get; set; } = true;
    public float SpeedTilesPerSecond { get; set; } = 6f; // base walking speed (halved from 12)

    /// <summary>
    /// The effective movement speed this frame after all multipliers (run, exhaustion,
    /// blood loss, injury, collision). Zero when not moving. Consumed by the animation
    /// pipeline to scale walk/run playback rate.
    /// </summary>
    public float EffectiveSpeedTilesPerSecond { get; private set; }
    public System.Numerics.Vector2 PhysicalLocalTravel {get;private set;}

    /// <summary>
    /// Per-frame stride speed multiplier set by the animation system.
    /// Oscillates around 1.0 within each walk step to sync body displacement with leg phase.
    /// </summary>
    public float StrideSpeedMultiplier { get; set; } = 1f;

    /// <summary>Facing angle in radians. 0 = up (negative Y on screen), increases clockwise.</summary>
    public float FacingAngle { get; set; }

    /// <summary>Turn speed in radians per second.</summary>
    public float TurnSpeed { get; set; } = 4f;

    // ?? Sprint / Stamina / Jump ??
    private const float RunSpeedMultiplier = 3f;        // 3x walk speed when sprinting
    private const float ExhaustedSpeedMultiplier = 0.5f; // half speed when stamina is 0
    private const float WalkStaminaDrain = 6f;           // stamina/sec while walking (exceeds regen)
    private const float RunStaminaDrain = 20f;           // 20/sec while sprinting
    private const float JumpSpeedMultiplier = 6f;        // 6 walk speed during leap
    private const float JumpBaseDuration = 0.35f;        // seconds for a base-strength jump
    private const float JumpBaseDistance = 2f;            // tiles for a base-strength jump (Strength=10)
    private const float JumpStrengthScale = 0.1f;        // extra tiles per Strength point above 10

    /// <summary>True when the player is currently sprinting.</summary>
    public PhysicalClearanceShape PhysicalClearance=>_physicalMotion?.Clearance??new PhysicalClearanceShape(PhysicalActorCollision.Radius(World.Player.CollisionRadius));
    public float PhysicalCollisionRadius=>PhysicalClearance.Radius;
    public PhysicalAnatomyCalibration? AnatomyCalibration {get;}
    public PhysicalClearanceShape ResolveMonsterClearance(MonsterInstance actor)=>
        AnatomyCalibration?.StandingShape(actor)??new PhysicalClearanceShape(PhysicalActorCollision.Radius(actor.CollisionRadius));
    private bool _activePhysicalVerticalMotion;
    private float _acceptedVerticalSpeed;
    public float PhysicalVerticalSpeed=>_activePhysicalVerticalMotion?_acceptedVerticalSpeed:_physicalMotion?.SignedVerticalSpeed??0;
    public PhysicalGroundState PhysicalMotionState
    {
        get
        {
            if(_physicalMotion is not { } motion)return PhysicalGroundState.Unavailable;
            if(motion.Context==PhysicalMovementContext.Space)return PhysicalGroundState.Space;
            if(IsJumping)return PhysicalGroundState.Jumping;
            if(_activePhysicalVerticalMotion&&motion.CanContinueVerticalMotion)
                return motion.Context==PhysicalMovementContext.Surface?PhysicalGroundState.SurfaceThrust:PhysicalGroundState.Climbing;
            return motion.IsSupported?PhysicalGroundState.Grounded:PhysicalGroundState.Falling;
        }
    }
    public bool IsPhysicalGrounded => PhysicalMotionState==PhysicalGroundState.Grounded;
    public bool IsRunning { get; private set; }

    /// <summary>True when the player is currently mid-jump.</summary>
    public bool IsJumping { get; private set; }

    /// <summary>Jump progress 0..1 (0=start, 0.5=apex, 1=landed).</summary>
    public float JumpProgress { get; private set; }

    /// <summary>True when stamina is fully exhausted (cannot run, walk at half speed).</summary>
    public bool IsExhausted { get; private set; }

    private float _jumpTimer;
    private float _jumpDuration;
    private float _jumpDirX, _jumpDirY; // normalised world-space jump direction
    private InputState _jumpSurfaceInput; // locked input state for surface-mode jumps

    /// <summary>True when the player is walking on a sphere surface (rolling-ball mode).</summary>
    public bool IsSurfaceMode => _physicalMotion is { } motion ? motion.Context == PhysicalMovementContext.Surface : _surfaceMode;

    /// <summary>Polar angle on the sphere (0 = north pole, ? = south pole).</summary>
    public double SphereTheta => _sphereTheta;

    /// <summary>Azimuthal angle on the sphere (longitude, 0 to 2?).</summary>
    public double SpherePhi => _spherePhi;

    /// <summary>Per-tile surface type for the current density map (0 = rock, 1 = grass). Null when not in surface mode.</summary>
    public byte[,]? SurfaceTileTypes => _surfaceTileTypes;

    /// <summary>Per-tile latitude on the sphere in degrees (-90 to 90). Null when not in surface mode.</summary>
    public float[,]? SurfaceTileLat => _surfaceTileLat;

    /// <summary>Per-tile longitude on the sphere in degrees (-180 to 180). Null when not in surface mode.</summary>
    public float[,]? SurfaceTileLon => _surfaceTileLon;

    /// <summary>Altitude above the sphere surface in tile units (0 = on ground).</summary>
    public double SurfaceAltitude => _surfaceAltitude;

    /// <summary>True when the player is in free-flight space mode (between celestial bodies).</summary>
    public bool IsSpaceMode => _physicalMotion is { } motion ? motion.Context == PhysicalMovementContext.Space : _spaceMode;

    /// <summary>True when the player is underground inside a sphere (cross-section mining view).</summary>
    public bool IsUndergroundMode => _physicalMotion is { } motion ? motion.Context == PhysicalMovementContext.Underground : _undergroundMode;

    /// <summary>
    /// True when the player is underground and standing on a dungeon entrance tile
    /// (JunctionEntrance). Used by the UI to show a "Leave Dungeon" prompt.
    /// </summary>
    public bool IsOnDungeonEntrance
    {
        get
        {
            if(_physicalMotion is { } motion)return motion.IsAtDungeonEntrance;
            if (!_undergroundMode) return false;
            var map = World.Map;
            var px = (int)MathF.Floor(World.Player.X);
            var py = (int)MathF.Floor(World.Player.Y);
            if (px < 0 || py < 0 || px >= map.Width || py >= map.Height) return false;
            return (VoxelTileType)map.AtType(px, py) == VoxelTileType.JunctionEntrance;
        }
    }

    /// <summary>
    /// Current underground Z level relative to the sphere centre (0 = centre of planet,
    /// positive = above centre, negative = below centre). Decreases toward 0 as the
    /// player digs deeper from the surface toward the core.
    /// </summary>
    public int UndergroundDepthLevel
    {
        get
        {
            if (!_undergroundMode) return 0;
            var sphere = FindSphereShape();
            if (sphere is null) return 0;
            var tileStep = 1.0 / Session.Config.SegmentSizeTiles;
            return (int)Math.Round((_zSliceZ - sphere.CenterZ) / tileStep);
        }
    }

    /// <summary>
    /// Returns the <see cref="CelestialBodyState"/> for the sphere the player is currently in or near.
    /// Null when not on a celestial body.
    /// </summary>
    public CelestialBodyState? CurrentDigState
    {
        get
        {
            if (_physicalMotion is { } motion)
                return motion.BodyId is { } id ? Session.GetDigState(id) : null;
            if (Spatial is null) return null;
            var regions = Spatial.ResolveRegions(World.Player.Position.Segment);
            foreach (var r in regions)
                if (r.Shape is SphereRegionShape)
                    return Session.GetDigState(r.Id);
            return null;
        }
    }

    /// <summary>Per-tile overlay: true where a dug area exists below the surface. Null when not in surface mode or no dig data.</summary>
    public bool[,]? SurfaceDugOverlay => _surfaceDugOverlay;

    /// <summary>Per-tile overlay: true where a surface dungeon entry (stairs) exists. Null when not in surface mode or no entries.</summary>
    public bool[,]? SurfaceEntryOverlay => _surfaceEntryOverlay;

    /// <summary>Current velocity in space mode (segment-coordinate units per second).</summary>
    public (double VX, double VY, double VZ) SpaceVelocity => (_spaceVX, _spaceVY, _spaceVZ);

    private float _stairTransitionCooldown;
    private const float StairTransitionCooldownSecs = 0.15f;

    // Door push-to-open tracking
    private EntityId? _pushingDoorId;
    private float _pushAccumulator;
    private float _pushHighAngle;

    public GameSessionController(GameSession session, MultiplayerManager multiplayer, CharacterService? characterService = null,
        InjuryEffectService? injuryEffectService = null, IInjuryEffectDefinitionService? injuryDefService = null,PhysicalAnatomyCalibration? anatomyCalibration=null)
    {
        AnatomyCalibration=anatomyCalibration;
        Session = session ?? throw new ArgumentNullException(nameof(session));
        _multiplayer = multiplayer ?? throw new ArgumentNullException(nameof(multiplayer));
        _characterService = characterService;
        _injuryEffectService = injuryEffectService;
        _injuryDefService = injuryDefService;
        World = session.World;
        Spatial = session.Spatial;
        if(anatomyCalibration is not null&&!session.IsPhysicalOnly)
            throw new InvalidOperationException("Anatomical calibration requires a continuous physical session.");
        if(!session.IsPhysicalOnly)LoadNeighborMaps();
    }

    public void AdjustWalkSpeed(int direction)
    {
        if(direction is not (1 or -1))throw new ArgumentOutOfRangeException(nameof(direction));
        SpeedTilesPerSecond=Math.Clamp(SpeedTilesPerSecond+direction*2,2,40);
    }

    public void SetCollisionRadius(float radiusTiles)
    {
        World.Player.CollisionRadius = radiusTiles;
    }

    /// <summary>
    /// Captures the current mode and position state into a <see cref="ControllerSnapshot"/>
    /// and stores it on <see cref="Session"/> so it survives scene transitions.
    /// </summary>
    private PhysicalMovementSnapshot? CapturePhysicalSnapshot()
    {
        var snapshot=_physicalMotion?.Capture(FacingAngle)??_restoredPhysical;
        return snapshot is null?null:snapshot with
        {
            MetresPerTile=_physicalMotion is not null?AnatomyCalibration?.MetresPerTile:snapshot.MetresPerTile,
            Jump=IsJumping?new PhysicalJumpSnapshot(_jumpTimer,_jumpDuration,_physicalJumpHeight,_physicalJumpFacing,_jumpSurfaceInput)
            {
                UpwardSpeed=_physicalMotion?.UpwardSpeed??snapshot.Jump?.UpwardSpeed,
                HorizontalSpeed=_physicalMotion is not null?_physicalJumpSpeed:snapshot.Jump?.HorizontalSpeed
            }:null
        };
    }

    public void SaveSnapshot()
    {
        Session.LastControllerSnapshot = new ControllerSnapshot
        {
            Physical = CapturePhysicalSnapshot(),
            PhysicalWalkSpeed = _physicalMotion is null?null:SpeedTilesPerSecond,
            LastPhysicalEntry = _lastPhysicalEntry,
            SurfaceMode = _surfaceMode,
            SurfaceModeChecked = _surfaceModeChecked,
            UndergroundMode = _undergroundMode,
            SpaceMode = _spaceMode,
            ZSliceZ = _zSliceZ,
            SphereTheta = _sphereTheta,
            SpherePhi = _spherePhi,
            SurfaceAltitude = _surfaceAltitude,
            SurfaceCollisionRadius = _surfaceCollisionRadius,
            UnwrappedPhi = _unwrappedPhi,
            UnwrappedTheta = _unwrappedTheta,
            DigEntryTheta = _digEntryTheta,
            DigEntryPhi = _digEntryPhi,
            DigEntrySegX = _digEntrySegX,
            DigEntrySegY = _digEntrySegY,
            DigEntryCenterTileX = _digEntryCenterTileX,
            DigEntryCenterTileY = _digEntryCenterTileY,
            DigEntryZSlice = _digEntryZSlice,
            DigEntryDepthSign = _digEntryDepthSign,
            LastDigInwardTiles = _lastDigInwardTiles,
            DigEntryUnwrappedPhi = _digEntryUnwrappedPhi,
            DigEntryUnwrappedTheta = _digEntryUnwrappedTheta,
            SurfaceFracPhi = _surfaceFracPhi,
            SurfaceFracTheta = _surfaceFracTheta,
            SpaceX = _spaceX,
            SpaceY = _spaceY,
            SpaceZ = _spaceZ,
            SpaceVX = _spaceVX,
            SpaceVY = _spaceVY,
            SpaceVZ = _spaceVZ,
            PlayerX = World.Player.X,
            PlayerY = World.Player.Y,
        };
    }

    /// <summary>
    /// Restores mode and position state from a previously saved <see cref="ControllerSnapshot"/>.
    /// Called during construction when returning to the gameplay scene from a menu.
    /// </summary>
    public void RestoreSnapshot(ControllerSnapshot snapshot)
    {
        _activePhysicalVerticalMotion=false;
        _physicalJumpHeld=false;
        _restoredPhysical = snapshot.Physical;
        if(snapshot.PhysicalWalkSpeed is { } speed&&float.IsFinite(speed))SpeedTilesPerSecond=Math.Clamp(speed,2,40);
        _lastPhysicalEntry=snapshot.LastPhysicalEntry;
        _surfaceMode = snapshot.SurfaceMode;
        _surfaceModeChecked = snapshot.SurfaceModeChecked;
        _undergroundMode = snapshot.UndergroundMode;
        _spaceMode = snapshot.SpaceMode;
        _zSliceZ = snapshot.ZSliceZ;
        _sphereTheta = snapshot.SphereTheta;
        _spherePhi = snapshot.SpherePhi;
        _surfaceAltitude = snapshot.SurfaceAltitude;
        _surfaceCollisionRadius = snapshot.SurfaceCollisionRadius;
        _unwrappedPhi = snapshot.UnwrappedPhi;
        _unwrappedTheta = snapshot.UnwrappedTheta;
        _digEntryTheta = snapshot.DigEntryTheta;
        _digEntryPhi = snapshot.DigEntryPhi;
        _digEntrySegX = snapshot.DigEntrySegX;
        _digEntrySegY = snapshot.DigEntrySegY;
        _digEntryCenterTileX = snapshot.DigEntryCenterTileX;
        _digEntryCenterTileY = snapshot.DigEntryCenterTileY;
        _digEntryZSlice = snapshot.DigEntryZSlice;
        _digEntryDepthSign = snapshot.DigEntryDepthSign;
        _lastDigInwardTiles = snapshot.LastDigInwardTiles;
        _digEntryUnwrappedPhi = snapshot.DigEntryUnwrappedPhi;
        _digEntryUnwrappedTheta = snapshot.DigEntryUnwrappedTheta;
        _surfaceFracPhi = snapshot.SurfaceFracPhi;
        _surfaceFracTheta = snapshot.SurfaceFracTheta;
        _spaceX = snapshot.SpaceX;
        _spaceY = snapshot.SpaceY;
        _spaceZ = snapshot.SpaceZ;
        _spaceVX = snapshot.SpaceVX;
        _spaceVY = snapshot.SpaceVY;
        _spaceVZ = snapshot.SpaceVZ;
        World.Player.X = snapshot.PlayerX;
        World.Player.Y = snapshot.PlayerY;
        if (_restoredPhysical is { } physical)
        {
            World.Player.Position = physical.Position;
            FacingAngle = physical.FacingAngle;
            IsExhausted=_characterService?.GetCurrentCharacter() is {StaminaCurrent:<=0};
            IsJumping=physical.Jump is not null;
            if(physical.Jump is { } jump)
            {
                JumpProgress=jump.Elapsed/jump.Duration;
                _jumpDuration=jump.HorizontalSpeed.HasValue?jump.Duration:GroundGravity.NominalJumpDuration;
                _jumpTimer=JumpProgress*_jumpDuration;
                _physicalJumpSpeed=jump.HorizontalSpeed??SpeedTilesPerSecond*JumpSpeedMultiplier*jump.Duration/_jumpDuration;
                _physicalJumpHeight=jump.Height;
                _physicalJumpFacing=jump.Facing;_jumpSurfaceInput=jump.Input;
            }
            else{JumpProgress=0;_physicalJumpHeight=0;}
        }
    }

    /// <summary>Initializes the existing surface spawn without advancing simulation time.</summary>
    public void EnsureMovementContext()
    {
        if (Session.IsPhysicalOnly || _physicalMotion is not null || _restoredPhysical is not null || _surfaceModeChecked || Spatial is null)
            return;
        _surfaceModeChecked = true;
        if (!_spaceMode && !_undergroundMode && !_surfaceMode && FindSphereShape() is not null)
            InitializeSurfaceMode();
    }

    /// <summary>Switch only the Godot session to the continuous physical owner.</summary>
    public void EnablePhysicalMovement(WorldVolumeQueries queries)
    {
        if (_physicalMotion is not null) return;
        var spatial=Spatial??throw new InvalidOperationException("Physical movement requires a universal grid.");
        PhysicalPlayerView initial;
        if (_restoredPhysical is null && !_surfaceModeChecked && !_spaceMode && !_undergroundMode
            && !_surfaceMode && FindSphereShape() is { } sphere)
        {
            // The existing equatorial spawn, without allocating a projected surface map.
            var position = SpatialCoordinateMath.FromSegmentUnits(
                sphere.CenterX + sphere.Radius, sphere.CenterY, sphere.CenterZ, queries.SegmentSize);
            initial = new(position, PhysicalMovementContext.Surface, FacingAngle, (0, 0, 0));
            _surfaceModeChecked = true;
        }
        else
        {
            initial = GetPhysicalPlayerView();
        }
        var calibration=AnatomyCalibration;
        var anatomy=calibration is null?null:(AnatomicalCollisionEnvelope?)calibration.StandingShape(
            _characterService?.GetCurrentCharacter()??throw new InvalidOperationException("Calibrated movement requires the current character anatomy.")).Anatomy;
        var restored=PhysicalCalibrationTransition.Prepare(Session,queries,_restoredPhysical,calibration,anatomy);
        _physicalMotion=new PhysicalPlayerMotion(World.Player,spatial,queries,initial,restored,Session.GetDigState,GetPlayerEffectiveStrength,
            anatomy,calibration is null?null:ResolveMonsterClearance,calibration);
        _restoredPhysical=null;
        _physicalExcavation=new PhysicalExcavation(queries);
    }

    /// <summary>Advances physical movement; retains the canonical speed, injury and stamina policy.</summary>
    public MineVoxelResult HitPhysicalVoxel(VoxelAddress target,double damage,double resistance)
    {
        if (Session.IsArena) return default;
        if (_physicalMotion is not { BodyId: { } bodyId, CurrentSphere: { } sphere } motion ||
            CurrentDigState is not { } body || _physicalExcavation is null)
            return default;
        return _physicalExcavation.Hit(body,sphere,target,damage,resistance);
    }

    public bool ApplyPhysicalKnockback(SpatialCoordinate source,float distance)
    {
        if(!IsPlaying||_physicalMotion is not { } motion||!motion.ApplyKnockback(source,distance))return false;
        _activePhysicalVerticalMotion=false;
        _multiplayer.UpdateLocalPlayer(motion.Position);
        return true;
    }

    public StatModifierSet GetInjuryModifiers(Physical.CreatureEntity creature)
    {
        if(_injuryEffectService is null||_injuryDefService is null)return StatModifierSet.None;
        var id=string.IsNullOrEmpty(creature.SpeciesId)?"generic":creature.SpeciesId;
        return _injuryEffectService.ComputeEffects(creature,_injuryDefService.GetDefinition(id));
    }

    public void UpdatePhysical(InputState input,int verticalDirection,float seconds)
    {
        _activePhysicalVerticalMotion=false;
        PhysicalLocalTravel=System.Numerics.Vector2.Zero;
        _acceptedVerticalSpeed=0;
        var jumpRequested=input.Jump&&!_physicalJumpHeld;
        _physicalJumpHeld=input.Jump;
        if (!IsPlaying) return;
        if (!float.IsFinite(seconds)||seconds<0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (verticalDirection is < -1 or > 1) throw new ArgumentOutOfRangeException(nameof(verticalDirection));
        var motion=_physicalMotion??throw new InvalidOperationException("Physical movement is not enabled.");
        if(_characterService?.GetCurrentCharacter() is {IsDead:true}){EffectiveSpeedTilesPerSecond=0;IsRunning=false;return;}
        UpdateFacing(input,seconds);
        var injury=_characterService?.GetCurrentCharacter() is { } actor?GetInjuryModifiers(actor):StatModifierSet.None;
        if(motion.Context!=PhysicalMovementContext.Space&&injury.SpecialEffects.Contains("CannotWalk"))
        {input=InputState.None;verticalDirection=0;}
        var beforeVertical=motion.Position;
        var verticalAdvanced=verticalDirection!=0&&(!IsJumping||motion.Context==PhysicalMovementContext.Space)&&
            motion.TryAdjustVertical(verticalDirection*SpeedTilesPerSecond*seconds);
        if(verticalAdvanced&&seconds>0&&motion.Context!=PhysicalMovementContext.Space)
        {
            var delta=PhysicalSight.Difference(motion.Position,beforeVertical,Session.Config.SegmentSizeTiles);
            _acceptedVerticalSpeed=verticalDirection*delta.Length()/seconds;
        }
        if (motion.Context==PhysicalMovementContext.Space)
        {
            EffectiveSpeedTilesPerSecond=0;
            IsRunning=false;
            IsJumping=false;
            JumpProgress=0;
            _physicalJumpHeight=0;
            motion.StepFlight(input,seconds,SpeedTilesPerSecond);
            _multiplayer.UpdateLocalPlayer(motion.Position);
            return;
        }

        var isMoving=input.Up||input.Down||input.StrafeLeft||input.StrafeRight;
        IsRunning=input.Run&&isMoving&&!IsExhausted&&!IsJumping;
        if (!IsJumping&&!verticalAdvanced&&jumpRequested&&isMoving&&!IsExhausted&&motion.TryBeginJump())
        {
            var strength=GetPlayerEffectiveStrength();
            var distance=JumpBaseDistance+Math.Max(0,(float)(strength-10)*JumpStrengthScale);
            _jumpDuration=GroundGravity.NominalJumpDuration;
            _physicalJumpSpeed=distance/_jumpDuration;
            _jumpTimer=0;
            _jumpSurfaceInput=input;
            _physicalJumpHeight=0;
            _physicalJumpFacing=FacingAngle;
            JumpProgress=0;
            IsJumping=true;
            IsRunning=false;
        }

        if(IsJumping)
            AdvancePhysicalJump(motion,seconds);
        else
        {
            var multiplier=IsExhausted?ExhaustedSpeedMultiplier:IsRunning?RunSpeedMultiplier:1f;
            var speed=SpeedTilesPerSecond*multiplier*GetPlayerBloodSpeedMultiplier()*GetPlayerInjurySpeedMultiplier();
            var before=motion.Position;
            motion.MoveGround(input,FacingAngle,speed*seconds);
            PhysicalLocalTravel=new System.Numerics.Vector2((input.StrafeRight?1:0)-(input.StrafeLeft?1:0),(input.Up?1:0)-(input.Down?1:0));
            var actual=SpatialCoordinateMath.RelativeTo(motion.Position,before,Session.Config.SegmentSizeTiles);
            EffectiveSpeedTilesPerSecond=seconds>0?(float)(Math.Sqrt(actual.X*actual.X+actual.Y*actual.Y+actual.Z*actual.Z)/seconds):0;
            if(isMoving) DrainStaminaForMovement(seconds,IsRunning?RunSpeedMultiplier:1f);
            else RegenStamina(seconds);
            _activePhysicalVerticalMotion=verticalAdvanced&&motion.CanContinueVerticalMotion;
            if(!_activePhysicalVerticalMotion)motion.ApplyGroundGravity(seconds);
        }

        motion.AdvanceDoorMotion(seconds);
        _multiplayer.UpdateLocalPlayer(motion.Position);
    }

    private void AdvancePhysicalJump(PhysicalPlayerMotion motion,float seconds)
    {
        var consumed=0f;
        while(IsJumping&&consumed<seconds)
        {
            var step=Math.Min(.025f,Math.Min(seconds-consumed,Math.Max(0,_jumpDuration-_jumpTimer)));
            if(step<=0){IsJumping=false;break;}
            _physicalJumpHeight+=motion.AdvanceJumpGravity(step);
            var heading=motion.Context==PhysicalMovementContext.Underground?_physicalJumpFacing:FacingAngle;
            var before=motion.Position;
            motion.MoveGround(_jumpSurfaceInput,heading,_physicalJumpSpeed*step,false);
            var (x,y,z)=SpatialCoordinateMath.RelativeTo(motion.Position,before,Session.Config.SegmentSizeTiles);
            EffectiveSpeedTilesPerSecond=(float)(Math.Sqrt(x*x+y*y+z*z)/step);
            // Preserve stamina cost per intended horizontal distance rather
            // than charging the old 6x rate for the longer physical arc.
            DrainStaminaForMovement(step,_physicalJumpSpeed/Math.Max(.001f,SpeedTilesPerSecond));
            consumed+=step;
            _jumpTimer+=step;
            JumpProgress=Math.Clamp(_jumpTimer/_jumpDuration,0,1);
            if(motion.UpwardSpeed<=0&&motion.IsSupported||_jumpTimer>=_jumpDuration-.000001f)
                IsJumping=false;
        }
        if(!IsJumping)
        {
            JumpProgress=0;
            _physicalJumpHeight=0;
            // A jump over a ledge can end its horizontal leap phase while
            // still airborne. Keep signed velocity and continue falling.
            motion.ApplyGroundGravity(Math.Max(0,seconds-consumed),false);
        }
    }

    public void Update(InputState input, float deltaSeconds)
    {
        if (_physicalMotion is not null)
        {
            UpdatePhysical(input,0,deltaSeconds);
            return;
        }
        if(Session.IsPhysicalOnly)throw new InvalidOperationException("Enable physical movement before advancing this session.");

        if (!IsPlaying)
            return;

        if (_stairTransitionCooldown > 0f)
            _stairTransitionCooldown -= deltaSeconds;

        EnsureMovementContext();

        // Free-flight space mode
        if (_spaceMode)
        {
            EffectiveSpeedTilesPerSecond = 0f;
            UpdateFacing(input, deltaSeconds);
            UpdateSpaceMovement(input, deltaSeconds);

            // Check for surface re-entry (disabled during grace period after launch)
            if (_spaceEntryGraceTimer > 0)
                _spaceEntryGraceTimer -= deltaSeconds;
            else
            {
                var nearest = FindNearestSphere();
                if (nearest is { } nb && nb.SurfaceDistance <= SurfaceReentryDistance)
                    TransitionToSurface(nb.Region, nb.Sphere);
            }

            if (Spatial is not null)
                _multiplayer.UpdateLocalPlayer(World.Player.Position);
            return;
        }

        // Rolling-ball surface mode: movement is rotation on the sphere
        if (_surfaceMode)
        {
            UpdateFacing(input, deltaSeconds);

            var isMoving = input.Up || input.Down || input.StrafeLeft || input.StrafeRight;

            if (IsJumping)
            {
                _jumpTimer += deltaSeconds;
                JumpProgress = Math.Clamp(_jumpTimer / _jumpDuration, 0f, 1f);

                var jumpSpeed = SpeedTilesPerSecond * JumpSpeedMultiplier;
                EffectiveSpeedTilesPerSecond = jumpSpeed;
                UpdateSurfaceMovement(_jumpSurfaceInput, deltaSeconds, jumpSpeed);
                DrainStaminaForMovement(deltaSeconds, JumpSpeedMultiplier);

                if (JumpProgress >= 1f)
                {
                    IsJumping = false;
                    JumpProgress = 0f;
                }
            }
            else
            {
                IsRunning = input.Run && isMoving && !IsExhausted;

                var speedMultiplier = 1f;
                if (IsRunning) speedMultiplier = RunSpeedMultiplier;
                if (IsExhausted) speedMultiplier = ExhaustedSpeedMultiplier;

                if (input.Jump && isMoving && !IsExhausted)
                {
                    IsJumping = true;
                    _jumpTimer = 0f;
                    JumpProgress = 0f;

                    var strength = GetPlayerStrength();
                    var extraDistance = (float)(strength - 10.0) * JumpStrengthScale;
                    var totalDistance = JumpBaseDistance + Math.Max(0f, extraDistance);
                    _jumpDuration = totalDistance / (SpeedTilesPerSecond * JumpSpeedMultiplier);

                    _jumpSurfaceInput = input;
                    EffectiveSpeedTilesPerSecond = SpeedTilesPerSecond * JumpSpeedMultiplier;
                }
                else
                {
                    var effectiveSpeed = SpeedTilesPerSecond * speedMultiplier * GetPlayerBloodSpeedMultiplier() * GetPlayerInjurySpeedMultiplier();
                    var stridedSpeed = effectiveSpeed * StrideSpeedMultiplier;
                    EffectiveSpeedTilesPerSecond = isMoving ? stridedSpeed : 0f;
                    UpdateSurfaceMovement(input, deltaSeconds, stridedSpeed);

                    if (isMoving)
                        DrainStaminaForMovement(deltaSeconds, IsRunning ? RunSpeedMultiplier : 1f);
                }

                if (!isMoving)
                    RegenStamina(deltaSeconds);
            }

            if (Spatial is not null)
                _multiplayer.UpdateLocalPlayer(World.Player.Position);
            return;
        }

        UpdateFacing(input, deltaSeconds);

        // Skip dungeon layer management
        if (!_undergroundMode)
            UpdateActiveLayerMap();

        // ?? Jump logic ??
        if (IsJumping)
        {
            _jumpTimer += deltaSeconds;
            JumpProgress = Math.Clamp(_jumpTimer / _jumpDuration, 0f, 1f);

            // Move along the locked jump direction at jump speed
            var jumpSpeed = SpeedTilesPerSecond * JumpSpeedMultiplier;
            EffectiveSpeedTilesPerSecond = jumpSpeed;
            var jumpStep = jumpSpeed * deltaSeconds;
            World.MoveWithSlide(_jumpDirX * jumpStep, _jumpDirY * jumpStep);

            // Drain stamina at jump-equivalent rate
            DrainStaminaForMovement(deltaSeconds, JumpSpeedMultiplier);

            if (JumpProgress >= 1f)
            {
                IsJumping = false;
                JumpProgress = 0f;
            }
        }
        else
        {
            // ?? Sprint / exhaustion ??
            var isMoving = input.Up || input.Down || input.StrafeLeft || input.StrafeRight;
            IsRunning = input.Run && isMoving && !IsExhausted;

            var speedMultiplier = 1f;
            if (IsRunning)
                speedMultiplier = RunSpeedMultiplier;
            if (IsExhausted)
                speedMultiplier = ExhaustedSpeedMultiplier;

            var effectiveSpeed = SpeedTilesPerSecond * speedMultiplier * GetPlayerBloodSpeedMultiplier() * GetPlayerInjurySpeedMultiplier();

            // Apply entity collision speed modifier (e.g. walking over corpses)
            if (World is not null)
                effectiveSpeed *= World.LastCollisionSpeedMultiplier;

            var stridedSpeed = effectiveSpeed * StrideSpeedMultiplier;
            EffectiveSpeedTilesPerSecond = isMoving ? stridedSpeed : 0f;

            // ?? Initiate jump ??
            if (input.Jump && isMoving && !IsExhausted)
            {
                IsJumping = true;
                _jumpTimer = 0f;
                JumpProgress = 0f;

                // Jump distance scales with strength
                var strength = GetPlayerStrength();
                var extraDistance = (float)(strength - 10.0) * JumpStrengthScale;
                var totalDistance = JumpBaseDistance + Math.Max(0f, extraDistance);
                _jumpDuration = totalDistance / (SpeedTilesPerSecond * JumpSpeedMultiplier);

                // Lock jump direction based on current movement input
                var forwardX = MathF.Sin(FacingAngle);
                var forwardY = -MathF.Cos(FacingAngle);
                var rightX = MathF.Cos(FacingAngle);
                var rightY = MathF.Sin(FacingAngle);

                _jumpDirX = 0f;
                _jumpDirY = 0f;
                if (input.Up) { _jumpDirX += forwardX; _jumpDirY += forwardY; }
                if (input.Down) { _jumpDirX -= forwardX; _jumpDirY -= forwardY; }
                if (input.StrafeLeft) { _jumpDirX -= rightX; _jumpDirY -= rightY; }
                if (input.StrafeRight) { _jumpDirX += rightX; _jumpDirY += rightY; }

                var jumpLen = MathF.Sqrt(_jumpDirX * _jumpDirX + _jumpDirY * _jumpDirY);
                if (jumpLen > 0f) { _jumpDirX /= jumpLen; _jumpDirY /= jumpLen; }

                EffectiveSpeedTilesPerSecond = SpeedTilesPerSecond * JumpSpeedMultiplier;
            }
            else
            {
                // Normal movement
                var prevSegment = World.Player.Position.Segment;
                CharacterMovement.Step(World, input, FacingAngle, stridedSpeed, deltaSeconds);

                // Door push-to-open: check if player is walking into a closed door
                UpdateDoorPush(input, deltaSeconds);

                // Advance door swing animations (Opening?Open, Closing?Closed)
                var doorDigState = CurrentDigState;
                if (doorDigState is not null)
                {
                    doorDigState.Doors.UpdateSwingAnimations(deltaSeconds);
                    // Door panel collision is now handled at Layer 3 (CollisionService),
                    // so door angle changes no longer require density map rebuilds.
                }

                // Stamina drain for walking/running
                if (isMoving)
                    DrainStaminaForMovement(deltaSeconds, IsRunning ? RunSpeedMultiplier : 1f);

                // Detect boundary crossing after movement
                if (Spatial is not null)
                    DetectAndHandleBoundaryCrossing(prevSegment);
            }

            // Regen stamina when not moving
            if (!isMoving)
                RegenStamina(deltaSeconds);
        }

        // When underground, check if the player is walking into the void (outside
        // the sphere boundary). Transition back to the planet surface  this is
        // the "walking out the side" exit, complementing the R-key "going up" exit.
        if (_undergroundMode && Spatial is not null && TryVoidBoundaryExit(input))
        {
            _multiplayer.UpdateLocalPlayer(World.Player.Position);
            return;
        }

        // When underground and standing on stair tiles, transition to the connected
        // level when the player pushes against a wall on the stair column.
        if (_undergroundMode && Spatial is not null && _stairTransitionCooldown <= 0f)
            TryStairTransition(input);

        // Automatically transition Z level when walking into the sphere boundary
        // (disabled in underground mode where Z changes are explicit via dig/F key)
        if (Spatial is not null && !_undergroundMode)
            TryAutoZTransition(input);

        if (Spatial is not null)
            _multiplayer.UpdateLocalPlayer(World.Player.Position);
        else
            _multiplayer.UpdateLocalPlayer(World.Player.X, World.Player.Y);
    }

    /// <summary>
    /// Detects if the player has moved outside the current segment bounds
    /// and performs coordinate wrapping + segment swap if needed.
    /// </summary>
    private void DetectAndHandleBoundaryCrossing(SegmentAddress previousSegment)
    {
        var size = Session.Config.SegmentSizeTiles;
        var px = World.Player.X;
        var py = World.Player.Y;
        var seg = World.Player.Position.Segment;

        long dsx = 0, dsy = 0;
        if (px < 0) dsx = -1;
        else if (px >= size) dsx = 1;
        if (py < 0) dsy = -1;
        else if (py >= size) dsy = 1;

        if (dsx == 0 && dsy == 0)
        {
            CheckSegmentTransition(previousSegment);
            return;
        }

        var newSegAddr = seg.Offset(dsx, dsy, 0);
        var wrappedX = px - (dsx * size);
        var wrappedY = py - (dsy * size);

        DebugLog.Log($"[BOUNDARY] Crossing from {seg} to {newSegAddr} (wrapped: {wrappedX:F2}, {wrappedY:F2})");

        PerformSegmentSwap(newSegAddr, wrappedX, wrappedY, previousSegment);
    }

    /// <summary>
    /// After movement, checks whether the player has crossed a segment boundary
    /// and notifies the <see cref="SpatialManager"/> if so (v4 req 8, 9).
    /// </summary>
    private void CheckSegmentTransition(SegmentAddress previousSegment)
    {
        if (Spatial is null)
            return;

        var currentSegment = World.Player.Position.Segment;
        if (currentSegment == previousSegment)
            return;

        Spatial.NotifyEntitySegmentChanged(previousSegment, currentSegment);
        Spatial.ActivateSegment(currentSegment);
        Spatial.SuspendSegment(previousSegment);
        Spatial.PreloadNeighbours(currentSegment);
    }

    /// <summary>
    /// Performs a full segment swap: loads new segment content, wraps the player position,
    /// updates the session and world state, and loads neighbor maps for the new segment.
    /// </summary>
    private void PerformSegmentSwap(SegmentAddress newSegment, float wrappedX, float wrappedY, SegmentAddress previousSegment)
    {
        if (Spatial is null)
            return;

        // Ensure the target segment is generated and active.
        // This handles Stub (first visit) and Suspended (returning to a prior segment).
        Spatial.ActivateSegment(newSegment);
        Spatial.PreloadNeighbours(newSegment); // ensure the 55 ring exists before we read it

        var segment = Spatial.GetOrCreateSegment(newSegment);
        if (segment.Content is not SegmentContent newContent)
        {
            DebugLog.Log($"[BOUNDARY] Target segment {newSegment} has no dungeon content, blocking crossing");
            // Revert player position to clamp within current segment
            var size = Session.Config.SegmentSizeTiles;
            World.Player.X = Math.Clamp(World.Player.X, 0.5f, size - 0.5f);
            World.Player.Y = Math.Clamp(World.Player.Y, 0.5f, size - 0.5f);
            return;
        }

        // PRE-SWAP Z-SLICE: Slice the new segment and its entire visible ring BEFORE
        // swapping World. This eliminates the one-frame raw-content flash and ensures
        // neighbour maps already have correct data the moment the renderer reads them.
        // FindSphereShape uses World.Player.Position.Segment (still the old segment),
        // which is fine  both segments share the same celestial-body sphere.
        if (!double.IsNaN(_zSliceZ))
        {
            var sphere = FindSphereShape();
            if (sphere is not null)
                PreSliceSegmentRing(sphere, newSegment);
        }

        // Preserve collision radius
        var collisionRadius = World.Player.CollisionRadius;

        // Swap session data to new segment
        Session.SwapActiveSegment(newContent);
        World = newContent.World;
        World.Player.CollisionRadius = collisionRadius;

        // Update player position in the new world: new segment + wrapped local coords
        World.Player.Position = new SpatialCoordinate(
            newSegment,
            new LocalPosition(wrappedX, wrappedY, World.Player.Position.Local.Z));

        // Reset layer tracking for the new segment
        _activeMapLayer = 0;
        _playerLayer = 0;

        // Notify spatial engine of the segment change
        Spatial.NotifyEntitySegmentChanged(previousSegment, newSegment);
        Spatial.SuspendSegment(previousSegment);

        // Post-swap ApplyZSlice: rebuilds the distance field on the new World and
        // re-registers all neighbour maps for collision. The Z-slice data itself is
        // already written (pre-swap above), so this is cheap  no visual change.
        if (!double.IsNaN(_zSliceZ))
            ApplyZSlice();

        DebugLog.Log($"[BOUNDARY] Segment swap complete: now in {newSegment}");
    }

    /// <summary>
    /// Writes Z-slice data into <paramref name="centerSeg"/> and its full 55 ring
    /// without touching <see cref="World"/> or rebuilding the distance field.
    /// Used as a pre-swap step so maps are valid before the renderer reads them.
    /// </summary>
    private void PreSliceSegmentRing(SphereRegionShape sphere, SegmentAddress centerSeg)
    {
        if (Spatial is null)
            return;

        for (var nx = -2; nx <= 2; nx++)
        for (var ny = -2; ny <= 2; ny++)
        {
            var addr = centerSeg.Offset(nx, ny, 0);
            var seg  = Spatial.TryGetSegment(addr);
            if (seg?.Content is not SegmentContent content)
                continue;

            ApplyZSliceToMap(sphere, addr, content.Map);
        }
    }

    /// <summary>
    /// Loads density maps from neighbor segments into the world for edge collision.
    /// Only loads from segments that exist and have dungeon content.
    /// </summary>
    private void LoadNeighborMaps()
    {
        if (Spatial is null)
            return;

        World.ClearNeighborMaps();

        var currentSeg = World.Player.Position.Segment;
        ReadOnlySpan<(int dx, int dy)> directions =
        [
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1)
        ];

        foreach (var (dx, dy) in directions)
        {
            var neighborAddr = currentSeg.Offset(dx, dy, 0);
            var neighborSeg = Spatial.TryGetSegment(neighborAddr);

            if (neighborSeg?.Content is SegmentContent neighborContent)
            {
                World.SetNeighborMap(dx, dy, neighborContent.Map);
            }
        }
    }

    public bool TryChangePlayerLayer(int delta)
    {
        var map = World.Map;
        var x = (int)MathF.Floor(World.Player.X);
        var y = (int)MathF.Floor(World.Player.Y);
        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height)
            return false;

        var target = Math.Clamp(_playerLayer + delta, 0, Session.TotalLayers - 1);
        if (target == _playerLayer)
            return false;

        var exposed = Session.ExposedLayerDepth[y][x];
        if (delta > 0 && target > exposed)
            return false;

        if (delta < 0)
        {
            if (!TryGetOrCreateLayerTile(x, y, target, out var targetTile) || !targetTile.IsWalkable)
                return false;
        }

        _playerLayer = target;
        SetActiveLayer(_playerLayer);
        EnsurePlayerTileWalkable(x, y, _playerLayer);
        return true;
    }

    /// <summary>
    /// Current absolute Z position in segment-coordinate space.
    /// Returns <see cref="double.NaN"/> if not yet initialised (non-spatial mode).
    /// </summary>
    public double ZSlice => _zSliceZ;

    /// <summary>
    /// Moves the player's Z viewing slice by one tile-height increment (up = negative, down = positive).
    /// Recomputes the density map from the sphere equation at the new Z height so the visible
    /// circle shrinks/grows smoothly. Performs a segment swap when crossing a segment boundary.
    /// </summary>
    public bool TryChangeZLevel(int delta)
    {
        if (Spatial is null || delta == 0)
            return false;

        EnsureZSliceInitialized();

        var tileStep = 1.0 / Session.Config.SegmentSizeTiles;
        var newZ = _zSliceZ + (delta * tileStep);

        // Find the sphere shape from the region stack
        var sphere = FindSphereShape();
        if (sphere is null)
            return false;

        // Check if the player's current tile would be inside the sphere at the new Z
        var px = (int)MathF.Floor(World.Player.X);
        var py = (int)MathF.Floor(World.Player.Y);
        if (!IsTileInsideSphere(sphere, World.Player.Position.Segment, px, py, newZ))
        {
            DebugLog.Log($"[Z-MOVE] Player tile ({px},{py}) would be outside sphere at Z={newZ:F3}, blocking");
            return false;
        }

        var currentSeg = World.Player.Position.Segment;
        var currentSegZ = currentSeg.SegZ;
        var newSegZ = (long)Math.Floor(newZ);

        // Check if we crossed a segment boundary in Z
        if (newSegZ != currentSegZ)
        {
            var newSegAddr = currentSeg.Offset(0, 0, newSegZ - currentSegZ);

            Spatial.ActivateSegment(newSegAddr);
            var segment = Spatial.GetOrCreateSegment(newSegAddr);
            if (segment.Content is not SegmentContent newContent)
            {
                DebugLog.Log($"[Z-MOVE] Target segment {newSegAddr} has no content, blocking Z change");
                return false;
            }

            var previousSeg = currentSeg;
            var collisionRadius = World.Player.CollisionRadius;
            var playerX = World.Player.X;
            var playerY = World.Player.Y;

            Session.SwapActiveSegment(newContent);
            World = newContent.World;
            World.Player.CollisionRadius = collisionRadius;
            World.Player.Position = new SpatialCoordinate(
                newSegAddr,
                new LocalPosition(playerX, playerY, World.Player.Position.Local.Z));

            _activeMapLayer = 0;
            _playerLayer = 0;

            Spatial.NotifyEntitySegmentChanged(previousSeg, newSegAddr);
            Spatial.SuspendSegment(previousSeg);
            Spatial.PreloadNeighbours(newSegAddr);
            LoadNeighborMaps();

            DebugLog.Log($"[Z-MOVE] Segment swap from Z={previousSeg.SegZ} to Z={newSegAddr.SegZ}");
        }

        _zSliceZ = newZ;
        ApplyZSlice();

        DebugLog.Log($"[Z-MOVE] Z slice now {_zSliceZ:F3}");
        return true;
    }

    /// <summary>
    /// Attempts to change the Z level only when the player is standing on a stair or shaft tile.
    /// Used by the R/F keys so the player cannot freely dig through earth.
    /// </summary>
    public bool TryStairsZLevel(int delta)
    {
        if (_physicalMotion is { } motion)
        {
            var before=motion.Position;
            motion.AdjustVertical(delta);
            return before!=motion.Position;
        }
        if (!_undergroundMode)
            return TryChangeZLevel(delta);

        var digState = CurrentDigState;
        if (digState is null) return false;

        var size = Session.Config.SegmentSizeTiles;
        var seg = World.Player.Position.Segment;
        var px = (int)MathF.Floor(World.Player.X);
        var py = (int)MathF.Floor(World.Player.Y);
        var absX = seg.SegX * size + px;
        var absY = seg.SegY * size + py;
        var absZ = (long)Math.Round(_zSliceZ * size);

        if (!digState.IsStairs(absX, absY, absZ) && !digState.IsShaft(absX, absY, absZ))
            return false;

        return TryChangeZLevel(delta);
    }

    /// <summary>
    /// Cycles the player's surface position to the next or previous dungeon entry on the
    /// current celestial body. <paramref name="direction"/> is +1 for next, -1 for previous.
    /// </summary>
    public bool CycleSurfaceEntry(int direction)
    {
        if(_physicalMotion is { } motion)
        {
            if(direction is not (1 or -1)||motion.Context!=PhysicalMovementContext.Surface||
               motion.BodyId is not { } id||CurrentDigState is not { } body)return false;
            var physicalEntries=body.SurfaceEntryPositions.Select(e=>e.DungeonIndex).Distinct()
                .Where(index=>PhysicalDungeonBrowser.ResolveEntrance(body,index,Session.Config.SegmentSizeTiles) is not null)
                .ToArray();
            if(physicalEntries.Length==0)return false;
            var current=_lastPhysicalEntry is { } last&&last.BodyId==id
                ?Array.IndexOf(physicalEntries,last.DungeonIndex):-1;
            var next=current<0?0:(current+direction+physicalEntries.Length)%physicalEntries.Length;
            return TryTravelToPhysicalSurfaceEntry(new(id,physicalEntries[next]));
        }
        if (!_surfaceMode) return false;

        var sphere = FindSphereShape();
        if (sphere is null) return false;

        var digState = CurrentDigState;
        if (digState is null) return false;

        var entries = digState.SurfaceEntryPositions;
        if (entries.Count == 0) return false;

        if (_currentSurfaceEntryIndex < 0)
            _currentSurfaceEntryIndex = 0;
        else
            _currentSurfaceEntryIndex = ((_currentSurfaceEntryIndex + direction) % entries.Count + entries.Count) % entries.Count;

        var entry = entries[_currentSurfaceEntryIndex];
        var targetTheta = entry.Theta;
        var targetPhi = entry.Phi;
        if (targetPhi < 0) targetPhi += 2 * Math.PI;

        var deltaPhi = targetPhi - _spherePhi;
        if (deltaPhi > Math.PI) deltaPhi -= 2 * Math.PI;
        if (deltaPhi < -Math.PI) deltaPhi += 2 * Math.PI;
        _unwrappedPhi += deltaPhi;
        _unwrappedTheta += (targetTheta - _sphereTheta);

        _sphereTheta = targetTheta;
        _spherePhi = targetPhi;

        var worldX = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
        var worldY = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
        var worldZ = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);
        _zSliceZ = worldZ;

        var newSegAddr = new SegmentAddress(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(worldZ));

        var prevSegAddr = World.Player.Position.Segment;
        if (newSegAddr != prevSegAddr)
            HandleSurfaceSegmentChange(newSegAddr, prevSegAddr);
        else
            ApplySurfaceProjection(sphere);

        var size = Session.Config.SegmentSizeTiles;
        var half = (float)(size / 2);
        World.Player.Position = new SpatialCoordinate(
            World.Player.Position.Segment,
            new LocalPosition(half + _surfaceFracPhi, half + _surfaceFracTheta, 0f));

        DebugLog.Log($"[ENTRY] Cycled to surface entry {_currentSurfaceEntryIndex} (dungeon {entry.DungeonIndex})");
        return true;
    }

    /// <summary>
    /// Recomputes the density map of the current (and neighbor) segments to match the
    /// current <see cref="_zSliceZ"/>, then rebuilds the distance field for collision.
    /// </summary>
    private void ApplyZSlice()
    {
        var sphere = FindSphereShape();
        if (sphere is null)
            return;

        ApplyZSliceToMap(sphere, World.Player.Position.Segment, World.Map);
        World.RebuildDistanceField();

        // Also recompute neighbor maps so edge collision stays correct
        if (Spatial is null)
            return;

        World.ClearNeighborMaps();
        var currentSeg = World.Player.Position.Segment;
        ReadOnlySpan<(int dx, int dy)> directions =
        [
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1)
        ];

        foreach (var (dx, dy) in directions)
        {
            var neighborAddr = currentSeg.Offset(dx, dy, 0);
            var neighborSeg = Spatial.TryGetSegment(neighborAddr);
            if (neighborSeg?.Content is not SegmentContent neighborContent)
                continue;

            ApplyZSliceToMap(sphere, neighborAddr, neighborContent.Map);
            World.SetNeighborMap(dx, dy, neighborContent.Map);
        }

        // Re-slice the 2-deep ring (radius 2) so DrawNeighborSegments always has
        // fresh Z-slice data for every segment it can render. Without this, a
        // segment 2 tiles away keeps stale (all-rock) data after the player moves.
        for (var nx = -2; nx <= 2; nx++)
        for (var ny = -2; ny <= 2; ny++)
        {
            // Skip the inner 33 block already handled above (|dx|<=1 && |dy|<=1)
            if (nx >= -1 && nx <= 1 && ny >= -1 && ny <= 1)
                continue;

            var farAddr = currentSeg.Offset(nx, ny, 0);
            var farSeg  = Spatial.TryGetSegment(farAddr);
            if (farSeg?.Content is not SegmentContent farContent)
                continue;

            ApplyZSliceToMap(sphere, farAddr, farContent.Map);
        }
    }

    /// <summary>
    /// Overwrites a density map based on the sphere cross-section at the current Z slice.
    /// When underground: inside sphere = wall (+1) unless dug ? floor (-1). Outside sphere = void (+2).
    /// When on surface (legacy): inside sphere = floor (-1), outside = wall (+1).
    /// </summary>
    private void ApplyZSliceToMap(SphereRegionShape sphere, SegmentAddress segAddr, DensityMap map)
        => ApplyZSliceToMapAtZ(sphere, segAddr, map, _zSliceZ);

    /// <summary>
    /// Builds a density map for a Z slice that is <paramref name="zDelta"/> tile-steps
    /// away from the player's current Z, without changing <see cref="_zSliceZ"/>.
    /// Used by the debug camera to inspect dungeon layers without moving the player.
    /// </summary>
    public void BuildDebugMap(int zDelta, DensityMap target)
    {
        if (!_undergroundMode) return;
        var sphere = FindSphereShape();
        if (sphere is null) return;
        var tileStep = 1.0 / Session.Config.SegmentSizeTiles;
        ApplyZSliceToMapAtZ(sphere, World.Player.Position.Segment, target, _zSliceZ + zDelta * tileStep);
    }

    private void ApplyZSliceToMapAtZ(SphereRegionShape sphere, SegmentAddress segAddr, DensityMap map, double sliceZ)
    {
        var size = map.Width;
        var tileSize = 1.0 / size;
        var radiusSq = sphere.Radius * sphere.Radius;
        var dz = sliceZ - sphere.CenterZ;
        var xyRadiusSq = radiusSq - (dz * dz);

        var digState = _undergroundMode ? CurrentDigState : null;
        var absZ = (long)Math.Round(sliceZ * size);

        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var tileWorldX = segAddr.SegX + (x + 0.5) * tileSize;
            var tileWorldY = segAddr.SegY + (y + 0.5) * tileSize;
            var dx = tileWorldX - sphere.CenterX;
            var dy = tileWorldY - sphere.CenterY;
            var insideSphere = (dx * dx + dy * dy) <= xyRadiusSq;

            if (digState is not null)
            {
                // Underground mode: inside sphere is solid rock unless dug
                    var absX = segAddr.SegX * size + x;
                    var absY = segAddr.SegY * size + y;
                    if (!insideSphere && !digState.IsDug(absX, absY, absZ))
                    {
                        map.At(x, y) = 1f;                                    // solid for collision/SDF
                        map.AtType(x, y) = (byte)VoxelTileType.OutsideSphere; // void beyond sphere boundary
                        map.AtDirection(x, y) = 255;
                        map.AtMarker(x, y) = 0;
                        map.AtStructureId(x, y) = -1;
                        map.AtMaterialId(x, y) = default;
                    }
                    else
                    {
                        var tileType = VoxelTypeClassifier.Classify(digState, absX, absY, absZ);
                        float density;
                        if (tileType == VoxelTileType.Rock)
                            density = 1f;
                        else
                        {
                            // All non-rock tiles (including Door) are walkable floor.
                            // Door panel collision is handled at Layer 3 (circle-vs-line-segment
                            // in CollisionService.ResolvePlayerDoorPanelCollisions) so the
                            // density map no longer needs to bake door panel positions.
                            density = -1f;
                        }
                        map.At(x, y) = density;
                        map.AtType(x, y) = (byte)tileType;
                        map.AtDirection(x, y) = digState.GetDirection(absX, absY, absZ);
                        map.AtMarker(x, y) = digState.GetMarker(absX, absY, absZ);
                        map.AtStructureId(x, y) = digState.GetStructureId(absX, absY, absZ);

                        var matId = digState.GetMaterialId(absX, absY, absZ);
                        if (matId == default && tileType == VoxelTileType.Rock
                            && digState.MaterialProfile is { } resolveProfile)
                        {
                            matId = MaterialResolver.Resolve(resolveProfile, sphere, size, absX, absY, absZ);
                        }
                        map.AtMaterialId(x, y) = matId;
                    }
                }
                else
                {
                    // Surface/legacy mode: inside sphere = walkable
                    map.At(x, y) = insideSphere ? -1f : 1f;
                    map.AtType(x, y) = (byte)(insideSphere ? VoxelTileType.Floor : VoxelTileType.Rock);
                    map.AtDirection(x, y) = 255;
                    map.AtMarker(x, y) = 0;
                    map.AtStructureId(x, y) = -1;
                    map.AtMaterialId(x, y) = default;
            }
        }
    }

    private bool IsTileInsideSphere(SphereRegionShape sphere, SegmentAddress seg, int tileX, int tileY, double z)
    {
        var tileSize = 1.0 / Session.Config.SegmentSizeTiles;
        var worldX = seg.SegX + (tileX + 0.5) * tileSize;
        var worldY = seg.SegY + (tileY + 0.5) * tileSize;
        var dx = worldX - sphere.CenterX;
        var dy = worldY - sphere.CenterY;
        var dz = z - sphere.CenterZ;
        return (dx * dx + dy * dy + dz * dz) <= (sphere.Radius * sphere.Radius);
    }

    /// <summary>
    /// Finds the <see cref="SphereRegionShape"/> from the region stack for the current segment.
    /// Returns null if not in a sphere region or not using spatial mode.
    /// </summary>
    public SphereRegionShape? FindSphereShape()
    {
        if (_physicalMotion is { } motion) return motion.CurrentSphere;
        if (Spatial is null)
            return null;

        var regions = Spatial.ResolveRegions(World.Player.Position.Segment);
        foreach (var region in regions)
        {
            if (region.Shape is SphereRegionShape sphere)
                return sphere;
        }

        return null;
    }

    /// <summary>
    /// Result of finding the nearest celestial body sphere to the player.
    /// <see cref="SurfaceDistance"/> is signed: negative means inside the sphere, positive means outside.
    /// </summary>
    public readonly record struct NearestSphereResult(
        Region Region,
        SphereRegionShape Sphere,
        double SurfaceDistance);

    /// <summary>
    /// Computes the player's current absolute position in segment-coordinate space.
    /// In surface mode this is derived from (?, ?, altitude) on the current sphere;
    /// otherwise it is derived from the segment address and local tile position.
    /// </summary>
    public (double X, double Y, double Z) GetPlayerAbsolutePosition()
    {
        if (_physicalMotion is { } motion)
        {
            var p = motion.Position;
            var size = Session.Config.SegmentSizeTiles;
            return (p.Segment.SegX+(double)p.Local.X/size,p.Segment.SegY+(double)p.Local.Y/size,p.Segment.SegZ+(double)p.Local.Z/size);
        }
        if (_spaceMode)
            return (_spaceX, _spaceY, _spaceZ);

        var tileUnit = 1.0 / Session.Config.SegmentSizeTiles;

        if (_surfaceMode)
        {
            var sphere = FindSphereShape();
            if (sphere is not null)
            {
                var r = sphere.Radius + _surfaceAltitude * tileUnit;
                return (
                    sphere.CenterX + r * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi),
                    sphere.CenterY + r * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi),
                    sphere.CenterZ + r * Math.Cos(_sphereTheta));
            }
        }

        var seg = World.Player.Position.Segment;
        return (
            seg.SegX + World.Player.X * tileUnit,
            seg.SegY + World.Player.Y * tileUnit,
            double.IsNaN(_zSliceZ) ? seg.SegZ + 0.5 : _zSliceZ);
    }

    /// <summary>
    /// Derives a single physical coordinate for presentation from the existing movement state.
    /// The legacy projection is still authoritative until continuous movement is migrated.
    /// </summary>
    public PhysicalPlayerView GetPhysicalPlayerView()
    {
        if (_physicalMotion is { } motion) return motion.View(FacingAngle);
        if (_restoredPhysical is { } saved) return new(saved.Position,saved.Context,saved.FacingAngle,(saved.VelocityX,saved.VelocityY,saved.VelocityZ),saved.BodyId);
        var size = Session.Config.SegmentSizeTiles;
        var context = _spaceMode ? PhysicalMovementContext.Space :
            _surfaceMode ? PhysicalMovementContext.Surface :
            _undergroundMode ? PhysicalMovementContext.Underground : PhysicalMovementContext.LegacyPlanar;

        SpatialCoordinate position;
        if (_spaceMode || _surfaceMode)
        {
            var (x, y, z) = GetPlayerAbsolutePosition();
            position = SpatialCoordinateMath.FromSegmentUnits(x, y, z, size);
        }
        else
        {
            // Avoid converting segment X/Y to absolute doubles, preserving local precision.
            var player = World.Player.Position;
            var z = double.IsNaN(_zSliceZ)
                ? new SpatialCoordinate(player.Segment, new LocalPosition(0, 0, size / 2f))
                : SpatialCoordinateMath.FromSegmentUnits(0, 0, _zSliceZ, size);
            position = SpatialCoordinateMath.Normalize(new SpatialCoordinate(
                new SegmentAddress(player.Segment.SegX, player.Segment.SegY, z.Segment.SegZ),
                new LocalPosition(player.Local.X, player.Local.Y, z.Local.Z)), size);
        }

        return new PhysicalPlayerView(position, context, FacingAngle,
            (_spaceVX * size, _spaceVY * size, _spaceVZ * size));
    }

    /// <summary>
    /// Finds the nearest celestial body sphere to the player's current absolute position.
    /// Returns null if no spheres exist in the region tree.
    /// </summary>
    public NearestSphereResult? FindNearestSphere()
    {
        if (Spatial is null)
            return null;

        var spheres = Spatial.FindAllSphereRegions();
        if (spheres.Count == 0)
            return null;

        var (px, py, pz) = GetPlayerAbsolutePosition();

        NearestSphereResult? nearest = null;
        var bestDist = double.MaxValue;

        foreach (var (region, sphere) in spheres)
        {
            var dx = px - sphere.CenterX;
            var dy = py - sphere.CenterY;
            var dz = pz - sphere.CenterZ;
            var centerDist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            var surfaceDist = centerDist - sphere.Radius;

            if (surfaceDist < bestDist)
            {
                bestDist = surfaceDist;
                nearest = new NearestSphereResult(region, sphere, surfaceDist);
            }
        }

        return nearest;
    }

    /// <summary>
    /// After movement, checks if the player is pushing against the sphere boundary.
    /// If the tile ahead would be walkable at an adjacent Z level, automatically
    /// transitions the Z slice so the player can walk onto the sphere surface.
    /// </summary>
    private bool TryAutoZTransition(InputState input)
    {
        if (double.IsNaN(_zSliceZ))
            return false;

        // Need directional input
        var dx = 0f;
        var dy = 0f;
        if (input.Left) dx -= 1;
        if (input.Right) dx += 1;
        if (input.Up) dy -= 1;
        if (input.Down) dy += 1;
        if (dx == 0 && dy == 0)
            return false;

        var len = MathF.Sqrt(dx * dx + dy * dy);
        dx /= len;
        dy /= len;

        // Probe slightly ahead of the player in the movement direction
        var probeDistance = World.Player.CollisionRadius + 0.15f;
        var probeX = World.Player.X + dx * probeDistance;
        var probeY = World.Player.Y + dy * probeDistance;

        // If the probe point is already walkable, no transition needed
        if (World.IsWalkable(probeX, probeY))
            return false;

        // The probe hit a wall. Check if it's a sphere boundary that opens up at an adjacent Z.
        var sphere = FindSphereShape();
        if (sphere is null)
            return false;

        var tileStep = 1.0 / Session.Config.SegmentSizeTiles;
        var seg = World.Player.Position.Segment;
        var probeTileX = (int)MathF.Floor(probeX);
        var probeTileY = (int)MathF.Floor(probeY);
        var currentTileX = (int)MathF.Floor(World.Player.X);
        var currentTileY = (int)MathF.Floor(World.Player.Y);

        // Try both Z directions, prefer toward sphere centre (equator)
        ReadOnlySpan<int> zDeltas = _zSliceZ >= sphere.CenterZ ? [-1, 1] : [1, -1];

        foreach (var zd in zDeltas)
        {
            var candidateZ = _zSliceZ + (zd * tileStep);

            // Target tile must be inside sphere at new Z
            if (!IsTileInsideSphere(sphere, seg, probeTileX, probeTileY, candidateZ))
                continue;

            // Player's current tile must remain inside at new Z
            if (!IsTileInsideSphere(sphere, seg, currentTileX, currentTileY, candidateZ))
                continue;

            return TryChangeZLevel(zd);
        }

        return false;
    }

    // ??????????????????????????????????????????????????????????????
    //  Rolling-ball surface mode
    // ??????????????????????????????????????????????????????????????

    /// <summary>
    /// Adjusts the player's altitude above the sphere surface.
    /// Only effective in surface mode. Altitude is clamped to >= 0.
    /// </summary>
    public void AdjustAltitude(double deltaTiles)
    {
        if (_physicalMotion is { } motion) { motion.AdjustVertical(deltaTiles); return; }
        if (!_surfaceMode) return;
        _surfaceAltitude = Math.Max(0, _surfaceAltitude + deltaTiles);
        if (_surfaceAltitude >= SpaceTransitionAltitude)
            TransitionToSpace();
    }

    // ??????????????????????????????????????????????????????????????
    //  Underground (voxel mining) mode
    // ??????????????????????????????????????????????????????????????

    /// <summary>
    /// Transitions from surface mode to underground mode at the player's current (?, ?).
    /// Steps inward toward the sphere centre in 3D so the Z-slice cross-section has
    /// meaningful width. Requires that at least one tile has been dug on the surface
    /// (via <see cref="TryDigSurfaceTile"/>) before entry is possible.
    /// </summary>
    public bool EnterUnderground()
    {
        if (!_surfaceMode) return false;

        var sphere = FindSphereShape();
        if (sphere is null) return false;

        var digState = CurrentDigState;
        if (digState is null)
        {
            DebugLog.Log("[DIG] No dig state available for current sphere", DebugLogSeverity.Warning);
            return false;
        }

        if (digState.DugCount == 0)
        {
            DebugLog.Log("[DIG] No dug tiles on surface  dig first with left click", DebugLogSeverity.Warning);
            return false;
        }

        // Auto-select the nearest surface entry when the player presses F without
        // having cycled to a specific entry (e.g. on first dungeon descent).
        if (_currentSurfaceEntryIndex < 0 && digState.SurfaceEntryPositions.Count > 0)
            _currentSurfaceEntryIndex = FindNearestSurfaceEntryIndex(digState, sphere);

        var entry = ComputeInwardEntryPoint(sphere);
        if (entry is null) return false;

        var (segAddr, centerTileX, centerTileY, absZ, absXCenter, absYCenter, dirZ) = entry.Value;

        if (!HasDugTileNearEntry(digState, absXCenter, absYCenter, absZ))
        {
            DebugLog.Log("[DIG] No dug tile at entry point  move closer to a dug area", DebugLogSeverity.Warning);
            return false;
        }

        StoreUndergroundEntryMetadata(segAddr, centerTileX, centerTileY, dirZ);
        CommitUndergroundModeSwitch();

        var prevSeg = World.Player.Position.Segment;
        SwitchToUndergroundSegment(segAddr, prevSeg);

        var (spawnSeg, spawnTileX, spawnTileY, spawnZ) =
            ResolveDungeonSpawnPosition(digState, segAddr, absZ, absXCenter, absYCenter, centerTileX, centerTileY);

        _zSliceZ = spawnZ;

        if (spawnSeg != segAddr)
            SwitchToUndergroundSegment(spawnSeg, segAddr);

        World.Player.Position = new SpatialCoordinate(
            spawnSeg,
            new LocalPosition(spawnTileX + 0.5f, spawnTileY + 0.5f, 0f));

        // ApplyZSlice sets the current map AND all neighbour maps correctly.
        // LoadNeighborMaps must NOT be called after it  doing so would overwrite
        // the correctly Z-sliced neighbour maps with raw (un-sliced) content.
        ApplyZSlice();
        return true;
    }

    /// <summary>
    /// Returns the index into <see cref="CelestialBodyState.SurfaceEntryPositions"/> of the
    /// entry closest to the player's current spherical surface position.
    /// Falls back to 0 when the list is empty.
    /// </summary>
    private int FindNearestSurfaceEntryIndex(CelestialBodyState digState, SphereRegionShape sphere)
    {
        var entries = digState.SurfaceEntryPositions;
        if (entries.Count == 0) return 0;

        var size = Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / size;

        // Player's current 3D world position on the sphere surface
        var px = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
        var py = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
        var pz = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);

        var bestIdx = 0;
        var bestDist = double.MaxValue;
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var dx = e.AbsX * tileUnit - px;
            var dy = e.AbsY * tileUnit - py;
            var dz = e.AbsZ * tileUnit - pz;
            var d = dx * dx + dy * dy + dz * dz;
            if (d < bestDist) { bestDist = d; bestIdx = i; }
        }
        return bestIdx;
    }

    /// <summary>
    /// Computes the 3D entry point one tile inward from the dungeon's surface entry position.
    /// Uses the stored surface entry absolute coordinates (rather than the player's current
    /// spherical angles) so the correct entry point is used regardless of where the player
    /// is standing on the surface.
    /// Returns null if the entry direction is degenerate (player at exact sphere centre).
    /// </summary>
    private (SegmentAddress SegAddr, int CenterTileX, int CenterTileY, long AbsZ,
             long AbsXCenter, long AbsYCenter, double DirZ)?
        ComputeInwardEntryPoint(SphereRegionShape sphere)
    {
        var size = Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / size;

        // Derive the surface position from the stored dungeon entry rather than
        // _sphereTheta/_spherePhi, which may not reflect the entry location if the
        // player walked away from the hole after cycling to it.
        var digState = CurrentDigState;
        var entries  = digState?.SurfaceEntryPositions;
        double surfaceX, surfaceY, surfaceZ;
        if (entries is { Count: > 0 } &&
            _currentSurfaceEntryIndex >= 0 && _currentSurfaceEntryIndex < entries.Count)
        {
            var e = entries[_currentSurfaceEntryIndex];
            surfaceX = e.AbsX * tileUnit;
            surfaceY = e.AbsY * tileUnit;
            surfaceZ = e.AbsZ * tileUnit;
        }
        else
        {
            // Fallback: derive from spherical angles (original behaviour)
            surfaceX = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
            surfaceY = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
            surfaceZ = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);
        }

        // Normalised inward direction (toward sphere centre)
        var dirX = sphere.CenterX - surfaceX;
        var dirY = sphere.CenterY - surfaceY;
        var dirZ = sphere.CenterZ - surfaceZ;
        var dirLen = Math.Sqrt(dirX * dirX + dirY * dirY + dirZ * dirZ);
        if (dirLen < 1e-10) return null;
        dirX /= dirLen; dirY /= dirLen; dirZ /= dirLen;

        // Step 1 tile inward (consistent with TryDigSurfaceTile)
        var worldX = surfaceX + dirX * tileUnit;
        var worldY = surfaceY + dirY * tileUnit;
        _zSliceZ   = surfaceZ + dirZ * tileUnit;

        var segAddr = new SegmentAddress(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(_zSliceZ));

        var centerTileX = (int)((worldX - segAddr.SegX) * size);
        var centerTileY = (int)((worldY - segAddr.SegY) * size);
        var absZ        = (long)Math.Round(_zSliceZ * size);
        var absXCenter  = segAddr.SegX * size + centerTileX;
        var absYCenter  = segAddr.SegY * size + centerTileY;

        return (segAddr, centerTileX, centerTileY, absZ, absXCenter, absYCenter, dirZ);
    }

    /// <summary>
    /// Returns true if at least one dug tile exists in the 33 neighbourhood around
    /// (absXCenter, absYCenter) at the given absolute Z.
    /// </summary>
    private static bool HasDugTileNearEntry(CelestialBodyState digState, long absXCenter, long absYCenter, long absZ)
    {
        for (var dy = -1; dy <= 1; dy++)
        for (var dx = -1; dx <= 1; dx++)
        {
            if (digState.IsDug(absXCenter + dx, absYCenter + dy, absZ))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Persists all fields that describe the underground entry point so that
    /// <see cref="TrySurfaceExit"/> can reconstruct the surface position on exit.
    /// </summary>
    private void StoreUndergroundEntryMetadata(SegmentAddress segAddr, int centerTileX, int centerTileY, double dirZ)
    {
        _digEntryTheta          = _sphereTheta;
        _digEntryPhi            = _spherePhi;
        _digEntryUnwrappedPhi   = _unwrappedPhi;
        _digEntryUnwrappedTheta = _unwrappedTheta;
        _lastDigInwardTiles     = 1;
        // Positive = deeper when Z increases (south pole / equatorial entry).
        // Negative = deeper when Z decreases (north pole entry). Stored so UndergroundDepthLevel
        // always counts up as the player digs further into the planet.
        _digEntryDepthSign      = dirZ < -0.1 ? -1 : 1;
        _digEntrySegX           = segAddr.SegX;
        _digEntrySegY           = segAddr.SegY;
        _digEntryCenterTileX    = centerTileX;
        _digEntryCenterTileY    = centerTileY;
        _digEntryZSlice         = _zSliceZ;
    }

    /// <summary>
    /// Flips the session from surface mode to underground mode and shrinks the player's
    /// collision radius for narrow tunnels.
    /// </summary>
    private void CommitUndergroundModeSwitch()
    {
        _surfaceMode      = false;
        _undergroundMode  = true;
        _surfaceAltitude  = 0;
        _surfaceTileTypes = null;
        _surfaceTileLat   = null;
        _surfaceTileLon   = null;

        _surfaceCollisionRadius      = World.Player.CollisionRadius;
        World.Player.CollisionRadius = 0.5f;
    }

    /// <summary>
    /// Activates <paramref name="newSeg"/>, swaps the active world content, then suspends
    /// <paramref name="prevSeg"/> and preloads its neighbours. Used for underground
    /// segment transitions where the tunnel collision radius (0.35f) must be preserved.
    /// </summary>
    private void SwitchToUndergroundSegment(SegmentAddress newSeg, SegmentAddress prevSeg)
    {
        if (Spatial is null) return;

        Spatial.ActivateSegment(newSeg);
        var segment = Spatial.GetOrCreateSegment(newSeg);
        if (segment.Content is SegmentContent newContent)
        {
            Session.SwapActiveSegment(newContent);
            World = newContent.World;
            World.Player.CollisionRadius = 0.35f;
        }

        if (newSeg != prevSeg)
        {
            Spatial.NotifyEntitySegmentChanged(prevSeg, newSeg);
            Spatial.SuspendSegment(prevSeg);
        }

        Spatial.PreloadNeighbours(newSeg);
    }

    /// <summary>
    /// Determines where the player should spawn after entering the dungeon.
    /// Priority: DungeonEntranceStairs junction ? any stair at entry Z ? centre of entry area.
    /// Returns (segment, tileX, tileY, zSliceZ) for the chosen spawn point.
    /// </summary>
    private (SegmentAddress SpawnSeg, int TileX, int TileY, double ZSlice)
        ResolveDungeonSpawnPosition(
            CelestialBodyState digState, SegmentAddress entrySeg,
            long absZ, long absXCenter, long absYCenter,
            int centerTileX, int centerTileY)
    {
        var size = Session.Config.SegmentSizeTiles;

        // 1. Direct lookup: find the DungeonEntranceStairs junction stored at generation time.
        //    Use the dungeonIndex from the currently selected surface entry to guarantee we
        //    land in the correct dungeon, regardless of how many dungeons share this body.
        var entries = digState.SurfaceEntryPositions;
        if (_currentSurfaceEntryIndex >= 0 && _currentSurfaceEntryIndex < entries.Count)
        {
            var dungeonIndex = entries[_currentSurfaceEntryIndex].DungeonIndex;
            var entrance = digState.GetDungeonEntrance(dungeonIndex);
            if (entrance is { } ej)
            {
                var ejSeg = new SegmentAddress(
                    (long)Math.Floor((double)ej.X / size),
                    (long)Math.Floor((double)ej.Y / size),
                    (long)Math.Floor((double)ej.Z / size));
                var tileX  = (int)(ej.X - ejSeg.SegX * size);
                var tileY  = (int)(ej.Y - ejSeg.SegY * size);
                var zSlice = ej.Z / (double)size;
                DebugLog.Log($"[DIG] Spawned at DungeonEntranceStairs ({tileX},{tileY}) seg {ejSeg} Z={zSlice:F3} dungeonIndex={dungeonIndex}");
                return (ejSeg, tileX, tileY, zSlice);
            }
        }

        // 2. Fall back to the first stair voxel at the entry Z level
        var stairs = digState.FindFirstStairsAtZ(absZ);
        if (stairs is { } st)
        {
            var stSeg  = new SegmentAddress(
                (long)Math.Floor((double)st.X / size),
                (long)Math.Floor((double)st.Y / size),
                entrySeg.SegZ);
            var tileX  = (int)(st.X - stSeg.SegX * size);
            var tileY  = (int)(st.Y - stSeg.SegY * size);
            DebugLog.Log($"[DIG] Spawned at stairs ({tileX},{tileY}) seg {stSeg} Z={_zSliceZ:F3}");
            return (stSeg, tileX, tileY, _zSliceZ);
        }

        // 3. Last resort: centre of the surface entry area
        DebugLog.Log($"[DIG] Spawned at entry centre ({centerTileX},{centerTileY}) (no stairs found) Z={_zSliceZ:F3}");
        return (entrySeg, centerTileX, centerTileY, _zSliceZ);
    }

    /// <summary>
    /// Returns the absolute (X, Y) of the surface entry for the dungeon the player is
    /// currently at. Uses <see cref="_currentSurfaceEntryIndex"/> when valid, otherwise
    /// falls back to the closest entry by XY distance.
    /// </summary>
    private (long AbsX, long AbsY) ResolveDungeonEntryCoords(CelestialBodyState digState, long fallbackX, long fallbackY)
    {
        var entries = digState.SurfaceEntryPositions;

        if (_currentSurfaceEntryIndex >= 0 && _currentSurfaceEntryIndex < entries.Count)
        {
            var e = entries[_currentSurfaceEntryIndex];
            return (e.AbsX, e.AbsY);
        }

        if (entries.Count > 0)
        {
            var bestIdx  = 0;
            var bestDist = long.MaxValue;
            for (var i = 0; i < entries.Count; i++)
            {
                var e  = entries[i];
                var dx = e.AbsX - fallbackX;
                var dy = e.AbsY - fallbackY;
                var d  = dx * dx + dy * dy;
                if (d < bestDist) { bestDist = d; bestIdx = i; }
            }
            return (entries[bestIdx].AbsX, entries[bestIdx].AbsY);
        }

        return (fallbackX, fallbackY);
    }

    /// <summary>
    /// Attempts to return to surface mode from underground.
    /// Recovers (?, ?) from the player's current 3D position relative to the sphere.
    /// </summary>
    public bool TrySurfaceExit()
    {
        if (!_undergroundMode) return false;

        var sphere = FindSphereShape();
        if (sphere is null) return false;

        var size = Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / size;

        // Derive (?, ?) directly from the player's underground 3D position relative
        // to the sphere centre.  Underground movement is Cartesian (flat XY at a fixed Z),
        // so the radial direction from the sphere centre to the player's current world
        // position always gives the geometrically correct surface point  regardless of
        // how far the player tunnelled from the original entry point.
        var seg = World.Player.Position.Segment;
        var worldX = seg.SegX + World.Player.X * tileUnit;
        var worldY = seg.SegY + World.Player.Y * tileUnit;
        var worldZ = _zSliceZ;

        var dx = worldX - sphere.CenterX;
        var dy = worldY - sphere.CenterY;
        var dz = worldZ - sphere.CenterZ;
        var r = Math.Sqrt(dx * dx + dy * dy + dz * dz);

        if (r < 1e-10)
        {
            // At sphere centre  return to entry position
            _sphereTheta = _digEntryTheta;
            _spherePhi = _digEntryPhi;
            _unwrappedPhi = _digEntryUnwrappedPhi;
            _unwrappedTheta = _digEntryUnwrappedTheta;
        }
        else
        {
            var newTheta = Math.Acos(Math.Clamp(dz / r, -1.0, 1.0));
            var newPhi = Math.Atan2(dy, dx);
            if (newPhi < 0) newPhi += 2 * Math.PI;

            _sphereTheta = newTheta;
            _spherePhi = newPhi;

            // Update unwrapped phi/theta so surface grid computation stays branch-cut-safe
            var exitDeltaPhi = _spherePhi - _digEntryPhi;
            if (exitDeltaPhi > Math.PI) exitDeltaPhi -= 2 * Math.PI;
            if (exitDeltaPhi < -Math.PI) exitDeltaPhi += 2 * Math.PI;
            _unwrappedPhi = _digEntryUnwrappedPhi + exitDeltaPhi;
            _unwrappedTheta = _digEntryUnwrappedTheta + (_sphereTheta - _digEntryTheta);
        }

        _undergroundMode = false;
        _surfaceMode = true;
        _surfaceAltitude = 0;

        // Restore surface collision radius
        World.Player.CollisionRadius = _surfaceCollisionRadius;

        var surfaceWorldX = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
        var surfaceWorldY = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
        var surfaceWorldZ = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);
        _zSliceZ = surfaceWorldZ;

        var newSegAddr = new SegmentAddress(
            (long)Math.Floor(surfaceWorldX),
            (long)Math.Floor(surfaceWorldY),
            (long)Math.Floor(surfaceWorldZ));

        var prevSeg = World.Player.Position.Segment;
        if (newSegAddr != prevSeg)
            HandleSurfaceSegmentChange(newSegAddr, prevSeg);
        else
            ApplySurfaceProjection(sphere);

        // Compute fractional grid offset for smooth sub-tile positioning (matching UpdateSurfaceMovement)
        var surfAngStep = 1.0 / (size * sphere.Radius);
        var fracPhi = (float)((_unwrappedPhi / surfAngStep) - Math.Floor(_unwrappedPhi / surfAngStep));
        var fracTheta = (float)((_unwrappedTheta / surfAngStep) - Math.Floor(_unwrappedTheta / surfAngStep));
        _surfaceFracPhi = fracPhi;
        _surfaceFracTheta = fracTheta;
        var half = (float)(size / 2);
        World.Player.Position = new SpatialCoordinate(newSegAddr, new LocalPosition(half + fracPhi, half + fracTheta, 0f));

        DebugLog.Log($"[DIG] Returned to surface at ?={_sphereTheta:F3}, ?={_spherePhi:F3}");
        return true;
    }

    /// <summary>
    /// Checks whether the player is walking toward the void (outside the sphere boundary)
    /// while underground. If the tile ahead is void (density ? 1.5) or outside the map,
    /// transitions back to the planet surface via <see cref="TrySurfaceExit"/>.
    /// This gives the player a natural "walk out the side" exit from underground.
    /// </summary>
    private bool TryVoidBoundaryExit(InputState input)
    {
        if (!_undergroundMode) return false;

        var sphere = FindSphereShape();
        if (sphere is null) return false;

        var dx = 0f;
        var dy = 0f;
        if (input.Left) dx -= 1;
        if (input.Right) dx += 1;
        if (input.Up) dy -= 1;
        if (input.Down) dy += 1;
        if (dx == 0 && dy == 0) return false;

        var len = MathF.Sqrt(dx * dx + dy * dy);
        dx /= len;
        dy /= len;

        var radius = World.Player.CollisionRadius;
        // Probe slightly beyond the collision boundary in the movement direction
        var probeX = World.Player.X + dx * (radius + 0.5f);
        var probeY = World.Player.Y + dy * (radius + 0.5f);

        var tileX = (int)MathF.Floor(probeX);
        var tileY = (int)MathF.Floor(probeY);

        // Use actual sphere geometry instead of the density map to decide whether
        // the probe tile is outside the sphere. The density map is only valid for
        // the current segment  neighbor segments may not be loaded yet and would
        // read as void, causing a false exit on segment boundaries.
        var seg = World.Player.Position.Segment;
        if (!IsTileInsideSphere(sphere, seg, tileX, tileY, _zSliceZ))
        {
            // Do NOT exit if the player is heading toward a dug dungeon tile.
            // Only suppress the exit when the probe tile (the tile ahead in the
            // movement direction) is itself dug  this keeps the player inside
            // corridors that extend close to the sphere edge while still allowing
            // an exit when walking toward the void through a dungeon entrance.
            var size = Session.Config.SegmentSizeTiles;
            var absZ = (long)Math.Round(_zSliceZ * size);

            var digState = CurrentDigState;
            if (digState != null)
            {
                var probeAbsX = seg.SegX * size + tileX;
                var probeAbsY = seg.SegY * size + tileY;
                if (digState.IsDug(probeAbsX, probeAbsY, absZ))
                    return false;
            }

            return TrySurfaceExit();
        }

        return false;
    }

    /// <summary>
    /// When the player is standing on a stair tile and moves toward the adjacent tread,
    /// transitions exactly one Z level in the direction the stair descends or ascends.
    /// Uses a multi-distance probe sweep so that even thin (12 tile wide) staircases
    /// trigger reliably without the probe overshooting past the stair column.
    /// After transitioning the player is snapped to the hit tile's centre so they
    /// start on the first walkable tile of the new tread.
    /// </summary>
    /// <summary>
    /// Detects when the player is walking near a closed unlocked door and
    /// applies distance-based push-to-open: the door angle is driven by how
    /// far the player has penetrated past the door surface plane.
    /// When the player backs away, the door retreats naturally.
    /// <para>
    /// For one-way doors, push-to-open only works from the face side (the side
    /// the door swings toward). From the other side the door acts as a wall.
    /// For two-way doors, the door swings away from the player regardless of
    /// which side they push from.
    /// </para>
    /// </summary>
    private void UpdateDoorPush(InputState input, float deltaSeconds)
    {
        if (!_undergroundMode) return;

        var digState = CurrentDigState;
        if (digState is null) return;

        var size = Session.Config.SegmentSizeTiles;
        var seg = World.Player.Position.Segment;
        var px = (int)MathF.Floor(World.Player.X);
        var py = (int)MathF.Floor(World.Player.Y);
        var absX = seg.SegX * size + px;
        var absY = seg.SegY * size + py;
        var absZ = (long)Math.Round(_zSliceZ * size);

        // Sub-tile precision absolute position
        var absXf = seg.SegX * size + World.Player.X;
        var absYf = seg.SegY * size + World.Player.Y;

        // Check the player's CURRENT tile for a door first, then the facing tile.
        var door = digState.Doors.GetDoorAt(absX, absY, absZ);

        if (door is null)
        {
            // Fallback: check the tile one step ahead
            var facingTileX = absX + (long)MathF.Round(MathF.Sin(FacingAngle));
            var facingTileY = absY + (long)MathF.Round(-MathF.Cos(FacingAngle));
            door = digState.Doors.GetDoorAt(facingTileX, facingTileY, absZ);
        }

        if (door is null || door.IsLocked || !door.IsAlive)
        {
            // Player moved away from door  if we were pushing, let it close gently
            if (_pushingDoorId.HasValue)
            {
                var prevDoor = digState.Doors.GetDoor(_pushingDoorId.Value);
                if (prevDoor is not null && prevDoor.IsAlive && !prevDoor.IsClickOpening
                    && prevDoor.State == DoorState.Opening && prevDoor.CurrentAngleDegrees > 0.5f)
                {
                    digState.Doors.CloseDoor(prevDoor.DoorId);
                }
            }
            _pushingDoorId = null;
            _pushAccumulator = 0f;
            _pushHighAngle = 0f;
            return;
        }

        // If the door is being opened via right-click animation, yield to it
        if (door.IsClickOpening)
        {
            _pushingDoorId = null;
            _pushAccumulator = 0f;
            _pushHighAngle = 0f;
            return;
        }

        // Check if the player can push from this side (one-way vs two-way).
        if (!DoorSwingCalculator.CanPushFrom(door, absXf, absYf, out var effectiveSwing))
        {
            // Player moved to wrong side  let door close gently
            if (_pushingDoorId == door.DoorId && door.State == DoorState.Opening
                && door.CurrentAngleDegrees > 0.5f)
            {
                digState.Doors.CloseDoor(door.DoorId);
            }
            _pushingDoorId = null;
            _pushAccumulator = 0f;
            _pushHighAngle = 0f;
            return;
        }

        // For two-way doors starting from closed, update the swing direction
        if (door.IsTwoWaySwing && door.CurrentAngleDegrees < 0.5f && door.SwingDirection != effectiveSwing)
        {
            door.SwingDirection = effectiveSwing;
        }

        // Compute perpendicular distance from the player to the door surface plane.
        var (nx, ny) = DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
        var doorCenterX = door.AbsX + 0.5f;
        var doorCenterY = door.AbsY + 0.5f;

        // Negate: face-side player (dot < 0) ? positive push distance
        var signedDist = -((float)((absXf - doorCenterX) * nx + (absYf - doorCenterY) * ny));

        // Push distance is how far the player has moved into / past the door surface.
        var pushDist = MathF.Max(0f, signedDist);

        // Smoothly track the push distance to avoid jitter
        if (_pushingDoorId != door.DoorId)
        {
            _pushingDoorId = door.DoorId;
            _pushAccumulator = pushDist;
            _pushHighAngle = door.CurrentAngleDegrees;

            // If the door is currently closing (from a previous push retreat),
            // take over from the closing animation
            if (door.State == DoorState.Closing && pushDist > 0.05f)
            {
                door.State = DoorState.Opening;
            }
        }
        else
        {
            // Smooth toward target distance for gentle motion
            var smoothRate = 8f * deltaSeconds;
            _pushAccumulator += (pushDist - _pushAccumulator) * MathF.Min(1f, smoothRate);
        }

        var targetAngle = DoorSwingCalculator.PushDistanceToAngle(_pushAccumulator, door.MaxSwingDegrees);

        // Track the highest angle reached during this push session
        if (targetAngle > _pushHighAngle)
        {
            _pushHighAngle = targetAngle;
        }

        // Only drive the door angle when we're increasing the opening.
        // When the player retreats (targetAngle drops below high-water mark),
        // transition to gentle closing instead of fighting the push.
        if (targetAngle >= door.CurrentAngleDegrees - 1f)
        {
            // Player is actively pushing or holding position  drive the angle
            if (door.State == DoorState.Closing)
            {
                // Override closing animation  player is pushing again
                door.State = DoorState.Opening;
            }
            digState.Doors.SetDoorAngle(door.DoorId, targetAngle);
        }
        else
        {
            // Player has retreated  let the door close gently via animation
            if (door.State == DoorState.Opening && door.CurrentAngleDegrees > 0.5f)
            {
                digState.Doors.CloseDoor(door.DoorId);
            }
            _pushingDoorId = null;
            _pushAccumulator = 0f;
            _pushHighAngle = 0f;
        }
    }

    private bool TryStairTransition(InputState input)
    {
        if (!_undergroundMode) return false;

        var digState = CurrentDigState;
        if (digState is null) return false;

        var size = Session.Config.SegmentSizeTiles;
        var seg = World.Player.Position.Segment;
        var px = (int)MathF.Floor(World.Player.X);
        var py = (int)MathF.Floor(World.Player.Y);
        var absX = seg.SegX * size + px;
        var absY = seg.SegY * size + py;
        var absZ = (long)Math.Round(_zSliceZ * size);

        if (!digState.IsStairs(absX, absY, absZ)) return false;

        var mdx = 0f;
        var mdy = 0f;
        if (input.Left) mdx -= 1;
        if (input.Right) mdx += 1;
        if (input.Up) mdy -= 1;
        if (input.Down) mdy += 1;
        if (mdx == 0 && mdy == 0) return false;

        var len = MathF.Sqrt(mdx * mdx + mdy * mdy);
        mdx /= len;
        mdy /= len;

        // Determine the stair descent direction (upper Z ? lower Z).
        // First try the stored direction, then infer from adjacent treads.
        int stairDirX = 0, stairDirY = 0;
        var dirByte = digState.GetDirection(absX, absY, absZ);
        if (dirByte <= 3)
        {
            (stairDirX, stairDirY) = dirByte switch
            {
                0 => (0, -1),  // North
                1 => (1, 0),   // East
                2 => (0, 1),   // South
                3 => (-1, 0),  // West
                _ => (0, 0)
            };
        }
        else
        {
            // Infer direction from adjacent stair tiles: the next tread down
            // is 1 tile offset from the current tread in the descent direction.
            ReadOnlySpan<(int dx, int dy)> cardinals = [(0, -1), (1, 0), (0, 1), (-1, 0)];
            foreach (var (ddx, ddy) in cardinals)
            {
                if (digState.IsStairs(absX + ddx, absY + ddy, absZ - 1))
                {
                    stairDirX = ddx;
                    stairDirY = ddy;
                    break;
                }
            }
            // If at the bottom tread, check Z+1 for the previous tread and reverse
            if (stairDirX == 0 && stairDirY == 0)
            {
                foreach (var (ddx, ddy) in cardinals)
                {
                    if (digState.IsStairs(absX + ddx, absY + ddy, absZ + 1))
                    {
                        stairDirX = -ddx;
                        stairDirY = -ddy;
                        break;
                    }
                }
            }
            if (stairDirX == 0 && stairDirY == 0) return false;
        }

        // Dot product of movement with stair direction:
        // positive = moving in descent direction, negative = ascent
        var dot = mdx * stairDirX + mdy * stairDirY;
        if (Math.Abs(dot) < 0.3f) return false; // perpendicular to stairs

        var delta = dot > 0 ? -1 : 1;
        var targetZ = absZ + delta;

        // Compute the expected next tread position along the staircase
        var stepSign = dot > 0 ? 1 : -1;
        var nextAbsX = absX + (long)(stairDirX * stepSign);
        var nextAbsY = absY + (long)(stairDirY * stepSign);

        // Check if the target Z has stairs (normal mid-staircase transition)
        // or a dug tile (bottom/top endpoint ? dungeon room transition)
        var hasStairsAtNext = digState.IsStairs(nextAbsX, nextAbsY, targetZ)
                           || digState.IsStairs(absX, absY, targetZ);
        var hasDugAtNext = digState.IsDug(nextAbsX, nextAbsY, targetZ)
                        || digState.IsDug(absX, absY, targetZ);

        if (!hasStairsAtNext && !hasDugAtNext) return false;

        if (!TryChangeZLevel(delta)) return false;

        // Snap to the next tread or dungeon room entry position
        long snapAbsX, snapAbsY;
        if (digState.IsDug(nextAbsX, nextAbsY, targetZ))
        {
            snapAbsX = nextAbsX;
            snapAbsY = nextAbsY;
        }
        else
        {
            snapAbsX = absX;
            snapAbsY = absY;
        }

        var snapLocalX = Math.Clamp((int)(snapAbsX - seg.SegX * size), 0, size - 1);
        var snapLocalY = Math.Clamp((int)(snapAbsY - seg.SegY * size), 0, size - 1);
        World.Player.Position = new SpatialCoordinate(
            World.Player.Position.Segment,
            new LocalPosition(snapLocalX + 0.5f, snapLocalY + 0.5f, World.Player.Position.Local.Z));

        _stairTransitionCooldown = StairTransitionCooldownSecs;
        DebugLog.Log($"[STAIRS] Transitioned Z by {delta} from absZ={absZ}");
        return true;
    }

    /// <summary>
    /// Peeks at the material at the given tile position without modifying any state.
    /// Used to compute ore resistance before applying damage.
    /// </summary>
    /// <param name="tileX">Screen tile X.</param>
    /// <param name="tileY">Screen tile Y.</param>
    /// <param name="underground">True for underground mode, false for surface mode.</param>
    public DefinitionId PeekMaterialAt(int tileX, int tileY, bool underground)
    {
        var sphere = FindSphereShape();
        if (sphere is null) return default;

        var digState = CurrentDigState;
        if (digState is null) return default;

        var size = Session.Config.SegmentSizeTiles;

        long absX, absY, absZ;

        if (underground)
        {
            var seg = World.Player.Position.Segment;
            var segOffsetX = (long)Math.Floor((double)tileX / size);
            var segOffsetY = (long)Math.Floor((double)tileY / size);
            var localX = tileX - (int)(segOffsetX * size);
            var localY = tileY - (int)(segOffsetY * size);
            var targetSeg = seg.Offset(segOffsetX, segOffsetY, 0);
            absX = targetSeg.SegX * size + localX;
            absY = targetSeg.SegY * size + localY;
            absZ = (long)Math.Round(_zSliceZ * size);
        }
        else
        {
            var tileUnit = 1.0 / size;
            var R = sphere.Radius;
            var centerInt = size / 2;
            var angStep = tileUnit / R;
            var playerGridPhi = (long)Math.Floor(_unwrappedPhi / angStep);
            var playerGridTheta = (long)Math.Floor(_unwrappedTheta / angStep);
            var gridPhi = playerGridPhi + (tileX - centerInt);
            var gridTheta = playerGridTheta + (tileY - centerInt);
            var tilePhi = (gridPhi + 0.5) * angStep;
            var tileTheta = (gridTheta + 0.5) * angStep;
            var sinTT = Math.Sin(tileTheta);
            double sx = sinTT * Math.Cos(tilePhi);
            double sy = sinTT * Math.Sin(tilePhi);
            double sz = Math.Cos(tileTheta);
            var surfX = sphere.CenterX + R * sx;
            var surfY = sphere.CenterY + R * sy;
            var surfZ = sphere.CenterZ + R * sz;
            var worldX = surfX - sx * tileUnit;
            var worldY = surfY - sy * tileUnit;
            var worldZ = surfZ - sz * tileUnit;
            var segX = (long)Math.Floor(worldX);
            var segY = (long)Math.Floor(worldY);
            var lx = (int)((worldX - segX) * size);
            var ly = (int)((worldY - segY) * size);
            absX = segX * size + lx;
            absY = segY * size + ly;
            absZ = (long)Math.Round(worldZ * size);
        }

        var materialId = digState.GetMaterialId(absX, absY, absZ);
        if (materialId == default && digState.MaterialProfile is { } profile)
            materialId = MaterialResolver.Resolve(profile, sphere, size, absX, absY, absZ);
        return materialId;
    }

    /// <summary>
    /// Digs a voxel at the specified tile position on the current Z slice.
    /// Returns a <see cref="MineVoxelResult"/> indicating success and the material
    /// that occupied the voxel (for inventory yield).
    /// Uses the 2D XY cross-section check (consistent with <see cref="ApplyZSliceToMap"/>).
    /// </summary>
    /// <param name="tileX">Screen tile X.</param>
    /// <param name="tileY">Screen tile Y.</param>
    /// <param name="damage">Damage dealt by this swing. 0 = instant dig (legacy).</param>
    /// <param name="oreResistance">Total HP of the ore type. Only used when <paramref name="damage"/> &gt; 0.</param>
    public MineVoxelResult TryDigVoxelAt(int tileX, int tileY, double damage = 0, double oreResistance = 0)
    {
        if (!_undergroundMode) return default;

        var sphere = FindSphereShape();
        if (sphere is null) return default;

        var digState = CurrentDigState;
        if (digState is null) return default;

        var size = Session.Config.SegmentSizeTiles;
        var seg = World.Player.Position.Segment;

        // Resolve tile coordinates: tileX/tileY may be out-of-bounds (into a neighbour
        // segment) when the player clicks on a rendered neighbour tile.
        var segOffsetX = (long)Math.Floor((double)tileX / size);
        var segOffsetY = (long)Math.Floor((double)tileY / size);
        var localX = tileX - (int)(segOffsetX * size);
        var localY = tileY - (int)(segOffsetY * size);
        var targetSeg = seg.Offset(segOffsetX, segOffsetY, 0);

        // Check that the tile is inside the sphere's XY cross-section at current Z
        // (uses the same 2D check as ApplyZSliceToMap for consistency)
        var tileSize = 1.0 / size;
        var radiusSq = sphere.Radius * sphere.Radius;
        var dz = _zSliceZ - sphere.CenterZ;
        var xyRadiusSq = radiusSq - (dz * dz);
        if (xyRadiusSq < 0) return default;

        var worldTileX = targetSeg.SegX + (localX + 0.5) * tileSize;
        var worldTileY = targetSeg.SegY + (localY + 0.5) * tileSize;
        var dx = worldTileX - sphere.CenterX;
        var dy = worldTileY - sphere.CenterY;
        if (dx * dx + dy * dy > xyRadiusSq)
            return default;

        var absX = targetSeg.SegX * size + localX;
        var absY = targetSeg.SegY * size + localY;
        var absZ = (long)Math.Round(_zSliceZ * size);

        if (digState.IsDug(absX, absY, absZ))
            return default; // Already dug

        // Capture the material before digging (explicit assignment or depth-resolved)
        var materialId = digState.GetMaterialId(absX, absY, absZ);
        if (materialId == default && digState.MaterialProfile is { } profile)
            materialId = MaterialResolver.Resolve(profile, sphere, size, absX, absY, absZ);

        // Multi-hit HP tracking
        if (damage > 0 && oreResistance > 0)
        {
            var key = (absX, absY, absZ);
            if (!_voxelHp.TryGetValue(key, out var entry))
                entry = (oreResistance, oreResistance);

            var dealt = Math.Min(damage, entry.Current);
            var fraction = dealt / oreResistance;
            var voxelVolume = tileSize * tileSize * tileSize;
            var removedVolume = fraction * voxelVolume;

            var remaining = entry.Current - dealt;
            if (remaining > 0)
            {
                _voxelHp[key] = (remaining, entry.Max);
                DebugLog.Log($"[DIG] Hit voxel at abs({absX},{absY},{absZ}) dmg={damage:F1} remaining={remaining:F1}");
                return new MineVoxelResult(true, materialId, absX, absY, absZ,
                    VoxelBroken: false, RemainingHp: remaining, RemovedVolume: removedVolume);
            }

            _voxelHp.Remove(key);

            digState.SetDug(absX, absY, absZ);
            digState.RemoveMaterialId(absX, absY, absZ);
            ApplyZSlice();

            DebugLog.Log($"[DIG] Voxel dug at abs({absX},{absY},{absZ}) seg={targetSeg} local=({localX},{localY}) mat={materialId} | Total dug: {digState.DugCount}");
            return new MineVoxelResult(true, materialId, absX, absY, absZ,
                VoxelBroken: true, RemainingHp: 0, RemovedVolume: removedVolume);
        }

        digState.SetDug(absX, absY, absZ);
        digState.RemoveMaterialId(absX, absY, absZ);

        // Refresh the density map so the dug tile becomes walkable
        ApplyZSlice();

        var fullVoxelVol = tileSize * tileSize * tileSize;
        DebugLog.Log($"[DIG] Voxel dug at abs({absX},{absY},{absZ}) seg={targetSeg} local=({localX},{localY}) mat={materialId} | Total dug: {digState.DugCount}");
        return new MineVoxelResult(true, materialId, absX, absY, absZ,
            VoxelBroken: true, RemainingHp: 0, RemovedVolume: fullVoxelVol);
    }

    /// <summary>
    /// Digs a single tile on the planet surface at the given screen-tile position.
    /// Uses the same inverse projection as <see cref="ApplySurfaceProjection"/> to map
    /// the screen tile to a 3D point on the sphere, steps 1 tile inward, and marks
    /// the resulting voxel as dug. Returns a <see cref="MineVoxelResult"/> indicating
    /// success and the material that occupied the voxel.
    /// </summary>
    /// <param name="screenTileX">Screen tile X.</param>
    /// <param name="screenTileY">Screen tile Y.</param>
    /// <param name="damage">Damage dealt by this swing. 0 = instant dig (legacy).</param>
    /// <param name="oreResistance">Total HP of the ore type. Only used when <paramref name="damage"/> &gt; 0.</param>
    public MineVoxelResult TryDigSurfaceTile(int screenTileX, int screenTileY, double damage = 0, double oreResistance = 0)
    {
        if (!_surfaceMode) return default;

        var sphere = FindSphereShape();
        if (sphere is null) return default;

        var digState = CurrentDigState;
        if (digState is null) return default;

        var size = Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / size;
        var R = sphere.Radius;
        var centerInt = size / 2;

        // Check the tile is within the visible hemisphere (solid = beyond horizon)
        if (World.Map.Sample(screenTileX, screenTileY) > 0)
            return default;

        // Compute grid-aligned sphere direction  uses the same integer grid
        // as the terrain tile hash so dig and overlay are perfectly synchronised.
        var angStep = tileUnit / R;
        var playerGridPhi = (long)Math.Floor(_unwrappedPhi / angStep);
        var playerGridTheta = (long)Math.Floor(_unwrappedTheta / angStep);
        var gridPhi = playerGridPhi + (screenTileX - centerInt);
        var gridTheta = playerGridTheta + (screenTileY - centerInt);

        // Check uniqueness on the surface grid (avoids pole strips where
        // many grid-phi values map to the same Cartesian voxel).
        if (digState.IsSurfaceDug(gridPhi, gridTheta))
            return default;

        var tilePhi = (gridPhi + 0.5) * angStep;
        var tileTheta = (gridTheta + 0.5) * angStep;
        var sinTT = Math.Sin(tileTheta);
        double sx = sinTT * Math.Cos(tilePhi);
        double sy = sinTT * Math.Sin(tilePhi);
        double sz = Math.Cos(tileTheta);

        // Surface point on the sphere, then step 1 tile inward toward centre
        var surfX = sphere.CenterX + R * sx;
        var surfY = sphere.CenterY + R * sy;
        var surfZ = sphere.CenterZ + R * sz;
        var worldX = surfX - sx * tileUnit;
        var worldY = surfY - sy * tileUnit;
        var worldZ = surfZ - sz * tileUnit;

        // Compute voxel coordinates
        var segX = (long)Math.Floor(worldX);
        var segY = (long)Math.Floor(worldY);
        var tileX = (int)((worldX - segX) * size);
        var tileY = (int)((worldY - segY) * size);
        var absX = segX * size + tileX;
        var absY = segY * size + tileY;
        var absZ = (long)Math.Round(worldZ * size);

        // Capture the material before digging (surface tiles use depth-based resolution)
        var materialId = digState.GetMaterialId(absX, absY, absZ);
        if (materialId == default && digState.MaterialProfile is { } profile)
            materialId = MaterialResolver.Resolve(profile, sphere, size, absX, absY, absZ);

        // Multi-hit HP tracking
        if (damage > 0 && oreResistance > 0)
        {
            var key = (absX, absY, absZ);
            if (!_voxelHp.TryGetValue(key, out var entry))
                entry = (oreResistance, oreResistance);

            var dealt = Math.Min(damage, entry.Current);
            var fraction = dealt / oreResistance;
            var voxelVolume = tileUnit * tileUnit * tileUnit;
            var removedVolume = fraction * voxelVolume;

            var remaining = entry.Current - dealt;
            if (remaining > 0)
            {
                _voxelHp[key] = (remaining, entry.Max);
                DebugLog.Log($"[DIG] Hit surface voxel at abs({absX},{absY},{absZ}) dmg={damage:F1} remaining={remaining:F1}");
                return new MineVoxelResult(true, materialId, absX, absY, absZ,
                    VoxelBroken: false, RemainingHp: remaining, RemovedVolume: removedVolume);
            }

            _voxelHp.Remove(key);

            digState.SetSurfaceDug(gridPhi, gridTheta, absX, absY, absZ);
            digState.RemoveMaterialId(absX, absY, absZ);
            ApplySurfaceProjection(sphere);

            DebugLog.Log($"[DIG] Surface tile dug at grid({gridPhi},{gridTheta}) abs({absX},{absY},{absZ}) mat={materialId} | Total dug: {digState.DugCount}");
            return new MineVoxelResult(true, materialId, absX, absY, absZ,
                VoxelBroken: true, RemainingHp: 0, RemovedVolume: removedVolume);
        }

        digState.SetSurfaceDug(gridPhi, gridTheta, absX, absY, absZ);
        digState.RemoveMaterialId(absX, absY, absZ);

        // Refresh the surface projection so the overlay shows the new dug tile immediately
        ApplySurfaceProjection(sphere);

        var fullVoxelVolume = tileUnit * tileUnit * tileUnit;
        DebugLog.Log($"[DIG] Surface tile dug at grid({gridPhi},{gridTheta}) abs({absX},{absY},{absZ}) mat={materialId} | Total dug: {digState.DugCount}");
        return new MineVoxelResult(true, materialId, absX, absY, absZ,
            VoxelBroken: true, RemainingHp: 0, RemovedVolume: fullVoxelVolume);
    }

    /// <summary>
    /// Resolves which dungeon a surface entry tile belongs to by converting the
    /// screen tile to sphere grid coordinates and matching against
    /// <see cref="CelestialBodyState.SurfaceEntryPositions"/>.
    /// Returns the dungeon index, or -1 if no entry matches.
    /// </summary>
    public int ResolveSurfaceEntryDungeonIndex(int screenTileX, int screenTileY)
    {
        if (!_surfaceMode) return -1;

        var sphere = FindSphereShape();
        if (sphere is null) return -1;

        var digState = CurrentDigState;
        if (digState is null) return -1;

        var size = Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / size;
        var R = sphere.Radius;
        var centerInt = size / 2;
        var angStep = tileUnit / R;

        var playerGridPhi = (long)Math.Floor(_unwrappedPhi / angStep);
        var playerGridTheta = (long)Math.Floor(_unwrappedTheta / angStep);
        var gridPhi = playerGridPhi + (screenTileX - centerInt);
        var gridTheta = playerGridTheta + (screenTileY - centerInt);

        if (!digState.IsSurfaceEntry(gridPhi, gridTheta))
            return -1;

        // Convert grid coords to 3D voxel position (same as TryDigSurfaceTile)
        var tilePhi = (gridPhi + 0.5) * angStep;
        var tileTheta = (gridTheta + 0.5) * angStep;
        var sinTT = Math.Sin(tileTheta);
        double sx = sinTT * Math.Cos(tilePhi);
        double sy = sinTT * Math.Sin(tilePhi);
        double sz = Math.Cos(tileTheta);

        var surfX = sphere.CenterX + R * sx;
        var surfY = sphere.CenterY + R * sy;
        var surfZ = sphere.CenterZ + R * sz;
        var worldX = surfX - sx * tileUnit;
        var worldY = surfY - sy * tileUnit;
        var worldZ = surfZ - sz * tileUnit;

        var segX = (long)Math.Floor(worldX);
        var segY = (long)Math.Floor(worldY);
        var absX = segX * size + (int)((worldX - segX) * size);
        var absY = segY * size + (int)((worldY - segY) * size);
        var absZ = (long)Math.Round(worldZ * size);

        // Match against entry positions by proximity (entries store absolute voxel coords)
        var entries = digState.SurfaceEntryPositions;
        var bestDist = long.MaxValue;
        var bestIdx = -1;
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var dx = e.AbsX - absX;
            var dy = e.AbsY - absY;
            var dz = e.AbsZ - absZ;
            var d = dx * dx + dy * dy + dz * dz;
            if (d < bestDist)
            {
                bestDist = d;
                bestIdx = i;
            }
        }

        // Accept matches within a small tolerance (entries may be off by a voxel)
        if (bestIdx >= 0 && bestDist <= 9)
            return entries[bestIdx].DungeonIndex;

        return -1;
    }

    /// <summary>
    /// Teleports the player to the surface entry matching the given dungeon index
    /// without entering underground. Used by the dungeon browser panel.
    /// </summary>
    private PhysicalDungeonId? _lastPhysicalEntry;

    public bool TryTravelToPhysicalSurfaceEntry(PhysicalDungeonId target)
    {
        if(!IsPlaying||IsJumping||_characterService?.GetCurrentCharacter()?.IsDead==true||
           _physicalMotion is not { } motion||!motion.TryTravelToSurfaceEntry(target))return false;
        _lastPhysicalEntry=target;
        EffectiveSpeedTilesPerSecond=0;
        IsRunning=false;
        _multiplayer.UpdateLocalPlayer(motion.Position);
        return true;
    }

    /// <summary>Legacy surface browser action; physical sessions use the same-body command.</summary>
    public bool TeleportToDungeonSurface(int dungeonIndex)
    {
        if(_physicalMotion is { BodyId: { } bodyId })
            return TryTravelToPhysicalSurfaceEntry(new(bodyId,dungeonIndex));
        if (!_surfaceMode) return false;

        var sphere = FindSphereShape();
        if (sphere is null) return false;

        var digState = CurrentDigState;
        if (digState is null) return false;

        var entries = digState.SurfaceEntryPositions;
        var entryIdx = -1;
        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i].DungeonIndex == dungeonIndex)
            {
                entryIdx = i;
                break;
            }
        }

        if (entryIdx < 0) return false;

        _currentSurfaceEntryIndex = entryIdx;
        var entry = entries[entryIdx];
        var targetTheta = entry.Theta;
        var targetPhi = entry.Phi;
        if (targetPhi < 0) targetPhi += 2 * Math.PI;

        var deltaPhi = targetPhi - _spherePhi;
        if (deltaPhi > Math.PI) deltaPhi -= 2 * Math.PI;
        if (deltaPhi < -Math.PI) deltaPhi += 2 * Math.PI;
        _unwrappedPhi += deltaPhi;
        _unwrappedTheta += (targetTheta - _sphereTheta);

        _sphereTheta = targetTheta;
        _spherePhi = targetPhi;

        var worldX = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
        var worldY = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
        var worldZ = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);
        _zSliceZ = worldZ;

        var newSegAddr = new SegmentAddress(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(worldZ));

        var prevSegAddr = World.Player.Position.Segment;
        if (newSegAddr != prevSegAddr)
            HandleSurfaceSegmentChange(newSegAddr, prevSegAddr);
        else
            ApplySurfaceProjection(sphere);

        var size = Session.Config.SegmentSizeTiles;
        var half = (float)(size / 2);
        World.Player.Position = new SpatialCoordinate(
            World.Player.Position.Segment,
            new LocalPosition(half + _surfaceFracPhi, half + _surfaceFracTheta, 0f));

        DebugLog.Log($"[TELEPORT] Teleported to dungeon {dungeonIndex} surface entry");
        return true;
    }

    /// <summary>
    /// Sets the active surface entry to the one matching the given dungeon index,
    /// then transitions from surface mode into underground mode.
    /// Returns true if the transition succeeded.
    /// </summary>
    public bool EnterDungeonByIndex(int dungeonIndex)
    {
        if (!_surfaceMode) return false;

        var sphere = FindSphereShape();
        if (sphere is null) return false;

        var digState = CurrentDigState;
        if (digState is null) return false;

        var entries = digState.SurfaceEntryPositions;
        var entryIdx = -1;
        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i].DungeonIndex == dungeonIndex)
            {
                entryIdx = i;
                break;
            }
        }

        if (entryIdx < 0) return false;

        // Teleport to the entry on the surface first (same as CycleSurfaceEntry)
        _currentSurfaceEntryIndex = entryIdx;
        var entry = entries[entryIdx];
        var targetTheta = entry.Theta;
        var targetPhi = entry.Phi;
        if (targetPhi < 0) targetPhi += 2 * Math.PI;

        var deltaPhi = targetPhi - _spherePhi;
        if (deltaPhi > Math.PI) deltaPhi -= 2 * Math.PI;
        if (deltaPhi < -Math.PI) deltaPhi += 2 * Math.PI;
        _unwrappedPhi += deltaPhi;
        _unwrappedTheta += (targetTheta - _sphereTheta);

        _sphereTheta = targetTheta;
        _spherePhi = targetPhi;

        // Compute 3D world position and update segment (matching CycleSurfaceEntry)
        var worldX = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
        var worldY = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
        var worldZ = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);
        _zSliceZ = worldZ;

        var newSegAddr = new SegmentAddress(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(worldZ));

        var prevSegAddr = World.Player.Position.Segment;
        if (newSegAddr != prevSegAddr)
            HandleSurfaceSegmentChange(newSegAddr, prevSegAddr);
        else
            ApplySurfaceProjection(sphere);

        var size = Session.Config.SegmentSizeTiles;
        var half = (float)(size / 2);
        World.Player.Position = new SpatialCoordinate(
            World.Player.Position.Segment,
            new LocalPosition(half + _surfaceFracPhi, half + _surfaceFracTheta, 0f));

        // Now enter underground
        return EnterUnderground();
    }

    // ??????????????????????????????????????????????????????????????
    //  Free-flight space mode
    // ??????????????????????????????????????????????????????????????

    /// <summary>
    /// Applies thrust along the Z axis in space mode.
    /// deltaTiles is pre-multiplied by delta-time (speed * dt in tile units).
    /// </summary>
    public void AdjustSpaceZ(double deltaTiles)
    {
        if (_physicalMotion is { } motion) { motion.AdjustVertical(deltaTiles); return; }
        if (!_spaceMode) return;
        _spaceVZ += deltaTiles * SpaceSpeedMultiplier / Session.Config.SegmentSizeTiles;
    }

    /// <summary>
    /// Transitions from surface mode to free-flight space mode.
    /// Converts (?, ?, altitude) to absolute coordinates and gives
    /// a small outward escape velocity so the player drifts away from
    /// the planet. A grace timer prevents immediate re-entry.
    /// </summary>
    private void TransitionToSpace()
    {
        var (x, y, z) = GetPlayerAbsolutePosition();
        _spaceX = x;
        _spaceY = y;
        _spaceZ = z;

        // Give a small outward escape velocity so the player drifts away from
        // the planet instead of being immediately pulled back by gravity.
        var sphere = FindSphereShape();
        if (sphere is not null)
        {
            var dx = x - sphere.CenterX;
            var dy = y - sphere.CenterY;
            var dz = z - sphere.CenterZ;
            var dist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (dist > 1e-10)
            {
                _spaceVX = (dx / dist) * EscapeVelocityMultiplier;
                _spaceVY = (dy / dist) * EscapeVelocityMultiplier;
                _spaceVZ = (dz / dist) * EscapeVelocityMultiplier;
            }
            else
            {
                _spaceVX = _spaceVY = _spaceVZ = 0;
            }
        }
        else
        {
            _spaceVX = _spaceVY = _spaceVZ = 0;
        }

        _spaceEntryGraceTimer = SpaceEntryGracePeriod;
        _surfaceMode = false;
        _undergroundMode = false;
        _spaceMode = true;
        _surfaceAltitude = 0;
        _surfaceTileTypes = null;
        _surfaceTileLat = null;
        _surfaceTileLon = null;

        UpdateSpaceSegmentPosition();
        ApplySpaceMap();

        DebugLog.Log($"[SPACE] Transitioned to space at ({_spaceX:F3}, {_spaceY:F3}, {_spaceZ:F3})");
    }

    /// <summary>
    /// Transitions from space mode to surface mode on the given sphere.
    /// Converts absolute position to (?, ?) relative to the sphere.
    /// </summary>
    private void TransitionToSurface(Region region, SphereRegionShape sphere)
    {
        _spaceMode = false;
        _surfaceMode = true;
        _undergroundMode = false;
        _spaceVX = _spaceVY = _spaceVZ = 0;

        var dx = _spaceX - sphere.CenterX;
        var dy = _spaceY - sphere.CenterY;
        var dz = _spaceZ - sphere.CenterZ;
        var r = Math.Sqrt(dx * dx + dy * dy + dz * dz);

        _sphereTheta = Math.Acos(Math.Clamp(dz / Math.Max(r, 1e-10), -1.0, 1.0));
        _spherePhi = Math.Atan2(dy, dx);
        if (_spherePhi < 0) _spherePhi += 2 * Math.PI;

        _surfaceAltitude = SpaceTransitionAltitude;

        var worldX = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
        var worldY = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
        var worldZ = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);
        _zSliceZ = worldZ;

        var segAddr = new SegmentAddress(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(worldZ));

        var prevSeg = World.Player.Position.Segment;
        if (segAddr != prevSeg)
            HandleSurfaceSegmentChange(segAddr, prevSeg);
        else
            ApplySurfaceProjection(sphere);

        var half = (float)(Session.Config.SegmentSizeTiles / 2);
        World.Player.Position = new SpatialCoordinate(segAddr, new LocalPosition(half, half, 0f));

        DebugLog.Log($"[SPACE] Re-entered surface of {region.Name} at ?={_sphereTheta:F3}, ?={_spherePhi:F3}");
    }

    /// <summary>
    /// Updates player velocity and position in space mode.
    /// WASD applies thrust, nearby spheres exert gravitational pull,
    /// and a friction term provides damping so the player coasts to a stop.
    /// </summary>
    private void UpdateSpaceMovement(InputState input, float deltaSeconds)
    {
        var size = Session.Config.SegmentSizeTiles;
        var current = SpatialCoordinateMath.FromSegmentUnits(_spaceX,_spaceY,_spaceZ,size);
        var next = SpaceFlightPhysics.Step(new SpaceFlightState(current,(_spaceVX*size,_spaceVY*size,_spaceVZ*size)),
            input,deltaSeconds,SpeedTilesPerSecond,size,Spatial?.FindAllSphereRegions() ??
                Array.Empty<(Region Region,SphereRegionShape Sphere)>());
        _spaceX = next.Position.Segment.SegX + (double)next.Position.Local.X/size;
        _spaceY = next.Position.Segment.SegY + (double)next.Position.Local.Y/size;
        _spaceZ = next.Position.Segment.SegZ + (double)next.Position.Local.Z/size;
        (_spaceVX,_spaceVY,_spaceVZ) = (next.Velocity.X/size,next.Velocity.Y/size,next.Velocity.Z/size);

        UpdateSpaceSegmentPosition();
    }

    /// <summary>
    /// Converts absolute space coordinates to segment address + local position
    /// and performs segment transitions as needed.
    /// </summary>
    private void UpdateSpaceSegmentPosition()
    {
        if (Spatial is null) return;

        var segSize = Session.Config.SegmentSizeTiles;
        var segX = (long)Math.Floor(_spaceX);
        var segY = (long)Math.Floor(_spaceY);
        var segZ = (long)Math.Floor(_spaceZ);
        var localX = (float)((_spaceX - segX) * segSize);
        var localY = (float)((_spaceY - segY) * segSize);
        var localZ = (float)((_spaceZ - segZ) * segSize);

        var newSegAddr = new SegmentAddress(segX, segY, segZ);
        var prevSeg = World.Player.Position.Segment;

        if (newSegAddr != prevSeg)
        {
            Spatial.ActivateSegment(newSegAddr);
            var segment = Spatial.GetOrCreateSegment(newSegAddr);

            if (segment.Content is SegmentContent newContent)
            {
                var collisionRadius = World.Player.CollisionRadius;
                Session.SwapActiveSegment(newContent);
                World = newContent.World;
                World.Player.CollisionRadius = collisionRadius;
            }

            _activeMapLayer = 0;
            _playerLayer = 0;

            Spatial.NotifyEntitySegmentChanged(prevSeg, newSegAddr);
            Spatial.SuspendSegment(prevSeg);
            Spatial.PreloadNeighbours(newSegAddr);

            ApplySpaceMap();

            DebugLog.Log($"[SPACE] Segment change: {prevSeg} ? {newSegAddr}");
        }

        World.Player.Position = new SpatialCoordinate(
            newSegAddr,
            new LocalPosition(localX, localY, localZ));
    }

    /// <summary>
    /// Makes the current density map all-empty for space rendering.
    /// </summary>
    private void ApplySpaceMap()
    {
        var map = World.Map;
        for (var i = 0; i < map.Density.Length; i++)
            map.Density[i] = -1f;
        World.RebuildDistanceField();
    }

    /// <summary>
    /// Activates surface mode, placing the player at the north pole of the sphere
    /// and generating the initial surface-projection density map.
    /// </summary>
    private void InitializeSurfaceMode()
    {
        var sphere = FindSphereShape();
        if (sphere is null) return;

        _surfaceMode = true;
        _sphereTheta = Math.PI / 2.0; // equator (equal speed in all directions)
        _spherePhi = 0.0;
        _unwrappedTheta = _sphereTheta;
        _unwrappedPhi = _spherePhi;

        var size = Session.Config.SegmentSizeTiles;
        var half = size / 2f;

        // Compute 3D position at (?, ?) on the sphere surface
        var worldX = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
        var worldY = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
        var worldZ = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);
        _zSliceZ = worldZ;

        var segAddr = new SegmentAddress(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(worldZ));

        // Position player at centre of the density map
        World.Player.Position = new SpatialCoordinate(
            segAddr,
            new LocalPosition(half, half, 0f));

        ApplySurfaceProjection(sphere);

        DebugLog.Log($"[SURFACE] Initialized: ?={_sphereTheta:F3}, ?={_spherePhi:F3}, seg={segAddr}");
    }

    /// <summary>
    /// Converts directional input into great-circle rotation on the sphere surface.
    /// The sphere effectively "rolls" under the player who stays at the centre of the map.
    /// </summary>
    private void UpdateSurfaceMovement(InputState input, float deltaSeconds, float speedOverride = 0f)
    {
        var sphere = FindSphereShape();
        if (sphere is null) return;

        // Translate input into movement direction using FacingAngle
        var forwardX = (double)MathF.Sin(FacingAngle);
        var forwardY = (double)-MathF.Cos(FacingAngle);
        var rightX = (double)MathF.Cos(FacingAngle);
        var rightY = (double)MathF.Sin(FacingAngle);

        var dxInput = 0.0;
        var dyInput = 0.0;
        if (input.Up) { dxInput += forwardX; dyInput += forwardY; }
        if (input.Down) { dxInput -= forwardX; dyInput -= forwardY; }
        if (input.StrafeLeft) { dxInput -= rightX; dyInput -= rightY; }
        if (input.StrafeRight) { dxInput += rightX; dyInput += rightY; }
        if (dxInput == 0 && dyInput == 0) return;

        var len = Math.Sqrt(dxInput * dxInput + dyInput * dyInput);
        dxInput /= len;
        dyInput /= len;

        // Angular speed: tile-speed ? segment-speed ? angular speed on sphere
        var segSize = Session.Config.SegmentSizeTiles;
        var effectiveSpeed = speedOverride > 0f ? speedOverride : SpeedTilesPerSecond;
        var angularSpeed = effectiveSpeed / (sphere.Radius * segSize);
        var delta = angularSpeed * deltaSeconds;

        // Current position on unit sphere
        var sinT = Math.Sin(_sphereTheta);
        var cosT = Math.Cos(_sphereTheta);
        var sinP = Math.Sin(_spherePhi);
        var cosP = Math.Cos(_spherePhi);

        var nx = sinT * cosP;
        var ny = sinT * sinP;
        var nz = cosT;

        // East tangent vector (screen ? right)
        var ex = -sinP;
        var ey = cosP;
        // ez = 0

        // North tangent vector (screen ?)
        var nthX = -cosT * cosP;
        var nthY = -cosT * sinP;
        var nthZ = sinT;

        // Movement direction on the tangent plane
        // dxInput/dyInput are world-space screen directions (right/down positive);
        // east tangent = screen-right, north tangent = screen-up (-dyInput).
        var tx = dxInput * ex + (-dyInput) * nthX;
        var ty = dxInput * ey + (-dyInput) * nthY;
        var tz = (-dyInput) * nthZ;

        var tLen = Math.Sqrt(tx * tx + ty * ty + tz * tz);
        if (tLen < 1e-10) return;
        tx /= tLen; ty /= tLen; tz /= tLen;

        // Great-circle step: n' = ncos(?) + tsin(?)
        var cosD = Math.Cos(delta);
        var sinD = Math.Sin(delta);
        var newNx = nx * cosD + tx * sinD;
        var newNy = ny * cosD + ty * sinD;
        var newNz = nz * cosD + tz * sinD;

        // Re-normalise (numerical safety)
        var nLen = Math.Sqrt(newNx * newNx + newNy * newNy + newNz * newNz);
        newNx /= nLen; newNy /= nLen; newNz /= nLen;

        // Convert back to (?, ?)
        var newTheta = Math.Acos(Math.Clamp(newNz, -1.0, 1.0));
        var newPhi = Math.Atan2(newNy, newNx);
        if (newPhi < 0) newPhi += 2 * Math.PI;

        // Unwrap phi/theta to avoid Atan2 branch-cut jumps (0?2?) in the
        // integer grid.  A branch-cut crossing produces a delta near 2?;
        // wrapping the delta keeps the cumulative value continuous.
        var deltaPhi = newPhi - _spherePhi;
        if (deltaPhi > Math.PI) deltaPhi -= 2 * Math.PI;
        if (deltaPhi < -Math.PI) deltaPhi += 2 * Math.PI;
        _unwrappedPhi += deltaPhi;

        var deltaTheta = newTheta - _sphereTheta;
        _unwrappedTheta += deltaTheta;

        _sphereTheta = newTheta;
        _spherePhi = newPhi;

        // Derive 3D world position on the sphere surface
        var worldX = sphere.CenterX + sphere.Radius * Math.Sin(_sphereTheta) * Math.Cos(_spherePhi);
        var worldY = sphere.CenterY + sphere.Radius * Math.Sin(_sphereTheta) * Math.Sin(_spherePhi);
        var worldZ = sphere.CenterZ + sphere.Radius * Math.Cos(_sphereTheta);
        _zSliceZ = worldZ;

        // Determine segment from 3D position
        var newSegAddr = new SegmentAddress(
            (long)Math.Floor(worldX),
            (long)Math.Floor(worldY),
            (long)Math.Floor(worldZ));

        var prevSegAddr = World.Player.Position.Segment;

        if (newSegAddr != prevSegAddr)
            HandleSurfaceSegmentChange(newSegAddr, prevSegAddr);
        else
            ApplySurfaceProjection(sphere);

        // Use the fractional grid offsets computed inside ApplySurfaceProjection
        // (same angStep) so camera and terrain always agree on grid boundaries.
        var fracPhi = _surfaceFracPhi;
        var fracTheta = _surfaceFracTheta;

        var half = (float)(segSize / 2);
        World.Player.Position = new SpatialCoordinate(
            World.Player.Position.Segment,
            new LocalPosition(half + fracPhi, half + fracTheta, 0f));
    }

    /// <summary>
    /// Generates the density map as a surface projection: a hemisphere circle centred on the
    /// player. Tiles within angular distance ?/2 from the player are walkable (floor); tiles
    /// beyond the visible horizon are walls.
    /// </summary>
    private void ApplySurfaceProjection(SphereRegionShape sphere)
    {
        var map = World.Map;
        var size = map.Width;
        var tileSize = 1.0 / size;
        var R = sphere.Radius;

        // Hemisphere boundary in segment-coordinate units (angular distance ?/2 on sphere)
        var maxDist = R * Math.PI / 2.0;
        var maxDistSq = maxDist * maxDist;

        var centerTile = size / 2.0;
        var centerInt = size / 2;

        // Integer grid for stable tile-type hashing.
        // angStep = angular distance per tile at projection centre.
        // Use _unwrappedPhi/_unwrappedTheta so the grid changes by 1 per
        // tile instead of jumping by thousands at the Atan2 branch cut (0/2?).
        var angStep = tileSize / R;
        var playerGridPhi = (long)Math.Floor(_unwrappedPhi / angStep);
        var playerGridTheta = (long)Math.Floor(_unwrappedTheta / angStep);

        // Store fractional offsets using the SAME angStep used for terrain hashing.
        // This avoids IEEE 754 precision mismatch with an externally recomputed angStep.
        _surfaceFracPhi = (float)((_unwrappedPhi / angStep) - playerGridPhi);
        _surfaceFracTheta = (float)((_unwrappedTheta / angStep) - playerGridTheta);

        // Precompute player orientation for inverse projection
        var sinT = Math.Sin(_sphereTheta);
        var cosT = Math.Cos(_sphereTheta);
        var sinP = Math.Sin(_spherePhi);
        var cosP = Math.Cos(_spherePhi);

        // Player normal on unit sphere
        var pnx = sinT * cosP;
        var pny = sinT * sinP;
        var pnz = cosT;

        // Tangent vectors
        var ex = -sinP;           // east X
        var ey = cosP;            // east Y
        var nnx = -cosT * cosP;   // north X
        var nny = -cosT * sinP;   // north Y
        var nnz = sinT;           // north Z

        // Allocate or reuse tile type, debug coordinate, and dig overlay maps
        if (_surfaceTileTypes is null || _surfaceTileTypes.GetLength(0) != size || _surfaceTileTypes.GetLength(1) != size)
        {
            _surfaceTileTypes = new byte[size, size];
            _surfaceTileLat = new float[size, size];
            _surfaceTileLon = new float[size, size];
        }

        var digState = CurrentDigState;
        var hasDug = digState is not null && digState.SurfaceGridCount > 0;
        var hasEntries = digState is not null && digState.SurfaceEntryPositions.Count > 0;
        if (_surfaceDugOverlay is null || _surfaceDugOverlay.GetLength(0) != size || _surfaceDugOverlay.GetLength(1) != size)
            _surfaceDugOverlay = new bool[size, size];
        else
            Array.Clear(_surfaceDugOverlay);

        if (_surfaceEntryOverlay is null || _surfaceEntryOverlay.GetLength(0) != size || _surfaceEntryOverlay.GetLength(1) != size)
            _surfaceEntryOverlay = new bool[size, size];
        else
            Array.Clear(_surfaceEntryOverlay);

        var anyDugOverlay = false;
        var anySurfaceEntry = false;

        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var offsetX = (x + 0.5 - centerTile) * tileSize;
            var offsetY = (y + 0.5 - centerTile) * tileSize;
            var distSq = offsetX * offsetX + offsetY * offsetY;

            if (distSq > maxDistSq)
            {
                map.At(x, y) = 1f;
                _surfaceTileTypes[y, x] = 0;
                _surfaceTileLat![y, x] = 0f;
                _surfaceTileLon![y, x] = 0f;
                continue;
            }

            map.At(x, y) = -1f;

            // Tile type from integer grid  perfectly stable, shifts by 1 tile per grid step
            var gridPhi = playerGridPhi + (x - centerInt);
            var gridTheta = playerGridTheta + (y - centerInt);
            _surfaceTileTypes[y, x] = HashTileGrid(gridPhi, gridTheta);

            // Snow cap from grid-based latitude (stable, same integer grid as grass)
            var gridThetaAngle = (gridTheta + 0.5) * angStep;
            var gridLat = 90.0 - gridThetaAngle * (180.0 / Math.PI);
            if (Math.Abs(gridLat) > 60.0)
                _surfaceTileTypes[y, x] = 2; // snow cap

            // Inverse projection: map tile offset ? direction on tangent plane ? point on sphere
            var dist = Math.Sqrt(distSq);
            double sx, sy, sz;
            if (dist < 1e-10)
            {
                sx = pnx; sy = pny; sz = pnz;
                // Tile is at the player's position  use player's own sphere coordinate
                _surfaceTileLat![y, x] = (float)(90.0 - _sphereTheta * (180.0 / Math.PI));
                _surfaceTileLon![y, x] = (float)(_spherePhi * (180.0 / Math.PI));
            }
            else
            {
                // Angular distance on sphere from player to this tile
                var alpha = dist / R;

                // Direction on tangent plane (east = +offsetX, north = -offsetY since screen Y is down)
                var dirE = offsetX / dist;
                var dirN = -offsetY / dist;

                // 3D direction vector on tangent plane
                var tdx = dirE * ex + dirN * nnx;
                var tdy = dirE * ey + dirN * nny;
                var tdz = dirN * nnz;

                // Point on unit sphere: great-circle step from player normal
                var cosA = Math.Cos(alpha);
                var sinA = Math.Sin(alpha);
                sx = pnx * cosA + tdx * sinA;
                sy = pny * cosA + tdy * sinA;
                sz = pnz * cosA + tdz * sinA;

                // Store angular coordinates for debug display
                var thetaTile = Math.Acos(Math.Clamp(sz, -1.0, 1.0));
                var phiTile = Math.Atan2(sy, sx);
                _surfaceTileLat![y, x] = (float)(90.0 - thetaTile * (180.0 / Math.PI));
                _surfaceTileLon![y, x] = (float)(phiTile * (180.0 / Math.PI));
            }

            // Grid-aligned surface dig check  uses the same integer grid
            // coordinates as TryDigSurfaceTile so the overlay is perfectly locked
            // to terrain tiles, even at the poles where many grid-phi values would
            // otherwise collapse to the same Cartesian voxel.
            if (hasDug || hasEntries)
            {
                var gPhi = playerGridPhi + (x - centerInt);
                var gTheta = playerGridTheta + (y - centerInt);
                if (hasDug && digState!.IsSurfaceDug(gPhi, gTheta))
                {
                    _surfaceDugOverlay![y, x] = true;
                    anyDugOverlay = true;
                }
                if (hasEntries && digState!.IsSurfaceEntry(gPhi, gTheta))
                {
                    _surfaceEntryOverlay![y, x] = true;
                    anySurfaceEntry = true;
                }
            }
        }

        if (!anyDugOverlay)
            _surfaceDugOverlay = null;

        if (!anySurfaceEntry)
            _surfaceEntryOverlay = null;

        World.RebuildDistanceField();
    }

    // ComputeSurfaceDigOverlay is integrated into ApplySurfaceProjection's per-tile loop.
    // Each screen tile uses the same integer grid as the terrain tile hash to compute a
    // sphere direction, steps 1 tile inward, and checks VoxelDigState. Because the grid
    // is integer-based and identical for dig + overlay, the overlay is perfectly locked
    // to the terrain with no flickering or pole distortion.

    /// <summary>
    /// Deterministic hash of an integer tile-grid coordinate pair.
    /// The grid is aligned so that each screen tile maps to exactly one world cell,
    /// and the pattern shifts by exactly 1 tile when the player crosses a grid boundary.
    /// Returns 1 (grass) for ~14% of tiles, 0 (rock) otherwise.
    /// </summary>
    private static byte HashTileGrid(long gridX, long gridY)
    {
        unchecked
        {
            var h = (int)(gridX * 374761393L + gridY * 668265263L);
            h = (h ^ (h >> 13)) * 1103515245;
            h ^= h >> 16;
            return (byte)((h & 0x7FFFFFFF) % 7 == 0 ? 1 : 0); // ~14% grass
        }
    }

    /// <summary>
    /// Handles a segment transition caused by the player's 3D sphere-surface position
    /// moving into a different segment cube.
    /// </summary>
    private void HandleSurfaceSegmentChange(SegmentAddress newSegment, SegmentAddress previousSegment)
    {
        if (Spatial is null) return;

        Spatial.ActivateSegment(newSegment);
        var segment = Spatial.GetOrCreateSegment(newSegment);

        if (segment.Content is SegmentContent newContent)
        {
            var collisionRadius = World.Player.CollisionRadius;
            Session.SwapActiveSegment(newContent);
            World = newContent.World;
            World.Player.CollisionRadius = collisionRadius;
        }

        // Set player position in the new segment
        var half = (float)(Session.Config.SegmentSizeTiles / 2);
        World.Player.Position = new SpatialCoordinate(
            newSegment,
            new LocalPosition(half, half, 0f));

        _activeMapLayer = 0;
        _playerLayer = 0;

        Spatial.NotifyEntitySegmentChanged(previousSegment, newSegment);
        Spatial.SuspendSegment(previousSegment);
        Spatial.PreloadNeighbours(newSegment);

        // Reapply surface projection to the new world's density map
        var sphere = FindSphereShape();
        if (sphere is not null)
            ApplySurfaceProjection(sphere);

        DebugLog.Log($"[SURFACE] Segment change: {previousSegment} ? {newSegment}");
    }

    private void EnsureZSliceInitialized()
    {
        if (!double.IsNaN(_zSliceZ) || Spatial is null)
            return;

        _zSliceZ = World.Player.Position.Segment.SegZ + 0.5;
    }

    private void UpdateActiveLayerMap()
    {
        var map = World.Map;
        var x = (int)MathF.Floor(World.Player.X);
        var y = (int)MathF.Floor(World.Player.Y);
        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height)
            return;

        if (_playerLayer == _activeMapLayer)
            return;

        SetActiveLayer(_playerLayer);
        EnsurePlayerTileWalkable(x, y, _playerLayer);
    }

    private void SetActiveLayer(int layer)
    {
        Session.ApplyLayerToPrimaryMap(layer);
        _activeMapLayer = layer;
        World.RebuildDistanceField();
        DebugLog.Log($"[LAYER] Active collision layer set to {layer}");
    }

    private void EnsurePlayerTileWalkable(int x, int y, int layerDepth)
    {
        if (!TryGetOrCreateLayerTile(x, y, layerDepth, out var tile))
            return;

        if (tile.IsWalkable)
            return;

        tile.TileType = TileType.Floor;
        tile.ObjectType = "BrokenRock";
        tile.IsWalkable = true;
        tile.Durability = 0f;
        tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);

        Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);

        var currentLevelMap = Session.LevelMaps[layerDepth];
        var currentTileMap = Session.LevelTileMaps[layerDepth];
        if (currentLevelMap is not null && currentTileMap is not null)
        {
            currentTileMap.Tiles[y][x] = TileType.Floor;
            currentLevelMap.At(x, y) = -1f;
        }

        World.RebuildDistanceField();
    }

    public bool TryAttack(float damage)
    {
        if (!IsPlaying || damage <= 0)
            return false;

        var (tx, ty) = GetFacingTile();
        return TryAttackAt(tx, ty, damage);
    }

    public bool TryAttackAt(int tx, int ty, float damage)
    {
        if (!IsPlaying || damage <= 0)
            return false;

        var currentLayerDepth = _playerLayer;
        if (!TryGetOrCreateLayerTile(tx, ty, currentLayerDepth, out var tile))
            return false;

        if (!tile.IsDestructible)
            return false;

        // Floor tiles can only be destroyed if adjacent to the player
        if (tile.ObjectType == "Floor")
        {
            var playerX = (int)MathF.Floor(World.Player.X);
            var playerY = (int)MathF.Floor(World.Player.Y);

            // Check if tile is adjacent (within 1 tile in any direction, including diagonals)
            var distX = MathF.Abs(tx - playerX);
            var distY = MathF.Abs(ty - playerY);

            if (distX > 1 || distY > 1)
            {
                DebugLog.Log($"Floor tile at ({tx},{ty}) too far from player at ({playerX},{playerY})", DebugLogSeverity.Warning);
                return false; // Too far away
            }
        }

        tile.Durability -= damage;
        DebugLog.Log($"Tile hit at ({tx},{ty}) layer {currentLayerDepth} type {tile.ObjectType} durability {tile.Durability}/{tile.MaxDurability}");

        var currentLevelMap = Session.LevelMaps[currentLayerDepth];
        var currentTileMap = Session.LevelTileMaps[currentLayerDepth];

        // Guard against out-of-bounds access when attacking tiles in adjacent segments
        // (tx/ty may be negative or beyond the current segment's map dimensions).
        var exposedRows = Session.ExposedLayerDepth;
        if (ty < 0 || ty >= exposedRows.Length || tx < 0 || tx >= exposedRows[ty].Length)
            return false;
        var exposedDepth = exposedRows[ty][tx];

        if (tile.Durability <= 0)
        {
            if (tile.ObjectType == "Wall" && Session.IsMapLayer(currentLayerDepth))
            {
                tile.TileType = TileType.Floor;
                tile.ObjectType = "BrokenRock";
                tile.IsWalkable = true;
                tile.Durability = 0f;
                tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);

                if (currentLayerDepth == _activeMapLayer)
                    Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
                if (currentLevelMap is not null && currentTileMap is not null)
                {
                    currentTileMap.Tiles[ty][tx] = TileType.Floor;
                    currentLevelMap.At(tx, ty) = -1f;
                }

                if (currentLayerDepth == _activeMapLayer)
                    World.RebuildDistanceField();
                DebugLog.Log($"[LAYER] Rock broken at ({tx},{ty}) layer {currentLayerDepth}");
                return true;
            }

            // If we're already on the bottom layer, convert this tile to a floor so the bottom texture shows.
            if (currentLayerDepth >= Session.TotalLayers - 1)
            {
                tile.TileType = TileType.Floor;
                tile.ObjectType = "Floor";
                tile.IsWalkable = true;
                tile.Durability = 0f;
                tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);

                if (currentLayerDepth == _activeMapLayer)
                    Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
                if (currentLevelMap is not null && currentTileMap is not null)
                {
                    currentTileMap.Tiles[ty][tx] = TileType.Floor;
                    currentLevelMap.At(tx, ty) = -1f;
                }

                if (currentLayerDepth == _activeMapLayer)
                    World.RebuildDistanceField();
                DebugLog.Log($"[LAYER EXPOSURE] Bottom layer floor revealed at ({tx},{ty}) using texture {Session.GetLayerTileVariantName(currentLayerDepth)}");
                return true;
            }

            if (currentLayerDepth != exposedDepth)
            {
                tile.TileType = TileType.Floor;
                tile.ObjectType = "Floor";
                tile.IsWalkable = true;
                tile.Durability = 0f;
                tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);

                if (currentLayerDepth == _activeMapLayer)
                    Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
                if (currentLevelMap is not null && currentTileMap is not null)
                {
                    currentTileMap.Tiles[ty][tx] = TileType.Floor;
                    currentLevelMap.At(tx, ty) = -1f;
                }

                if (currentLayerDepth == _activeMapLayer)
                    World.RebuildDistanceField();
                return true;
            }

            // Remove tile and expose next layer
            if (currentLayerDepth == _activeMapLayer)
                Session.TileLayer.RemoveTile(tx, ty, currentLayerDepth, Session.TileMap, Session.Map);
            if (currentLevelMap is not null && currentTileMap is not null)
            {
                currentTileMap.Tiles[ty][tx] = TileType.Floor;
                currentLevelMap.At(tx, ty) = -1f;
            }
            if (currentLayerDepth == _activeMapLayer)
                World.RebuildDistanceField();

            // Try to load next layer if available
            TryExposeNextLayer(tx, ty);
        }
        else
        {
            if (currentLayerDepth == _activeMapLayer)
                Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
            if (currentLevelMap is not null && currentTileMap is not null)
            {
                currentTileMap.Tiles[ty][tx] = tile.TileType;
                currentLevelMap.At(tx, ty) = tile.TileType == TileType.Floor ? -1f : 1f;
            }
        }

        return true;
    }

    private bool TryGetOrCreateLayerTile(int x, int y, int layerDepth, out Tile tile)
    {
        if (Session.TileLayer.TryGetTile(x, y, layerDepth, out tile))
            return true;

        if (!Session.GeneratedLayers[layerDepth])
            Session.GenerateLayer(layerDepth);

        var map = Session.LevelMaps[layerDepth];
        var tileMap = Session.LevelTileMaps[layerDepth];
        if (map is null || tileMap is null)
        {
            tile = null!;
            return false;
        }

        var isWall = map.Sample(x, y) > 0f;
        const float defaultWallDurability = 100f;
        const float defaultFloorDurability = 50f;
        var tileVariant = Session.GetLayerTileVariant(layerDepth);

        tile = new Tile
        {
            GridX = x,
            GridY = y,
            LayerDepth = layerDepth,
            TileVariant = tileVariant,
            TileType = isWall ? TileType.Wall : TileType.Floor,
            IsWalkable = !isWall,
            IsDestructible = true,
            Durability = isWall ? defaultWallDurability : defaultFloorDurability,
            MaxDurability = isWall ? defaultWallDurability : defaultFloorDurability,
            ObjectType = isWall ? "Wall" : "Floor"
        };

        if (layerDepth == _activeMapLayer)
            Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
        Session.TileLayer.ApplyTile(tile, tileMap, map);
        return true;
    }

    /// <summary>
    /// When a tile is destroyed, decrement the exposed layer and instantiate the next layer's tile if it exists.
    /// </summary>
    private void TryExposeNextLayer(int x, int y)
    {
        var currentLayerDepth = Session.ExposedLayerDepth[y][x];
        var nextLayerDepth = currentLayerDepth + 1;

        // No more layers below
        if (nextLayerDepth >= Session.TotalLayers)
        {
            var currentVariantName = Session.GetLayerTileVariantName(currentLayerDepth);
            DebugLog.Log($"[LAYER EXPOSURE] Reached bottom! No more layers below layer {currentLayerDepth}. Total layers: {Session.TotalLayers}. Texture: {currentVariantName}");
            return;
        }

        DebugLog.Log($"[LAYER EXPOSURE] Starting exposure at ({x},{y})");
        DebugLog.Log($"[LAYER EXPOSURE] Current exposed layer: {currentLayerDepth}, Next layer: {nextLayerDepth}, TotalLayers: {Session.TotalLayers}");

        // Generate the next layer if not yet generated (lazy loading)
        if (!Session.GeneratedLayers[nextLayerDepth])
        {
            DebugLog.Log($"[LAYER EXPOSURE] Next layer not generated yet, generating...");
            Session.GenerateLayer(nextLayerDepth);
        }
        else
        {
            DebugLog.Log($"[LAYER EXPOSURE] Next layer already generated");
        }

        var isBottomLayer = nextLayerDepth >= (Session.TotalLayers - 1);
        DebugLog.Log($"[LAYER EXPOSURE] Is bottom layer after exposure: {isBottomLayer}");

        // Decrement exposed layer
        var oldExposed = Session.ExposedLayerDepth[y][x];
        Session.ExposedLayerDepth[y][x] = nextLayerDepth;
        DebugLog.Log($"[LAYER EXPOSURE] Updated ExposedLayerDepth[{y}][{x}] from {oldExposed} to {nextLayerDepth}");

        // Instantiate tile from next layer
        var nextLevelMap = Session.LevelMaps[nextLayerDepth];
        var nextTileMap = Session.LevelTileMaps[nextLayerDepth];
        var updateActive = nextLayerDepth == _activeMapLayer;

        DebugLog.Log($"[LAYER EXPOSURE] Looking at maps for layer {nextLayerDepth}");

        var isMapLayer = Session.IsMapLayer(nextLayerDepth);
        var isWall = isMapLayer && nextLevelMap.Sample(x, y) > 0f;
        nextTileMap.Tiles[y][x] = isWall ? TileType.Wall : TileType.Floor;

        DebugLog.Log($"[LAYER EXPOSURE] Tile type at ({x},{y}) in layer {nextLayerDepth}: {(isWall ? "WALL" : "FLOOR")}");

        const float defaultWallDurability = 100f;
        const float defaultFloorDurability = 50f;

        // Use the layer's consistent tile variant
        int tileVariant = Session.GetLayerTileVariant(nextLayerDepth);
        var tileVariantName = Session.GetLayerTileVariantName(nextLayerDepth);
        DebugLog.Log($"[LAYER EXPOSURE] Assigned variant {tileVariant} ({tileVariantName}) to layer {nextLayerDepth}");

        var tile = new Tile
        {
            GridX = x,
            GridY = y,
            LayerDepth = nextLayerDepth,
            TileVariant = tileVariant,
            TileType = isWall ? TileType.Wall : TileType.Floor,
            IsWalkable = !isWall,
            IsDestructible = true,
            Durability = isWall ? defaultWallDurability : defaultFloorDurability,
            MaxDurability = isWall ? defaultWallDurability : defaultFloorDurability,
            ObjectType = isWall ? "Wall" : "Floor"
        };

        if (updateActive)
            Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
        Session.TileLayer.ApplyTile(tile, nextTileMap, nextLevelMap);
        DebugLog.Log($"[LAYER EXPOSURE] Created {(isWall ? "WALL" : "FLOOR")} tile at ({x},{y}) layer {nextLayerDepth}");

        DebugLog.Log("[LAYER EXPOSURE] Rebuilding distance field");
        if (updateActive)
            World.RebuildDistanceField();
        DebugLog.Log($"[LAYER EXPOSURE] Completed layer exposure at ({x},{y})");
    }

    public (int X, int Y) GetFacingTile()
    {
        var x = (int)MathF.Floor(World.Player.X);
        var y = (int)MathF.Floor(World.Player.Y);

        // FacingAngle: 0 = up (-Y), clockwise
        var dx = MathF.Sin(FacingAngle);
        var dy = -MathF.Cos(FacingAngle);

        return (x + (int)MathF.Round(dx), y + (int)MathF.Round(dy));
    }

    private void UpdateFacing(InputState input, float deltaSeconds)
    {
        if (input.TurnLeft)
            FacingAngle -= TurnSpeed * deltaSeconds;
        else if (input.TurnRight)
            FacingAngle += TurnSpeed * deltaSeconds;

        // Keep angle in [0, 2?)
        FacingAngle = ((FacingAngle % (MathF.PI * 2f)) + (MathF.PI * 2f)) % (MathF.PI * 2f);
    }

    /// <summary>
    /// Drains stamina based on movement. Walking drains at WalkStaminaDrain/s,
    /// sprinting at RunStaminaDrain/s. Encumbrance increases drain proportionally.
    /// Sets IsExhausted when stamina reaches 0.
    /// </summary>
    private void DrainStaminaForMovement(float deltaSeconds, float speedMultiplier)
    {
        var character = _characterService?.GetCurrentCharacter();
        if (character is null) return;

        var drainRate = speedMultiplier >= RunSpeedMultiplier ? RunStaminaDrain : WalkStaminaDrain;

        // Encumbrance multiplier: 1.0 at 0% load, scaling up with load ratio.
        // Running is more affected (quadratic) than walking (linear).
        var encumbranceRatio = character.MaxCarryMass > 0
            ? character.CurrentCarryMass / character.MaxCarryMass
            : 0.0;
        double encumbranceMultiplier;
        if (speedMultiplier >= RunSpeedMultiplier)
            encumbranceMultiplier = 1.0 + (encumbranceRatio * encumbranceRatio * 3.0); // running: up to 4 at full load
        else
            encumbranceMultiplier = 1.0 + encumbranceRatio; // walking: up to 2 at full load

        var drain = drainRate * deltaSeconds * encumbranceMultiplier;
        character.StaminaCurrent = Math.Max(0.0, character.StaminaCurrent - drain);
        IsExhausted = character.StaminaCurrent <= 0.0;
    }

    /// <summary>
    /// Drains stamina for mining/digging actions. Encumbrance makes mining harder
    /// but less drastically than running.
    /// </summary>
    public void DrainStaminaForMining(float deltaSeconds)
    {
        var character = _characterService?.GetCurrentCharacter();
        if (character is null) return;

        const float MiningStaminaDrain = 3f; // base drain per second while mining
        var encumbranceRatio = character.MaxCarryMass > 0
            ? character.CurrentCarryMass / character.MaxCarryMass
            : 0.0;
        var encumbranceMultiplier = 1.0 + (encumbranceRatio * 0.5); // up to 1.5 at full load

        var drain = MiningStaminaDrain * deltaSeconds * encumbranceMultiplier;
        character.StaminaCurrent = Math.Max(0.0, character.StaminaCurrent - drain);
        IsExhausted = character.StaminaCurrent <= 0.0;
    }

    /// <summary>
    /// Regenerates stamina when idle. Clears exhaustion when stamina rises above 0.
    /// Encumbrance reduces regen rate.
    /// </summary>
    private void RegenStamina(float deltaSeconds)
    {
        var character = _characterService?.GetCurrentCharacter();
        if (character is null) return;

        var encumbranceRatio = character.MaxCarryMass > 0
            ? character.CurrentCarryMass / character.MaxCarryMass
            : 0.0;
        // Regen slows with encumbrance: down to 50% at full load
        var regenMultiplier = Math.Max(0.5, 1.0 - (encumbranceRatio * 0.5));

        var regen = Math.Max(0.0, character.StaminaRegenPerSecond) * deltaSeconds * regenMultiplier;
        character.StaminaCurrent = Math.Min(character.StaminaMax, character.StaminaCurrent + regen);
        if (character.StaminaCurrent > 0.0)
            IsExhausted = false;
    }

    /// <summary>
    /// Gets the player's Strength stat (for jump distance scaling).
    /// </summary>
    public double GetPlayerEffectiveStrength()=>_characterService?.GetCurrentCharacter() is { } actor
        ?actor.Strength*GetInjuryModifiers(actor).StrengthMultiplier:10.0;

    private double GetPlayerStrength()
    {
        var character = _characterService?.GetCurrentCharacter();
        return character?.Strength??10.0;
    }

    /// <summary>
    /// Gets the player's blood-loss speed multiplier (1.0 = full blood, 0.0 = dead).
    /// Linearly reduces movement speed proportional to blood loss (Phase 6.5).
    /// Returns 1.0 when the player has no body parts (direct HP mode).
    /// </summary>
    private float GetPlayerBloodSpeedMultiplier()
    {
        var character = _characterService?.GetCurrentCharacter();
        if (character is null || character.BodyParts.Count == 0)
            return 1f;
        return (float)character.BloodSpeedMultiplier;
    }

    /// <summary>
    /// Gets the speed multiplier from active injury effects (leg wounds etc.).
    /// Returns 1.0 when no injury service is wired or no character is present.
    /// </summary>
    private float GetPlayerInjurySpeedMultiplier()
    {
        if (_injuryEffectService is null || _injuryDefService is null) return 1f;
        var character = _characterService?.GetCurrentCharacter();
        if (character is null || character.BodyParts.Count == 0) return 1f;
        var speciesId = string.IsNullOrEmpty(character.SpeciesId) ? "generic" : character.SpeciesId;
        var def = _injuryDefService.GetDefinition(speciesId);
        var modifiers = _injuryEffectService.ComputeEffects(character, def);
        return (float)modifiers.SpeedMultiplier;
    }

    /// <summary>
    /// Gets the attack speed multiplier from active injury effects (arm/hand wounds etc.).
    /// Returns 1.0 when no injury service is wired or no character is present.
    /// </summary>
    public float GetPlayerInjuryAttackSpeedMultiplier()
    {
        if (_injuryEffectService is null || _injuryDefService is null) return 1f;
        var character = _characterService?.GetCurrentCharacter();
        if (character is null || character.BodyParts.Count == 0) return 1f;
        var speciesId = string.IsNullOrEmpty(character.SpeciesId) ? "generic" : character.SpeciesId;
        var def = _injuryDefService.GetDefinition(speciesId);
        var modifiers = _injuryEffectService.ComputeEffects(character, def);
        return (float)modifiers.AttackSpeedMultiplier;
    }
}
