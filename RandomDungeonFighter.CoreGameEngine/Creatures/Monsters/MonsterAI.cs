using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

/// <summary>
/// Per-tick AI brain for a single <see cref="MonsterInstance"/>.
/// Implements the full spec 2.14.2 state machine: Idle → Wander → Chase → Attack → Search → Return.
/// Handles vision, behavior transitions, pathfinding, movement, stamina, and attack decisions.
/// </summary>
public static class MonsterAI
{
    // ── Timing constants ────────────────────────────────────────────
    private const float RepathInterval = 0.5f;
    private const float WaypointReachedSq = 0.15f * 0.15f;
    private const float WanderInterval = 3f;

    /// <summary>Seconds the monster chases without seeing the player before entering Search (spec 2.16).</summary>
    private const float ChaseTimeout = 10f;

    /// <summary>Seconds the monster searches the area after losing the target (spec 2.16).</summary>
    private const float SearchDuration = 20f;

    /// <summary>Stamina drain per second while moving (same rate as player walking).</summary>
    private const float MovementStaminaDrain = 6f;

    /// <summary>Stamina cost per attack swing.</summary>
    private const float AttackStaminaCost = 10f;

    /// <summary>Distance in tiles the monster tries to retreat during CombatRecovery.</summary>
    private const float CombatRetreatDistance = 5f;

    /// <summary>Knockback distance in tiles applied to the target when a hit lands.</summary>
    public const float KnockbackDistance = 0.3f;

    /// <summary>Turn speed in radians per second for smooth facing interpolation.</summary>
    private const float TurnSpeedRadiansPerSec = 8f;

