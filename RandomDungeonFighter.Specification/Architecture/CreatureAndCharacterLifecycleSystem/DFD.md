# Creature and Character Lifecycle System - Data Flow Diagram

```mermaid
flowchart TD
    UI[Character UI] -->|create/select| CharacterSelectionController
    CharacterSelectionController -->|load/save roster| ICharacterStore
    CharacterSelectionController -->|set active| CharacterService
    CharacterService -->|persist current id| ICharacterStore
    CharacterService -->|hydrate inventory| ItemStorageService
    CharacterService -->|returns active domain object| Character
    Character -->|spawn/runtime state| CreatureEntity
    CreatureEntity -->|behavior state| CreatureStateController
    CreatureEntity -->|death transition| CorpseState[DeathState]
``