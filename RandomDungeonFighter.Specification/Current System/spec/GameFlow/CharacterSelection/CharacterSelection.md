# Character Selection

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Character creation and selection screen. Players create new characters (choosing race, class, name) or select and edit existing ones. Acts as the single entry point for all character management before entering gameplay.

## Core Concepts
- **CharacterSelectionController:** Core controller (`CharacterSelectionController`) manages character list, selection state, async load/create/delete operations, and inventory hydration. Decoupled from UI.
- **CharacterSelectionMode:** Enum with three values — `Neutral` (no selection), `Create` (new character form), `Edit` (existing character selected). Controls which action buttons are visible.
- **CharacterDraft:** `readonly record struct` carrying `Name`, `Race` (Elf/Human/Dwarf), `Class` (Wizard/Warrior) as a mutable staging object before commit.
- **Inventory Hydration:** After loading characters from `ICharacterStore`, the controller calls `HydrateInventories()` which cross-references `ItemStorage.GetItemsForCharacter()` to rebuild each character's in-memory inventory.
- **Start With Materials:** A checkbox allows seeding a new character with starting materials (`startWithMaterials` flag on `CreateCharacterAsync`).
- **Starting Weapon:** New characters always receive a seeded starting weapon via `SeedStartingWeapon()`.
- **Health Randomization:** New character max health is randomized in `[800, 1000]`.

## Behaviour
1. `OnStart()` creates a `CharacterSelectionController`, loads `ForgeAtlas`, loads bitmap fonts (22/28/48pt Cormorant), builds list item styles, calls `SetupUI()`, then fires `LoadCharactersAsync()`.
2. UI layout: Title "CHARACTER CREATION & SELECTION" → two-column content area ([Character List] | [Character Details]) → Back button bar.
3. Character list is a scrollable panel using `ScrollPane`. Items are rendered as `TextButton`s with three visual states: white (unselected), yellow (selected), lime green (current active character).
4. Selecting a character populates the details panel and sets `Mode = Edit`.
5. Creating a character:
   - Validates name is non-empty.
   - Generates random max health [800–1000].
   - Saves to `ICharacterStore` (first save), sets as current character via `SetCurrentCharacterLocal`, optionally seeds materials, always seeds starting weapon, re-saves with updated data.
6. Deleting a character removes it from the list and re-saves the `CharactersDocument`.
7. "Back" button invokes `_onBack` action.
8. Fonts: `CormorantRegular_22.fnt`, `CormorantRegular_28.fnt`, `CormorantBold_48.fnt`. Font load failures are non-fatal; fallback `LabelStyle` used.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_characterStore` | `ICharacterStore` | Persistence for the characters document |
| `_characterService` | `CharacterService` | Sets/gets current character, owns item storage |
| `_definitionStore` | `IDefinitionStore` | Item definitions for starting gear seeding |
| `_controller` | `CharacterSelectionController` | All character CRUD and selection logic |
| `CharacterDraft` | record struct | Staging struct: Name, Race, Class |
| `CharacterSelectionMode` | enum | `Neutral` / `Create` / `Edit` |
| `_characters` | `List<Character>` | Loaded character list (in-memory) |
| `_selectedCharacter` | `Character?` | Currently selected character |
| `_startWithMaterialsCheckbox` | `CheckBox` | UI toggle for starting material seeding |

## Rules & Constraints
- R1: Character name must be non-whitespace; `CreateCharacterAsync` returns `false` otherwise.
- R2: `Initialize()` in Nez is called before constructor args are assigned; all setup dependent on constructor args must go in `OnStart()`.
- R3: After creation, the controller calls `_characterStore.SaveAsync()` **twice**: once before seeding (to persist base character), once after seeding (to persist starting items).
- R4: `SetCurrentCharacterLocal` is used instead of `PersistCurrentCharacterIdAsync` to avoid a race condition where a fire-and-forget would overwrite the re-save.
- R5: Inventory hydration reads from `ItemStorage` using `OwnerCharacterId` matching; characters with no items are silently skipped.

## Open Questions
- OQ1: The race options (Elf/Human/Dwarf) and class options (Wizard/Warrior) are hardcoded string arrays in the scene — not driven from `IDefinitionStore`. Is this intentional?
- OQ2: There is no character rename or max-character-count limit in the current code.

## Cross-References
- [Character](../../Actor/Character/Character.md) — character model (`CharacterRace`, `CharacterClass`, health, inventory)
- [Inventory](../../Actor/Inventory/Inventory.md) — inventory hydration
- [SaveGame](../SaveGame/SaveGame.md) — persistence layer (`ICharacterStore`, `CharacterService`)
- [GameFlow overview](../README.md) — navigation map