    /// <summary>
    /// Runs the expensive AI decision loop for one monster: vision, state-machine transitions,
    /// and pathfinding. Call at a throttled rate (e.g. 10 Hz) to avoid performance spikes.
    /// Movement and attack execution are handled by <see cref="UpdateMovement"/> every frame.
    /// </summary>
    public static void UpdateDecisions(
        MonsterInstance monster,
        float playerX, float playerY, int playerDepthLevel,
        float deltaTime,
        VoxelGeometryState geometry, long absZ,
        ref float repathTimer, ref float wanderTimer,
        Random rng,
        IReadOnlyList<MonsterInstance>? allMonsters = null,
        Func<int, int, bool>? isCorpseBlocking = null,
        DoorManager? doors = null,
        float injuryAwarenessMultiplier = 1f)
    {
        if (monster.State != MonsterState.Alive)
            return;

        // ── 1. Simulation tier gate ─────────────────────────────────
        if (monster.Tier == SimulationTier.Dormant)
            return;

        var effectiveVisionRange = (float)(monster.VisionRange * injuryAwarenessMultiplier);

        // ── 3. Perception update ────────────────────────────────────
        var canSeePlayer = false;
        if (monster.DepthLevel == playerDepthLevel)
        {
            canSeePlayer = MonsterAIDecisionPolicy.CanSee(monster, playerX, playerY, effectiveVisionRange, monster.VisionArcDegrees,
                geometry, absZ, isCorpseBlocking, doors);
        }

        // ── 4. State transition and decision making ─────────────────

        // Build door-blocking callbacks for pathfinding (spec 8.1-8.4):
        // Chase/Search: closed unlocked doors are walkable; locked doors are blocked.
        // All other states: all closed doors are blocked.
        Func<int, int, bool>? doorBlockedForChase = doors is null ? isCorpseBlocking : (tx, ty) =>
        {
            var d = doors.GetDoorAt(tx, ty, absZ);
            if (d is null) return isCorpseBlocking?.Invoke(tx, ty) ?? false;
            if (d.IsLocked) return true; // locked doors always block pathfinding
            if (d.State == DoorState.Destroyed) return isCorpseBlocking?.Invoke(tx, ty) ?? false;
            return isCorpseBlocking?.Invoke(tx, ty) ?? false; // unlocked closed doors are walkable
        };
        Func<int, int, bool>? doorBlockedForOther = doors is null ? isCorpseBlocking : (tx, ty) =>
        {
            var d = doors.GetDoorAt(tx, ty, absZ);
            if (d is null) return isCorpseBlocking?.Invoke(tx, ty) ?? false;
            if (d.State != DoorState.Destroyed && doors.IsDoorBlockingMovement(tx, ty, absZ))
                return true;
            return isCorpseBlocking?.Invoke(tx, ty) ?? false;
        };

        switch (monster.Behavior)
        {
            case AiBehavior.Idle:
                // Reactive combat: attacked while idle → face attacker and engage
                if (monster.WasRecentlyHit)
                {
                    monster.WasRecentlyHit = false;
                    MonsterAIDecisionPolicy.FaceToward(monster, playerX, playerY);
                    if (MonsterAIDecisionPolicy.CanSee(monster, playerX, playerY, effectiveVisionRange, monster.VisionArcDegrees,
                            geometry, absZ, isCorpseBlocking, doors))
                        TransitionToChase(monster, playerX, playerY, ref repathTimer);
                    else
                    {
                        monster.Behavior = AiBehavior.Search;
                        monster.LastKnownTargetPos = (playerX, playerY);
                        monster.StateTimer = SearchDuration;
                        repathTimer = 0;
                    }
                }
                else if (canSeePlayer)
                {
                    TransitionToChase(monster, playerX, playerY, ref repathTimer);
                }
                else
                {
                    // Enhanced idle: count down, then pick a random sub-behavior
                    wanderTimer -= deltaTime;
                    if (wanderTimer <= 0)
                    {
                        var roll = rng.NextDouble();
                        if (roll < 0.40)
                        {
                            // Turn in place: rotate facing by a random arc (30-180 degrees)
                            var arcRad = MathF.PI / 6f + (float)(rng.NextDouble() * MathF.PI * 5f / 6f);
                            if (rng.NextDouble() < 0.5) arcRad = -arcRad;
                            monster.FacingAngle += arcRad;
                            wanderTimer = 1.0f + (float)(rng.NextDouble() * 2.0);
                        }
                        else if (roll < 0.70)
                        {
                            // Walk to a nearby tile
                            monster.Behavior = AiBehavior.Wander;
                            wanderTimer = 0.5f + (float)(rng.NextDouble() * 1.5);
                        }
                        else
                        {
                            // Extended pause: stand still a bit longer
                            wanderTimer = 2.0f + (float)(rng.NextDouble() * 2.0);
                        }
                    }
                }
                break;

            case AiBehavior.Wander:
                // Reactive combat: attacked while wandering → face attacker and engage
                if (monster.WasRecentlyHit)
                {
                    monster.WasRecentlyHit = false;
                    monster.CurrentPath = null;
                    MonsterAIDecisionPolicy.FaceToward(monster, playerX, playerY);
                    if (MonsterAIDecisionPolicy.CanSee(monster, playerX, playerY, effectiveVisionRange, monster.VisionArcDegrees,
                            geometry, absZ, isCorpseBlocking, doors))
                        TransitionToChase(monster, playerX, playerY, ref repathTimer);
                    else
                    {
                        monster.Behavior = AiBehavior.Search;
                        monster.LastKnownTargetPos = (playerX, playerY);
                        monster.StateTimer = SearchDuration;
                        repathTimer = 0;
                    }
                }
                else if (canSeePlayer)
                {
                    TransitionToChase(monster, playerX, playerY, ref repathTimer);
                }
                else
                {
                    // Room-bound or corridor wandering
                    wanderTimer -= deltaTime;
                    if (wanderTimer <= 0)
                    {
                        wanderTimer = WanderInterval + (float)(rng.NextDouble() * 2.0);
                        TryRoomBoundWander(monster, geometry, absZ, rng, isCorpseBlocking, doors);
                    }

                    // If path is done, briefly idle then try another wander
                    if (monster.CurrentPath is null ||
                        monster.PathIndex >= monster.CurrentPath.Length)
                    {
                        monster.Behavior = AiBehavior.Idle;
                        wanderTimer = 0.5f + (float)(rng.NextDouble() * 1.5);
                    }
                }
                break;

            case AiBehavior.Investigate:
                // Future-facing state — behaves like Search for now
                if (canSeePlayer)
                {
                    TransitionToChase(monster, playerX, playerY, ref repathTimer);
                }
                else
                {
                    monster.StateTimer -= deltaTime;
                    if (monster.StateTimer <= 0)
                    {
                        TransitionToReturn(monster, ref repathTimer);
                    }
                }
                break;

            case AiBehavior.Chase:
                if (canSeePlayer)
                {
                    monster.LastKnownTargetPos = (playerX, playerY);
                    monster.StateTimer = ChaseTimeout; // Reset chase timer while we can see

                    // Check if in attack range — transition to Attack
                    if (MonsterAIDecisionPolicy.IsWithinAttackRange(monster.X, monster.Y, playerX, playerY, monster.AttackRange))
                    {
                        monster.Behavior = AiBehavior.Attack;
                        // Stop moving when entering combat — prevents jitter from
                        // path-following + collision pushing back and forth.
                        monster.CurrentPath = null;
                    }
                }
                else
                {
                    // Chase timeout — spec: 10 seconds without seeing player
                    monster.StateTimer -= deltaTime;
                    if (monster.StateTimer <= 0)
                    {
                        // Transition to Search
                        monster.Behavior = AiBehavior.Search;
                        monster.StateTimer = SearchDuration;
                        repathTimer = 0;
                    }
                }

                // Stamina low — retreat to recover
                if (MonsterAIDecisionPolicy.ShouldRetreatForStamina(monster.StaminaCurrent, monster.StaminaMax))
                {
                    monster.Behavior = AiBehavior.CombatRecovery;
                    monster.CurrentPath = null;
                }
                break;

            case AiBehavior.Attack:
                if (!canSeePlayer)
                {
                    // Lost sight while attacking — chase
                    monster.Behavior = AiBehavior.Chase;
                    monster.StateTimer = ChaseTimeout;
                    repathTimer = 0;
                }
                else
                {
                    monster.LastKnownTargetPos = (playerX, playerY);

                    // Move back to Chase if player moved out of range
                    if (!MonsterAIDecisionPolicy.IsWithinAttackRange(monster.X, monster.Y, playerX, playerY, monster.AttackRange))
                    {
                        monster.Behavior = AiBehavior.Chase;
                        monster.StateTimer = ChaseTimeout;
                        repathTimer = 0;
                    }

                    // Stamina low — retreat to recover
                    if (MonsterAIDecisionPolicy.ShouldRetreatForStamina(monster.StaminaCurrent, monster.StaminaMax))
                    {
                        monster.Behavior = AiBehavior.CombatRecovery;
                        monster.CurrentPath = null;
                    }
                }
                break;

            case AiBehavior.CombatRecovery:
                // Incoming damage interrupts recovery — re-engage immediately
                if (monster.WasRecentlyHit)
                {
                    monster.WasRecentlyHit = false;
                    if (canSeePlayer)
                        TransitionToChase(monster, playerX, playerY, ref repathTimer);
                    else
                    {
                        monster.Behavior = AiBehavior.Search;
                        monster.StateTimer = SearchDuration;
                        repathTimer = 0;
                    }
                }
                // Stamina recovered enough to re-engage?
                else if (MonsterAIDecisionPolicy.HasRecoveredStamina(monster.StaminaCurrent, monster.StaminaMax))
                {
                    if (canSeePlayer)
                        TransitionToChase(monster, playerX, playerY, ref repathTimer);
                    else
                    {
                        monster.Behavior = AiBehavior.Search;
                        monster.StateTimer = SearchDuration;
                        repathTimer = 0;
                    }
                }
                else if (canSeePlayer)
                {
                    monster.LastKnownTargetPos = (playerX, playerY);
                }
                break;

            case AiBehavior.Search:
                if (canSeePlayer)
                {
                    // Re-acquired target
                    if (MonsterAIDecisionPolicy.HasRecoveredStamina(monster.StaminaCurrent, monster.StaminaMax))
                    {
                        TransitionToChase(monster, playerX, playerY, ref repathTimer);
                    }
                    else
                    {
                        // Still recovering stamina — update last known but keep searching
                        monster.LastKnownTargetPos = (playerX, playerY);
                    }
                }
                else
                {
                    monster.StateTimer -= deltaTime;
                    if (monster.StateTimer <= 0)
                    {
                        TransitionToReturn(monster, ref repathTimer);
                    }
                    else
                    {
                        // Wander in the search area
                        wanderTimer -= deltaTime;
                        if (wanderTimer <= 0)
                        {
                            wanderTimer = WanderInterval * 0.5f;
                            if (monster.LastKnownTargetPos is { } lk)
                            {
                                // Search near last known position
                                var searchX = (int)MathF.Round(lk.X) + rng.Next(-3, 4);
                                var searchY = (int)MathF.Round(lk.Y) + rng.Next(-3, 4);
                                if (geometry.IsDug(searchX, searchY, absZ))
                                {
                                    var path = AStarPathfinder.FindPath(
                                            geometry,
                                            (int)MathF.Round(monster.X), (int)MathF.Round(monster.Y),
                                            searchX, searchY, absZ,
                                            excludeStairsAndShafts: true,
                                            isExtraBlocked: doorBlockedForChase);
                                    monster.CurrentPath = path;
                                    monster.PathIndex = (path is not null && path.Length > 1) ? 1 : 0;
                                }
                            }
                        }
                    }
                }
                break;

            case AiBehavior.Return:
                if (canSeePlayer)
                {
                    TransitionToChase(monster, playerX, playerY, ref repathTimer);
                }
                else
                {
                    // Check if we've reached origin
                    var rdx = monster.OriginRoomCenterX - monster.X;
                    var rdy = monster.OriginRoomCenterY - monster.Y;
                    if (rdx * rdx + rdy * rdy < 4f) // Within 2 tiles of origin
                    {
                        monster.Behavior = AiBehavior.Idle;
                        monster.CurrentPath = null;
                        wanderTimer = WanderInterval;
                    }
                }
                break;

            case AiBehavior.Dead:
                return;
        }

        // ── 5-6. Navigation target selection + Pathfinding ──────────
        // Only repath in Chase state. In Attack state the monster stands still
        // and faces the player — constant re-pathing caused jitter when many
        // monsters crowded around the player.

        if (monster.Behavior == AiBehavior.Chase)
        {
            repathTimer -= deltaTime;
            if (repathTimer <= 0 && monster.LastKnownTargetPos is { } target)
            {
                repathTimer = RepathInterval;
                var path = AStarPathfinder.FindPath(
                    geometry,
                    (int)MathF.Round(monster.X), (int)MathF.Round(monster.Y),
                    (int)MathF.Round(target.X), (int)MathF.Round(target.Y),
                    absZ,
                    excludeStairsAndShafts: true,
                    isExtraBlocked: doorBlockedForChase);
                monster.CurrentPath = path;
                monster.PathIndex = (path is not null && path.Length > 1) ? 1 : 0;
            }
        }
        else if (monster.Behavior == AiBehavior.CombatRecovery &&
                 (monster.CurrentPath is null || monster.PathIndex >= (monster.CurrentPath?.Length ?? 0)))
        {
            // Retreat away from the player
            var retreatTargetX = playerX;
            var retreatTargetY = playerY;
            if (monster.LastKnownTargetPos is { } lkp)
            {
                retreatTargetX = lkp.X;
                retreatTargetY = lkp.Y;
            }

            var rdx = monster.X - retreatTargetX;
            var rdy = monster.Y - retreatTargetY;
            var rdist = MathF.Sqrt(rdx * rdx + rdy * rdy);

            if (rdist > 0.1f)
            {
                var retreatX = (int)MathF.Round(monster.X + rdx / rdist * CombatRetreatDistance);
                var retreatY = (int)MathF.Round(monster.Y + rdy / rdist * CombatRetreatDistance);

                if (geometry.IsDug(retreatX, retreatY, absZ) &&
                    !geometry.IsStairs(retreatX, retreatY, absZ) &&
                    !geometry.IsShaft(retreatX, retreatY, absZ))
                {
                    var path = AStarPathfinder.FindPath(
                        geometry,
                        (int)MathF.Round(monster.X), (int)MathF.Round(monster.Y),
                        retreatX, retreatY, absZ,
                        excludeStairsAndShafts: true,
                        isExtraBlocked: doorBlockedForOther);
                    monster.CurrentPath = path;
                    monster.PathIndex = (path is not null && path.Length > 1) ? 1 : 0;
                }
            }
        }
        else if (monster.Behavior == AiBehavior.Return && monster.CurrentPath is null)
        {
            var path = AStarPathfinder.FindPath(
                geometry,
                (int)MathF.Round(monster.X), (int)MathF.Round(monster.Y),
                (int)MathF.Round(monster.OriginRoomCenterX),
                (int)MathF.Round(monster.OriginRoomCenterY),
                absZ,
                excludeStairsAndShafts: true,
                isExtraBlocked: doorBlockedForOther);
            monster.CurrentPath = path;
            monster.PathIndex = (path is not null && path.Length > 1) ? 1 : 0;
        }

        // Movement, attack-range check and attack execution run in UpdateMovement every frame.
    }

