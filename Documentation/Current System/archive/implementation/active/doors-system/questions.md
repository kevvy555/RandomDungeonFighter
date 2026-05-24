# Questions: Doors System

**Feature:** Interactive Doors
**Source Spec:** docs/implementation/InitialSpecDocuments/Doors.md
**Created:** 2026-04-01
**Status:** All Resolved

## Open Questions

_None — all questions resolved._

## Resolved Questions

### Q1: Door durability / HP source
**Answer:** C - Door durability derived from door material (wood, iron, etc.), using durability model like weapons.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q2: Door destruction outcome
**Answer:** B - Door disappears, becomes walkable floor tile, yields door material.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q3: Key generation and placement
**Answer:** Could be any of A/B/C (room floor, monster drop, treasure chest). Randomly determined when spawned.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q4: Key item implementation
**Answer:** A - Full ItemInstance objects using the existing item/part system.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q5: Door swing animation
**Answer:** A - Real smooth rotation of DoorTop.png sprite each frame (true swing).
**Status:** Resolved | **Resolved:** 2026-04-01

### Q6: Door hinge point and swing geometry
**Answer:** C - Full physics: door sweeps through arc, tiles in swept area temporarily blocked during animation.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q7: Multi-tile doors
**Answer:** A - Entire multi-tile door swings as one unit. 1-2 tile = one door, 3+ tile = 2 doors (double doors).
**Status:** Resolved | **Resolved:** 2026-04-01

### Q8: Monster seen the player - which AI states?
**Answer:** B - Chase OR Search state (monster has seen player recently).
**Status:** Resolved | **Resolved:** 2026-04-01

### Q9: Monster door destruction
**Answer:** Normal weapon damage, same as attacking players. Same BaseDamage and attack interval.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q10: Door state persistence
**Answer:** Whichever works best for implementation. Decided during detailed design.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q11: Per-dungeon consistency
**Answer:** One roll per dungeon LEVEL. Each level independently randomizes hinge side and swing direction.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q12: Closed doors and LOS blocking
**Answer:** A - LOS ray queries door state directly at each tile in the Bresenham ray.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q13: Multi-tile door split - double door symmetry
**Answer:** A - Always symmetric. Left door swings left, right door swings right (classic double-door).
**Status:** Resolved | **Resolved:** 2026-04-01

### Q14: Door material for durability
**Answer:** C - Random from a configurable set (wood, iron, stone) based on dungeon depth.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q15: Key-door linking during generation
**Answer:** A - Configurable percentage of doors are locked (e.g., 10-30%). Key always on SAME level.
**Status:** Resolved | **Resolved:** 2026-04-01

### Q16: Collision-based opening - push distance mapping
**Answer:** A - Door angle = how far player has physically moved past the door position (distance-mapped).
**Status:** Resolved | **Resolved:** 2026-04-01

### Q17: Door and IDamageable integration
**Answer:** A - Yes, doors implement IDamageable with Kind = WorldEntity. Clean integration with combat system.
**Status:** Resolved | **Resolved:** 2026-04-01
