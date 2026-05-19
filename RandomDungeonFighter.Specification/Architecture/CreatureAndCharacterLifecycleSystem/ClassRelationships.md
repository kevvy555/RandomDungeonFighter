# Creature and Character Lifecycle System - Class Relationships

```mermaid
classDiagram
    class CharacterSelectionController {
      +LoadCharactersAsync()
      +CreateCharacterAsync(name,race,class)
      +SelectCharacter(index)
      +CreateCharacterFromCreatureBlueprintAsync(...)
    }
    class CharacterService {
      +CurrentCharacter
      +CreateAsync(name)
      +SetCurrentCharacter(character)
      +RestoreCurrentCharacterAsync()
      +SaveCurrentCharacterAsync()
    }
    class CreatureEntity {
      +SpeciesId
      +BodyParts
      +Blood
      +Orientation
      +DeathState
      +InitialiseHandSlots(handCount)
      +SetBodyParts(parts)
      +TryCommitDeath()
    }
    class CreatureStateController {
      +ControllerKind
      +Behavior
      +Tier
      +PlayerMode
      +CurrentPath
      +AttackCooldownRemaining
    }
    class Character {
      +Id
      +Name
      +Kind
      +OwnedItemIds
    }
    class ItemStorageService
    class ICharacterStore

    CharacterSelectionController --> CharacterService : orchestrates
    CharacterSelectionController --> ICharacterStore : reads/writes
    CharacterService --> ICharacterStore : persists
    CharacterService --> ItemStorageService : inventory backing
    CharacterService --> Character : manages
    CreatureEntity --> CreatureStateController : composed state
``