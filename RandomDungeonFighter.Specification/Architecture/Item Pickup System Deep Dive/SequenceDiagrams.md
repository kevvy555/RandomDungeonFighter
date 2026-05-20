# Item Pickup System Sequence Diagrams

## Sequence 1: Right-Click Pickup Dispatch

```mermaid
sequenceDiagram
    participant Player
    participant Scene as DungeonGameScene
    participant Interaction as DungeonInteractionController
    participant Pickup as ItemPickupHandler

    Player->>Scene: Right click world
    Scene->>Interaction: ProcessMouseInteractions(mouse, prevMouse, popupOpen)
    Interaction->>Interaction: Validate popup, HUD, door, and target gates
    Interaction->>Interaction: Compute click world position

    Interaction->>Pickup: TryLootCorpse(clickPos)
    Pickup-->>Interaction: true or false
    Interaction->>Pickup: TryPickupDroppedPart(clickPos) if corpse failed
    Pickup-->>Interaction: true or false
    Interaction->>Pickup: TryPickupDroppedLimb(clickPos) if part failed
    Pickup-->>Interaction: true or false
    Interaction->>Pickup: TryPickupDroppedWeapon(clickPos) if limb failed
    Pickup-->>Interaction: true or false
    Interaction->>Pickup: TryPickupFloorChunk(clickPos) if weapon failed
    Pickup-->>Interaction: true or false
    Interaction->>Pickup: TryPickupPlacedObject(clickPos) if chunk failed
    Pickup-->>Interaction: true or false

    Note over Interaction,Pickup: Dispatch stops at the first success.
```

## Sequence 2: Item-Like Pickup Storage Path

```mermaid
sequenceDiagram
    participant Interaction as DungeonInteractionController
    participant Pickup as ItemPickupHandler
    participant CharacterSvc as CharacterService
    participant Dispatcher as CommandDispatcher
    participant Inventory as InventoryCommandHandler
    participant Store as ItemStorageService
    participant Containers as ContainerService
    participant Character
    participant Float as FloatingTextManager

    Interaction->>Pickup: TryPickupDroppedWeapon / TryLootCorpse / TryPickupPlacedObject / TryPickupDroppedPart
    Pickup->>CharacterSvc: GetCurrentCharacter()

    alt current character exists
        Pickup->>CharacterSvc: StoreItemForCurrentCharacter(item)
        CharacterSvc->>Dispatcher: StoreItemCommand(characterId, item)
        Dispatcher->>Inventory: HandleStore(cmd)
        Inventory->>Store: StoreItem(item)
        Inventory->>Containers: FindBestContainer(character)

        alt container found
            Inventory-->>CharacterSvc: Success = true
            CharacterSvc-->>Pickup: true
            Pickup->>Float: Spawn success message
        else no container
            Inventory-->>CharacterSvc: Success = false
            CharacterSvc-->>Pickup: false
            Pickup->>Character: TryHoldItem(itemId)

            alt free hand available
                Pickup->>Character: AddOwnedItem(itemId)
                Pickup->>Store: StoreItem(item)
                Pickup->>Float: Spawn success message
            else no free hand
                Pickup->>Float: Spawn No space!
            end
        end
    else no current character
        Pickup->>Float: Spawn fallback pickup message
    end

    Note over Pickup,CharacterSvc: This policy is implemented in the handler, not in PlacedPickupService.
```

## Sequence 3: Dropped Part Salvage Flow

```mermaid
sequenceDiagram
    participant Player
    participant Interaction as DungeonInteractionController
    participant Pickup as ItemPickupHandler
    participant Defs as IDefinitionStore
    participant CharacterSvc as CharacterService
    participant PartList as DungeonDropRuntime.DroppedParts
    participant Float as FloatingTextManager

    Player->>Interaction: Right click dropped part
    Interaction->>Pickup: TryPickupDroppedPart(clickPos)
    Pickup->>Pickup: Radius test against DroppedPart list
    Pickup->>CharacterSvc: GetCurrentCharacter()

    alt character exists
        Pickup->>Defs: Read DefinitionVersion
        Pickup->>Pickup: Create salvage ItemInstance from detached part
        Pickup->>CharacterSvc: StoreItemForCurrentCharacter(salvageItem)
        Pickup->>Float: Spawn Picked up part! or No space!
    else no character
        Pickup->>Float: Spawn Picked up broken part!
    end

    Pickup->>PartList: Remove picked DroppedPart
```

## Sequence 4: Severed Limb Pseudo-Inventory Flow

```mermaid
sequenceDiagram
    participant Player
    participant Interaction as DungeonInteractionController
    participant Pickup as ItemPickupHandler
    participant DigState as CelestialBodyState
    participant Runtime as DungeonDropRuntime
    participant LimbBag as ItemPickupHandler._pickedUpLimbs
    participant Inventory as InventoryPopupPanel
    participant InvController as DungeonInventoryController
    participant DropSvc as WorldDropService

    Player->>Interaction: Right click severed limb
    Interaction->>Pickup: TryPickupDroppedLimb(clickPos)

    alt limb came from PlacedObjects body-part entry
        Pickup->>DigState: Remove body-part PlacedObject
    else limb came from fallback DroppedLimbs list
        Pickup->>Runtime: Remove DroppedLimb
    end

    Pickup->>LimbBag: Add DroppedLimb
    Pickup->>Inventory: Expose PickedUpLimbs via callback

    Player->>InvController: Drop body part from inventory popup
    InvController->>Pickup: DropPickedUpLimb(index, actorContext)
    Pickup->>DropSvc: DropBodyPart(partType, mass, speciesId, actorContext)
    DropSvc->>DigState: Add body-part PlacedObject
    Pickup->>LimbBag: Remove DroppedLimb

    Note over LimbBag,Inventory: Limb inventory is handler-owned UI state, not character inventory.
```