    /// <summary>
    /// Runs per-frame monster updates: timer/regen ticks, path-following movement, and attack
    /// execution. Call every frame for smooth motion. Decision-making (vision, state machine,
    /// pathfinding) is handled by <see cref="UpdateDecisions"/> at a lower rate.
    /// </summary>
    /// <returns>True if the monster is ready to attack the player this frame.</returns>
    public static bool UpdateMovement(
        MonsterInstance monster,
        float playerX, float playerY, int playerDepthLevel,
        float deltaTime,
        IReadOnlyList<MonsterInstance>? allMonsters = null,
        DoorManager? doors = null,
        long absZ = 0,
        CelestialBodyState? digState = null,
        float injuryMoveSpeedMultiplier = 1f,
        bool injuryCannotWalk = false,
        float injuryAttackSpeedMultiplier = 1f,
        float meleeReachTiles = 2f,
        VoxelGeometryState? meleeLosGeometry = null,
        IReadOnlyList<PartRelativeObb>? weaponObbs = null,
        Func<int, int, bool>? weaponTileCheck = null)
    {
        if (monster.State != MonsterState.Alive)
            return false;

        if (monster.Tier == SimulationTier.Dormant)
            return false;

        // ── 2. Refresh timers and cooldowns ─────────────────────────
        if (monster.AttackCooldownRemaining > 0)
            monster.AttackCooldownRemaining -= deltaTime;

        // Health regen
        if (monster.HealthRegenPerSecond > 0 && monster.Health < monster.MaxHealth)
        {
            monster.Health = Math.Min(monster.MaxHealth,
                monster.Health + monster.HealthRegenPerSecond * deltaTime);
        }

        // Stamina regen (when not in Attack state)
        if (monster.Behavior != AiBehavior.Attack && monster.StaminaCurrent < monster.StaminaMax)
        {
            monster.StaminaCurrent = Math.Min(monster.StaminaMax,
                monster.StaminaCurrent + monster.StaminaRegenPerSecond * deltaTime);
        }

        // ── 7. Movement steering and locomotion ─────────────────────
        var isMoving = false;

        // Door interaction (spec 4.1-4.4): Chase/Search monsters open or attack doors in their path.
        var isAlertState = monster.Behavior == AiBehavior.Chase || monster.Behavior == AiBehavior.Search;
        if (isAlertState && doors is not null && monster.CurrentPath is { } checkPath && monster.PathIndex < checkPath.Length)
        {
            var nextWp = checkPath[monster.PathIndex];
            var doorAtWp = doors.GetDoorAt(nextWp.X, nextWp.Y, absZ);
            if (doorAtWp is not null && doorAtWp.State != DoorState.Destroyed)
            {
                if (!doorAtWp.IsLocked && doors.IsDoorBlockingMovement(nextWp.X, nextWp.Y, absZ))
                {
                    // Open unlocked door instantly and continue pathing
                    doors.OpenDoor(doorAtWp.DoorId);
                }
                else if (doorAtWp.IsLocked && monster.AttackCooldownRemaining <= 0 &&
                         monster.StaminaCurrent >= AttackStaminaCost)
                {
                    // Attack the locked door (spec 4.2)
                    // W11: Use Strength as door damage proxy instead of deprecated BaseDamage.
                    // Door destruction remains independent of the weapon combat pipeline.
                    var dmg = Math.Max(monster.Strength, 1.0) * monster.BloodStrengthMultiplier;
                    doorAtWp.ApplyDamage(dmg);
                    if (doorAtWp.State == DoorState.Destroyed)
                    {
                        doors.DestroyDoor(doorAtWp.DoorId, digState);
                    }
                    monster.AttackCooldownRemaining = (float)(monster.AttackCooldownDuration
                        / Math.Max(injuryAttackSpeedMultiplier, 0.1));
                    monster.StaminaCurrent = Math.Max(0.0, monster.StaminaCurrent - AttackStaminaCost);
                    // Face the door while attacking it
                    var faceDx = nextWp.X - monster.X;
                    var faceDy = nextWp.Y - monster.Y;
                    if (faceDx * faceDx + faceDy * faceDy > 0.01f)
                        monster.FacingAngle = MathF.Atan2(faceDx, -faceDy);
                    return false; // not attacking the player this frame
                }
            }
        }

        // In Attack state, stand still and face the player instead of following
        // a path. This prevents the jittering caused by path-following pushing
        // monsters into the player and collision resolution pushing them back.
        if (monster.Behavior == AiBehavior.Attack && monster.DepthLevel == playerDepthLevel)
        {
            var faceDx = playerX - monster.X;
            var faceDy = playerY - monster.Y;
            if (faceDx * faceDx + faceDy * faceDy > 0.01f)
            {
                var targetAngle = MathF.Atan2(faceDx, -faceDy);
                monster.FacingAngle = MonsterAIDecisionPolicy.LerpAngle(monster.FacingAngle, targetAngle,
                    TurnSpeedRadiansPerSec * 2f * deltaTime);
            }
        }
        else if (!injuryCannotWalk && monster.CurrentPath is { } activePath && monster.PathIndex < activePath.Length)
        {
            var wp = activePath[monster.PathIndex];
            var dx = wp.X - monster.X;
            var dy = wp.Y - monster.Y;
            var distSq = dx * dx + dy * dy;

            if (distSq < WaypointReachedSq)
            {
                monster.PathIndex++;
            }
            else
            {
                var targetAngle = MathF.Atan2(dx, -dy);
                monster.FacingAngle = MonsterAIDecisionPolicy.LerpAngle(monster.FacingAngle, targetAngle,
                    TurnSpeedRadiansPerSec * deltaTime);

                var speed = monster.SpeedTilesPerSecond * (float)monster.BloodSpeedMultiplier
                    * injuryMoveSpeedMultiplier * deltaTime;
                if (monster.Tier == SimulationTier.Reduced)
                    speed *= 0.5f;

                var dist = MathF.Sqrt(distSq);
                if (speed >= dist)
                {
                    monster.X = wp.X;
                    monster.Y = wp.Y;
                    monster.PathIndex++;
                }
                else
                {
                    ApplyMovementWithWeaponCheck(
                        monster, dx / dist * speed, dy / dist * speed,
                        weaponObbs, weaponTileCheck);
                }

                isMoving = true;
            }
        }
        else if (!injuryCannotWalk && monster.Behavior == AiBehavior.Chase && monster.DepthLevel == playerDepthLevel)
        {
            // Fallback: steer directly toward the last known target when the A* path
            // is null or already completed. This prevents monsters from freezing between
            // repath intervals (0.5s) or when collision pushback invalidates waypoints.
            var fallbackTarget = monster.LastKnownTargetPos ?? (playerX, playerY);
            var dx = fallbackTarget.X - monster.X;
            var dy = fallbackTarget.Y - monster.Y;
            var distSq = dx * dx + dy * dy;

            if (distSq > WaypointReachedSq)
            {
                var targetAngle = MathF.Atan2(dx, -dy);
                monster.FacingAngle = MonsterAIDecisionPolicy.LerpAngle(monster.FacingAngle, targetAngle,
                    TurnSpeedRadiansPerSec * deltaTime);

                var speed = monster.SpeedTilesPerSecond * (float)monster.BloodSpeedMultiplier
                    * injuryMoveSpeedMultiplier * deltaTime;
                if (monster.Tier == SimulationTier.Reduced)
                    speed *= 0.5f;

                var dist = MathF.Sqrt(distSq);
                if (speed >= dist)
                {
                    monster.X = fallbackTarget.X;
                    monster.Y = fallbackTarget.Y;
                }
                else
                {
                    ApplyMovementWithWeaponCheck(
                        monster, dx / dist * speed, dy / dist * speed,
                        weaponObbs, weaponTileCheck);
                }

                isMoving = true;
            }
        }

        // Stamina drain for movement
        if (isMoving)
        {
            monster.StaminaCurrent = Math.Max(0.0,
                monster.StaminaCurrent - MovementStaminaDrain * deltaTime);

            // Accumulate distance for footstep sound triggering
            var moveSpeed = monster.SpeedTilesPerSecond * (float)monster.BloodSpeedMultiplier
                * injuryMoveSpeedMultiplier * deltaTime;
            if (monster.Tier == SimulationTier.Reduced)
                moveSpeed *= 0.5f;
            monster.FootstepAccum += moveSpeed;
        }
        else
        {
            monster.FootstepAccum = 0f;
        }

        // ── 8-9. Combat range/facing check + Action execution ───────
        var wantsToAttack = false;
        if (monster.Behavior == AiBehavior.Attack && monster.DepthLevel == playerDepthLevel)
        {
            var aDx = playerX - monster.X;
            var aDy = playerY - monster.Y;
            var attackDistSq = aDx * aDx + aDy * aDy;

            var reach = MathF.Max(0.1f, meleeReachTiles);
            if (attackDistSq <= reach * reach &&
                monster.SwingTimer <= 0 &&
                monster.AttackCooldownRemaining <= 0 &&
                monster.StaminaCurrent >= AttackStaminaCost)
            {
                // Ally blocking check (spec 2.15.3)
                var blocked = false;
                if (allMonsters is not null)
                {
                    blocked = MonsterAIDecisionPolicy.IsAllyBlocking(monster, playerX, playerY, allMonsters);
                }

                // Door blocking check: closed doors block melee attacks (spec 7.1)
                if (!blocked && doors is not null)
                {
                    blocked = MonsterAIDecisionPolicy.IsDoorBlockingAttack(monster.X, monster.Y, playerX, playerY, doors, absZ);
                }

                // Terrain / door LOS (same semantics as player swings) when geometry is available
                if (!blocked && meleeLosGeometry is not null)
                {
                    blocked = MonsterAIDecisionPolicy.IsLosBlocked(monster.X, monster.Y, playerX, playerY, meleeLosGeometry, absZ,
                        isExtraBlocked: null, doors);
                }

                if (!blocked)
                {
                    var targetAngle = MathF.Atan2(aDx, -aDy);
                    monster.FacingAngle = MonsterAIDecisionPolicy.LerpAngle(monster.FacingAngle, targetAngle,
                        TurnSpeedRadiansPerSec * 2f * deltaTime);
                    monster.StaminaCurrent -= AttackStaminaCost;

                    // Cadence: species-configured delay between player-directed melee attempts.
                    // SwingTimer is only the short weapon animation; do not use it as the sole rate limit.
                    monster.AttackCooldownRemaining = (float)(monster.AttackCooldownDuration
                        / Math.Max(injuryAttackSpeedMultiplier, 0.1));

                    // Trigger the visual weapon swing animation (short local anim, scales with injury cadence)
                    monster.SwingDuration = 0.25f / MathF.Max(injuryAttackSpeedMultiplier, 0.1f);
                    monster.SwingTimer = monster.SwingDuration;

                    wantsToAttack = true;
                }
            }
        }

        return wantsToAttack;
    }

