# Creature and Character Lifecycle System - Sequence Diagram

```mermaid
sequenceDiagram
    participant UI
    participant Selection as CharacterSelectionController
    participant Service as CharacterService
    participant Store as ICharacterStore
    participant Creature as CreatureEntity

    UI->>Selection: CreateCharacterAsync(name,race,class)
    Selection->>Store: Save roster document
    Selection->>Service: SetCurrentCharacterLocal(character)
    Service->>Store: Persist CurrentCharacterId
    UI->>Service: GetCurrentCharacter()
    Service-->>UI: Character
    UI->>Creature: Spawn from selected character
    Creature->>Creature: Run lifecycle (alive/death)
``