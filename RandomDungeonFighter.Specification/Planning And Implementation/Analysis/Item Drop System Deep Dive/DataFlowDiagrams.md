# Item Drop System Data Flow Diagrams

## Diagram 1: Producer To Store Map

```mermaid
flowchart LR
    subgraph Producers
        InvItem[DungeonInventoryController\nDropInventoryItemAsync]
        InvMat[DungeonInventoryController\nDropInventoryMaterialAsync]
        InvLimb[DungeonInventoryController\nDropInventoryBodyPartAsync]
        Armour[CombatOutcomeProcessor\narmour durability zero]
        Scrap[MonsterService\nTryFinalizeHeldWeaponAsScrapDrop]
        LimbLand[DungeonGameScene.Bootstrap\nonLimbLandedDropPart]
        Mining[MiningSwingHandler\nSpawnDroppedParts]
    end

    subgraph SharedPath
        DropSvc[WorldDropService]
    end

    subgraph Stores
        DroppedItems[(MonsterService.DroppedItems)]
        ResourceChunks[(CelestialBodyState.ResourceChunks\nor fallback list)]
        PlacedObjects[(CelestialBodyState.PlacedObjects\nor fallback list)]
        DroppedParts[(DungeonDropRuntime.DroppedParts)]
        DroppedLimbs[(DungeonDropRuntime.DroppedLimbs)]
    end

    InvItem --> DropSvc
    InvMat --> DropSvc
    InvLimb --> DropSvc
    Armour --> DropSvc
    Scrap --> DropSvc

    LimbLand -->|service available| DropSvc
    LimbLand -->|service missing| DroppedLimbs

    Mining --> DroppedParts

    DropSvc --> DroppedItems
    DropSvc --> ResourceChunks
    DropSvc --> PlacedObjects
```

## Diagram 2: Transition And Persistence Bridge

```mermaid
flowchart TD
    SceneStart[DungeonGameScene start or restore] --> DigState{CurrentDigState exists?}

    DigState -- yes --> Restore[MonsterService.RestoreFromDigState]
    Restore --> LoadMonsters[Load monsters and corpses]
    Restore --> LoadDropped[Load dropped items]
    Restore --> ClearBridge[Clear dig-state bridge lists]

    DigState -- no --> Fallback[Use fallback resource and placed-object sinks]

    SaveOrMenu[Open crafting or menu] --> PersistGate{CurrentDigState exists?}
    PersistGate -- yes --> Persist[MonsterService.PersistToDigState]
    Persist --> CopyDropped[Copy dropped items back into dig state]
    PersistGate -- no --> NoPersist[No equivalent persistence for fallback scene lists]
```

## Diagram 3: Severed Limb Landing Split

```mermaid
flowchart TD
    Combat[DungeonCombatPresentationController] --> Spawn[SeveredLimbManager.Spawn]
    Spawn --> Flight[Projectile flies and lands]
    Flight --> Effects[CreatureConditionEffectsController.OnLanded]
    Effects --> Callback[DungeonGameScene onLimbLandedDropPart callback]

    Callback --> HasWorldDrop{CurrentDigState and WorldDropService available?}

    HasWorldDrop -- yes --> PlaceBodyPart[WorldDropService.DropBodyPart]
    HasWorldDrop -- no --> SceneFallback[DungeonDropRuntime.DroppedLimbs.Add]

    PlaceBodyPart --> PlacedState[(PlacedObjects)]
    SceneFallback --> LimbState[(DroppedLimbs)]
```

## Notes

- The producer map shows why `WorldDropService` is only a partial centralization.
- The transition bridge only persists `MonsterService` state into the dig state; scene-owned fallback lists do not participate in the same bridge.
- The severed-limb path can land in two different stores depending on scene state.