    // ── State transition helpers ─────────────────────────────────────

    private static void TransitionToChase(MonsterInstance monster, float playerX, float playerY, ref float repathTimer)
    {
        monster.Behavior = AiBehavior.Chase;
        monster.LastKnownTargetPos = (playerX, playerY);
        monster.StateTimer = ChaseTimeout;
        monster.EverActivated = true;
        repathTimer = 0;
    }

    private static void TransitionToReturn(MonsterInstance monster, ref float repathTimer)
    {
        if (monster.IsCorridorSpawn)
        {
            // Corridor monsters just go back to wandering (spec 2.16)
            monster.Behavior = AiBehavior.Wander;
        }
        else
        {
            monster.Behavior = AiBehavior.Return;
        }
        monster.CurrentPath = null;
        repathTimer = 0;
    }

    // ── Vision / LOS (forwards to <see cref="MonsterAIDecisionPolicy"/>) ──

    /// <inheritdoc cref="MonsterAIDecisionPolicy.CanSee"/>
    public static bool CanSee(MonsterInstance monster, float targetX, float targetY, float range, float arcDegrees,
        VoxelGeometryState geometry, long absZ,
        Func<int, int, bool>? isExtraBlocked = null,
        DoorManager? doors = null) =>
        MonsterAIDecisionPolicy.CanSee(monster, targetX, targetY, range, arcDegrees, geometry, absZ, isExtraBlocked, doors);

