# Agent AI

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The Agent AI system governs monster behaviour in the dungeon. It uses a discrete state machine with
nine states, a tiered simulation model for performance, and a split update loop: expensive decisions
(vision, pathfinding, state transitions) run at 10 Hz, while movement and attack execution run every
frame for smooth motion. All AI logic is implemented as static methods in `MonsterAI` and driven by
`MonsterService`.

## Core Concepts

| Term | Definition |
|------|------------|
| **AiBehavior** | Enum: the monster's current AI state |
| **MonsterState** | Alive or Dead — gates all AI processing |
| **SimulationTier** | Dormant / Reduced / Full — controls update fidelity |
| **UpdateDecisions** | Throttled 10 Hz method: vision, state machine, pathfinding |
| **UpdateMovement** | Per-frame method: path following, stamina drain, attack execution |
| **LOS** | Bresenham line-of-sight; corpse stacks >= 2 block sight |
| **VisionArc** | Forward cone (degrees) within which the player can be detected |
| **LastKnownTargetPos** | Player's last seen position; used for Chase and Search |
| **EverActivated** | Set on first Full-tier entry; prevents tier downgrade until death |
| **IsCorridorSpawn** | Corridor-spawned monsters wander and return differently to room monsters |

## Simulation Tiers

Tier is evaluated every frame by `MonsterService` based on distance from the player (spec 2.10.2).

| Tier | Distance (tiles) | Behaviour |
|------|-----------------|-----------|
| **Dormant** | > 80 OR different depth level | No updates at all |
| **Reduced** | 50–80 | Decisions throttled; movement skipped |
| **Full** | <= 50 | Full decision + movement updates |

Once `EverActivated = true` the monster is pinned to Full until it dies, regardless of distance.

## AI State Machine

| State | Entry Condition | Exit Condition | Notes |
|-------|----------------|----------------|-------|
| **Idle** | Default / after wander timer | Player spotted -> Chase; timer -> Wander | Wander timer 0.5–2 s |
| **Wander** | From Idle timer | Player spotted -> Chase; path complete -> Idle | Room-bound or corridor wander |
| **Investigate** | Stub (future) | Transitions to Search | Not yet active in code |
| **Chase** | Player spotted from any state | LOS lost 10 s -> Search; in Attack range -> Attack; stamina low -> CombatRecovery | Repaths every 0.5 s |
| **Attack** | Within AttackRange AND LOS | LOS lost -> Chase; out of range -> Chase | Ally-blocking check prevents friendly-fire |
| **CombatRecovery** | Stamina < 10% of max | Stamina >= 75% of max -> Chase | Retreats CombatRetreatDistance (5 tiles) from last known pos |
| **Search** | Chase timeout (10 s) | SearchDuration (20 s) elapsed -> Return/Wander | Moves to LastKnownTargetPos |
| **Return** | From Search (room monsters only) | Path to origin complete -> Idle | Corridors re-enter Wander instead |
| **Dead** | Health <= 0 | Never (terminal) | All AI updates gated out |

## Behaviour Details

### Perception / Vision
- `CanSee` checks same depth level, distance <= VisionRange, angle within VisionArcDegrees/2.
- Bresenham walk from monster to player; any non-dug tile blocks LOS.
- Corpse stacks with >= 2 corpses also block LOS (spec 2.11.3).
- Defaults: VisionRange = 20 tiles, VisionArcDegrees = 120 degrees (from MonsterConfig).

### Movement & Pathfinding
- A* pathfinder used for Chase, CombatRecovery, Return, and room-bound Wander.
- Repath interval: 0.5 s (`RepathInterval`). Waypoint reached threshold: 0.15 tiles squared.
- Stairs and shafts excluded from paths by default.
- Facing angle interpolated each frame via `LerpAngle` (shortest-arc, clamped to TurnSpeed).
- TurnSpeedRadiansPerSec = 8 rad/s (attack facing uses 2x: 16 rad/s).

### Wandering
- **Room monsters**: pick random tile within OriginRoomRadius of OriginRoomCenterX/Y; A* path there.
- **Corridor monsters**: pick a random adjacent dug, non-stair tile; path is a single step.
- WanderInterval base = 3 s + 0–2 s random jitter.
- Wander timers staggered 0–1.5 s at spawn to avoid synchronised movement.

### Stamina
- Movement drains stamina at 6/s (`MovementStaminaDrain`, same rate as player walking).
- Each attack costs 10 stamina (`AttackStaminaCost`).
- If stamina drops below 10% of max (`StaminaLowRatio`) during Attack -> CombatRecovery.
- CombatRecovery ends when stamina recovers to 75% of max (`StaminaRecoveryRatio`) -> Chase.
- Stamina regen and max are inherited from `CharacterEntity` (StaminaRegenPerSecond, StaminaMax).

