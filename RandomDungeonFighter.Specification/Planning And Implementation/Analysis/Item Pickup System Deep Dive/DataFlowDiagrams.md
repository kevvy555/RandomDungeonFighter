# Item Pickup System Data Flow Diagrams

## Diagram 1: Right-Click Pickup Dispatch Flow

```mermaid
flowchart TD
    Mouse[Right mouse edge detected] --> Scene[DungeonGameScene.Update]
    Scene --> Interaction[DungeonInteractionController.ProcessMouseInteractions]

    Interaction --> Popup{Popup open?}
    Popup -- yes --> StopPopup[No pickup]
    Popup -- no --> Door{Door clicked this frame?}

    Door -- yes --> StopDoor[No pickup]
    Door -- no --> Targets{Any pickup targets?}

    Targets -- no --> StopTargets[No pickup]
    Targets -- yes --> Hud{Mouse over HUD?}

    Hud -- yes --> StopHud[No pickup]
    Hud -- no --> WorldPos[Compute world tile click from mouse, camera, and tile size]

    WorldPos --> Dispatch[TryPickupAtPosition]
    Dispatch --> Corpse[TryLootCorpse]
    Corpse -- true --> Feedback[FloatingTextManager.Spawn]
    Corpse -- false --> Part[TryPickupDroppedPart]
    Part -- true --> Feedback
    Part -- false --> Limb[TryPickupDroppedLimb]
    Limb -- true --> Feedback
    Limb -- false --> Weapon[TryPickupDroppedWeapon]
    Weapon -- true --> Feedback
    Weapon -- false --> Chunk[TryPickupFloorChunk]
    Chunk -- true --> Feedback
    Chunk -- false --> Placed[TryPickupPlacedObject]
    Placed -- true --> Feedback
    Placed -- false --> StopMiss[No pickup]
```

## Diagram 2: State Ownership and Mutation Flow

```mermaid
flowchart LR
    subgraph GraphicsEngine
        Handler[ItemPickupHandler]
        DropRuntime[(DungeonDropRuntime\nDroppedParts\nDroppedLimbs\nDroppedWeaponTextures)]
        LimbBag[(Handler private _pickedUpLimbs)]
    end

    subgraph CoreRuntime
        Monster[(MonsterService\nDeadMonsters\nDroppedItems)]
        DigState[(CelestialBodyState\nResourceChunks\nPlacedObjects)]
        CharacterSvc[CharacterService]
        ItemStore[(ItemStorageService)]
        DropSvc[WorldDropService]
    end

    subgraph UI
        Float[FloatingTextManager]
        Inventory[InventoryPopupPanel]
    end

    Monster --> Handler
    DigState --> Handler
    DropRuntime --> Handler

    Handler --> CharacterSvc
    CharacterSvc --> ItemStore

    Handler --> DropSvc
    DropSvc --> DigState

    Handler --> LimbBag
    LimbBag --> Inventory
    Handler --> Float
```

## Diagram 3: Item-Like Storage Decision

```mermaid
flowchart TD
    Target[Item-like pickup target\ncorpse key\ncorpse item\ndropped weapon\nplaced item\nsalvaged part] --> ResolveCharacter[CharacterService.GetCurrentCharacter]
    ResolveCharacter --> HasCharacter{Current character exists?}

    HasCharacter -- no --> FailNoCharacter[Show fallback or no-space message]
    HasCharacter -- yes --> StoreCall[CharacterService.StoreItemForCurrentCharacter]
    StoreCall --> Cmd[InventoryCommandHandler.HandleStore]
    Cmd --> Persist[ItemStorageService.StoreItem]
    Cmd --> BestContainer[ContainerService.FindBestContainer]
    BestContainer --> ContainerResult{Container available?}

    ContainerResult -- yes --> StoreSuccess[Item stored in container]
    StoreSuccess --> SuccessMsg[Show success message]

    ContainerResult -- no --> TryHand[Character.TryHoldItem]
    TryHand --> HandResult{Free hand available?}

    HandResult -- yes --> HandOwn[Character.AddOwnedItem]
    HandOwn --> HandPersist[ItemStorageService.StoreItem]
    HandPersist --> SuccessMsg

    HandResult -- no --> NoSpace[Show No space!]
```

## Notes

- The item-like storage decision is duplicated in multiple `ItemPickupHandler` methods.
- Resource chunks and severed limbs do not follow the same storage path.
- Severed limbs are added to a handler-owned list rather than `CharacterService` or `ItemStorageService`.