    /// <inheritdoc cref="MonsterAIDecisionPolicy.IsLosBlocked"/>
    public static bool IsLosBlocked(float fromX, float fromY, float toX, float toY,
        VoxelGeometryState geometry, long absZ,
        Func<int, int, bool>? isExtraBlocked = null,
        DoorManager? doors = null) =>
        MonsterAIDecisionPolicy.IsLosBlocked(fromX, fromY, toX, toY, geometry, absZ, isExtraBlocked, doors);

    /// <summary>
    /// Applies a movement step to a monster with optional weapon-wall OBB collision.
    /// When weapon OBBs and a tile-floor check are provided, each axis is tested
    /// independently so the monster slides along walls rather than hard-stopping
    /// (mirrors the player's <c>MoveWithWeaponSlide</c> behaviour).
    /// When no weapon data is available, movement is applied directly.
    /// </summary>
    private static void ApplyMovementWithWeaponCheck(
        MonsterInstance monster,
        float stepX,
        float stepY,
        IReadOnlyList<PartRelativeObb>? weaponObbs,
        Func<int, int, bool>? weaponTileCheck)
    {
        if (weaponObbs is null || weaponObbs.Count == 0 || weaponTileCheck is null)
        {
            monster.X += stepX;
            monster.Y += stepY;
            return;
        }

        var candX = monster.X + stepX;
        var candY = monster.Y + stepY;

        if (WeaponWorldObbBuilder.IsWeaponClear(candX, candY, weaponObbs, weaponTileCheck))
        {
            monster.X = candX;
            monster.Y = candY;
            return;
        }

        // Try X-only slide
        if (stepX != 0 && WeaponWorldObbBuilder.IsWeaponClear(
            monster.X + stepX, monster.Y, weaponObbs, weaponTileCheck))
        {
            monster.X += stepX;
            return;
        }

        // Try Y-only slide
        if (stepY != 0 && WeaponWorldObbBuilder.IsWeaponClear(
            monster.X, monster.Y + stepY, weaponObbs, weaponTileCheck))
        {
            monster.Y += stepY;
        }
    }