### Attack Execution
- `UpdateMovement` returns true when the monster is ready to attack this frame.
- Conditions: Behavior==Attack, within AttackRange (centre-to-centre), SwingTimer<=0, stamina>=10.
- Ally-blocking check (spec 2.15.3): if another alive monster is between attacker and player, attack is suppressed.
- On attack: FacingAngle snapped toward player at 2x turn speed, SwingTimer = 0.25 s, stamina deducted.
- KnockbackDistance = 0.3 tiles applied to target on hit.

## Data Model

### MonsterInstance (AI fields)

| Property | Type | Default | Purpose |
|----------|------|---------|---------|
| State | MonsterState | Alive | Alive/Dead gate |
| Behavior | AiBehavior | Idle | Current FSM state |
| Tier | SimulationTier | Dormant | Update fidelity tier |
| EverActivated | bool | false | Locks tier to Full once set |
| StateTimer | float | 0 | Chase timeout / search duration countdown |
| AttackCooldownRemaining | float | 0 | Seconds until next attack allowed |
| SwingTimer | float | 0 | Remaining swing animation time |
| SwingDuration | float | 0 | Total duration of current swing |
| CurrentPath | (int,int)[]? | null | A* path being followed |
| PathIndex | int | 0 | Next waypoint index in CurrentPath |
| LastKnownTargetPos | (float,float)? | null | Last seen player position |
| IsCorridorSpawn | bool | false | Corridor vs room wander/return logic |
| OriginRoomCenterX/Y | float | 0 | Room centre for room-bound wander |
| OriginRoomRadius | int | 0 | Room radius for wander bounds |
| TimeSinceDeath | float | 0 | Corpse fade/cleanup timer |

### MonsterConfig (AI-relevant fields)

| Property | Default | Purpose |
|----------|---------|---------|
| SpeedTilesPerSecond | 3.0 | Movement speed |
| AttackRange | 1.5 tiles | Melee reach (centre-to-centre) |
| AttackCooldown | 1.0 s | Seconds between attacks |
| BaseDamage | 10.0 | Damage per hit |
| VisionRange | 20 tiles | Maximum sight distance |
| VisionArcDegrees | 120 degrees | Forward vision cone total angle |
| BaseStamina | 100.0 | Max stamina |
| StaminaRegenPerSecond | 5.0 | Stamina regen rate |
| CollisionRadius | 0.4 tiles | Circle collision radius |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Decisions run at 10 Hz (AiUpdateInterval = 0.1 s); movement runs every frame |
| 2 | Dormant tier: all updates skipped (different depth level OR distance > 80 tiles) |
| 3 | Once EverActivated, tier stays Full until death (spec 2.10.2) |
| 4 | Corpse stacks >= 2 block LOS (spec 2.11.3) |
| 5 | Ally-blocking: attack suppressed if ally is between attacker and player (spec 2.15.3) |
| 6 | Chase timeout = 10 s without LOS -> Search; Search duration = 20 s -> Return/Wander |
| 7 | CombatRecovery retreat = 5 tiles from LastKnownTargetPos |
| 8 | Corridor monsters return to Wander after Search; room monsters use Return -> origin |
| 9 | A* paths exclude stairs and shafts by default |
| 10 | Repath interval = 0.5 s; wander interval = 3 s + 0-2 s jitter |

## Open Questions

| # | Question |
|---|----------|
| 1 | Investigate state is stubbed (comment says future-facing) — when will it be implemented? |
| 2 | Reduced tier: code skips UpdateMovement but still runs UpdateDecisions — is this intentional? |
| 3 | VisionRange and VisionArcDegrees live on MonsterConfig but MonsterInstance reads them directly — confirm source of truth |
| 4 | No group/pack aggro mechanic observed — is this planned? |

## Cross-References

- `MonsterAI.cs` — all static AI logic
- `MonsterService.cs` — tier management, update loop orchestration
- `MonsterInstance.cs` — runtime state data model
- `MonsterConfig.cs` — species config (speeds, ranges, vision)
- `AStarPathfinder.cs` — pathfinding used in Chase/Wander/Return
- docs/spec/Actor/Agent/AgentTypes/AgentTypes.md — species definitions
- docs/spec/Actor/Agent/Spawning/Spawning.md — spawn and tier initialisation
- docs/spec/Actor/Combat/CoreCombat/CoreCombat.md — damage application on attack
