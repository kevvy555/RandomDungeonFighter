# Ordered implementation plan

Parent #1; one branch. Story dependencies are the preceding ordered checkpoint plus the earlier contracts named in each issue. Each issue has scope, acceptance criteria and evidence requirements. Split oversized stories only with updated parent/manifest, not unrelated branches. 33/60 implementation complete pending validation; 17 in progress; 10 not started. See MidMigrationAudit.md for source-based review, expanded issue contracts, reclassified checkpoints and dependency-driven batches. Manifest is authoritative for implementation status; no tests run.

### 1. Foundations
- [x] #2 S01: Create root AGENTS.md development contract
- [x] #3 S02: Create migration specification and parity registers
- [x] #4 S03: Establish production Godot .NET game host
- [x] #5 S04: Establish graphics, UI and test projects
- [x] #6 S05: Implement bootstrap and scene lifecycle

### 2. Backend integration
- [x] #7 S06: Audit backend dependencies and engine assumptions
- [x] #8 S07: Integrate game flow and session controllers
- [ ] #9 S08: Extract gameplay orchestration from Nez scene
- [x] #10 S09: Integrate DAL, definitions and storage
- [x] #11 S10: Establish Godot input and event adapters

### 3. Universal 3D spatial architecture
- [x] #12 S11: Define universal 3D coordinate conventions
- [ ] #13 S12: Extend segment content into 3D
- [x] #14 S13: Implement unified 3D world queries
- [x] #15 S14: Implement segment lifecycle and render origin
- [x] #16 S15: Unify space, surface and underground state

### 4. Universe and celestial bodies
- [x] #17 S16: Render universe and celestial bodies
- [x] #18 S17: Render 3D spherical surfaces
- [x] #19 S18: Render surface materials and excavation
- [x] #20 S19: Migrate space flight and landing
- [x] #21 S20: Implement universe cameras and lighting

### 5. Dungeon geometry and interaction
- [x] #22 S21: Integrate procedural dungeon generation
- [x] #23 S22: Generate dungeon floors, walls and ceilings
- [ ] #24 S23: Generate stairs, shafts and entrances
- [ ] #25 S24: Render doors, furniture and world objects
- [ ] #26 S25: Implement dynamic excavation and lighting

### 6. Movement and AI
- [x] #27 S26: Implement 3D character movement and orientation
- [ ] #28 S27: Adapt collision, sliding and gravity
- [x] #29 S28: Adapt running, jumping and stamina
- [x] #30 S29: Extend pathfinding to connected 3D spaces
- [ ] #31 S30: Migrate monster movement and AI

### 7. Characters and animation
- [x] #32 S31: Generate primitive characters from anatomy
- [x] #33 S32: Implement anatomical hierarchy and pose application
- [x] #34 S33: Migrate locomotion and creature animations
- [ ] #35 S34: Migrate equipment and attack animations
- [ ] #36 S35: Render injuries, severed limbs and corpses

### 8. Gameplay integration
- [ ] #37 S36: Migrate 3D melee targeting and hit geometry
- [ ] #38 S37: Integrate physical damage and injury orchestration
- [ ] #39 S38: Migrate item and environment interaction
- [x] #40 S39: Migrate dungeon objectives and rewards
- [ ] #41 S40: Migrate arena, sound and feedback

### 9. UI foundations and menus
- [x] #42 S41: Create shared Godot theme and controls
- [ ] #43 S42: Migrate main menu and character screens
- [x] #44 S43: Migrate settings and multiplayer lobby
- [ ] #45 S44: Migrate dungeon generation and arena setup UI
- [ ] #46 S45: Implement gameplay HUD and game-over navigation

### 10. Character and gameplay UI
- [ ] #47 S46: Migrate inventory and equipment UI
- [x] #48 S47: Migrate attributes and condition UI
- [x] #49 S48: Integrate approved body damage POC
- [ ] #50 S49: Migrate dungeon browser and objective UI
- [ ] #51 S50: Migrate debug and limb inspector tools

### 11. Crafting UI
- [ ] #52 S51: Migrate crafting hub and part library
- [ ] #53 S52: Migrate material processing UI
- [x] #54 S53: Migrate forge UI
- [ ] #55 S54: Migrate part authoring and geometry editing
- [ ] #56 S55: Migrate assembly canvas and template browser

### 12. Persistence and cutover preparation
- [ ] #57 S56: Adapt save/load for unified spatial state
- [x] #58 S57: Migrate multiplayer integration
- [ ] #59 S58: Integrate data, resources and configuration
- [ ] #60 S59: Close gameplay/UI/3D parity gaps
- [ ] #61 S60: Prepare solution, test suites and Windows export

After S60: stabilisation gate (ValidationPlan.md). Track fixes as additional linked stories. Do not run tests earlier. A checked implementation box is not test evidence.

## Mid-migration execution order
Follow the dependency-driven batches in [MidMigrationAudit.md](MidMigrationAudit.md), not a blind sequential numbering gate. Keep one branch, preserve current logic and a single continuous canonical 3D authority. S08, S29 and S47 reopened based on source findings. S53 Forge scope corrected to actual baseline. All remaining issues expanded; no new tickets required. D10 unchanged.

## Post-audit checkpoint
S29, S47 and S53 completed pending validation; S08/S23/S27 progressed. See ImplementationCheckpoints.md. Current 30/60. Continue S12, S23, S27 and unified population/AI/action integration in dependency-driven batches.

## Physical actor and LAN checkpoint
S43, S57 implementation complete pending validation; S23/S27 progressed. See ImplementationCheckpoints.md. Current 32/60, 16 in progress, 12 not started. Continue S12 legacy volume mapping, S23 traversal, S27/S30 live actor movement and unified action/combat integration.

## Physical population and progression checkpoint
S39 backend implementation complete pending dependent gameplay validation; S08/S30/S35/S37/S56 progressed. See ImplementationCheckpoints.md. Current 33/60, 17 in progress, 10 not started. Continue live AI, collision and combat integration; S12 legacy volume mapping and S23 traversal remain open.