    // ── Room-bound wandering ────────────────────────────────────────

    /// <summary>
    /// Picks a random walkable tile within the monster's origin room radius and
    /// sets a path to it. Corridor monsters pick a nearby random direction.
    /// </summary>
    private static void TryRoomBoundWander(MonsterInstance monster, VoxelGeometryState geometry, long absZ, Random rng,
        Func<int, int, bool>? isCorpseBlocking = null,
        DoorManager? doors = null)
    {
        int targetX, targetY;

        if (monster.IsCorridorSpawn)
        {
            // Corridor wander: pick a random adjacent dug tile (with occasional turn-back)
            var cx = (int)MathF.Round(monster.X);
            var cy = (int)MathF.Round(monster.Y);
            Span<(int X, int Y)> candidates = stackalloc (int, int)[4];
            var count = 0;
            if (geometry.IsDug(cx + 1, cy, absZ) && !geometry.IsStairs(cx + 1, cy, absZ)) candidates[count++] = (cx + 1, cy);
            if (geometry.IsDug(cx - 1, cy, absZ) && !geometry.IsStairs(cx - 1, cy, absZ)) candidates[count++] = (cx - 1, cy);
            if (geometry.IsDug(cx, cy + 1, absZ) && !geometry.IsStairs(cx, cy + 1, absZ)) candidates[count++] = (cx, cy + 1);
            if (geometry.IsDug(cx, cy - 1, absZ) && !geometry.IsStairs(cx, cy - 1, absZ)) candidates[count++] = (cx, cy - 1);

            if (count == 0) return;
            var pick = candidates[rng.Next(count)];
            monster.CurrentPath = [(cx, cy), (pick.X, pick.Y)];
            monster.PathIndex = 1;
            return;
        }

        // Room-bound wander: pick a random tile within origin room radius
        var radius = Math.Max(1, monster.OriginRoomRadius);
        targetX = (int)MathF.Round(monster.OriginRoomCenterX) + rng.Next(-radius, radius + 1);
        targetY = (int)MathF.Round(monster.OriginRoomCenterY) + rng.Next(-radius, radius + 1);

        if (!geometry.IsDug(targetX, targetY, absZ) || geometry.IsStairs(targetX, targetY, absZ))
            return;

        var path = AStarPathfinder.FindPath(
            geometry,
            (int)MathF.Round(monster.X), (int)MathF.Round(monster.Y),
            targetX, targetY, absZ,
            excludeStairsAndShafts: true,
            isExtraBlocked: doors is null ? isCorpseBlocking : (tx, ty) =>
            {
                var d = doors.GetDoorAt(tx, ty, absZ);
                if (d is not null && d.State != DoorState.Destroyed && doors.IsDoorBlockingMovement(tx, ty, absZ))
                    return true;
                return isCorpseBlocking?.Invoke(tx, ty) ?? false;
            });

        if (path is not null)
        {
            monster.CurrentPath = path;
            monster.PathIndex = path.Length > 1 ? 1 : 0;
        }
    }
}
