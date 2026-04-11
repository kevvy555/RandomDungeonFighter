# Layer 5 — Placed Objects

> **RENAMED (Q24):** All "Floor" terminology replaced with "Placed". Added `IsDeferredContent` for dungeon-generated containers (Q42). `PlacedObjectCategory` updated — `Furniture` replaced by `Container` (Q28). **UPDATED (Q50, Q57, S4):** Deferred content persistence confirmed (Q50). `DeferredContentGeneratorRegistry` added with startup registration (S4, Q57).

```mermaid
classDiagram
    direction LR

    class PlacedLocationContext {
        &lt;&lt;enum&gt;&gt;
        Dungeon
        Surface
        Space
        Interior
    }

    class PlacedObjectCategory {
        &lt;&lt;enum&gt;&gt;
        Material
        BodyPart
        Item
        Container
        Debris
    }

    class PlacedObject {
        +Guid ObjectId
        +PlacedObjectCategory Category
        +PlacedLocationContext Location
        +Vector2 Position
        +int DepthLevel
        +int DungeonIndex
        +float Mass
        +float VisualScale
        +string DisplayName
        +bool IsActive
        +bool IsScrap
        +bool IsDeferredContent
        +double GameSecondsCreated
        +Guid MaterialId
        +string PartType
        +Guid SpeciesId
        +Guid LinkedItemId
        +Guid LinkedContainerId
    }

    class PlacedPickupService {
        +CanPickup(PlacedObject, creature) bool
        +TryPickup(PlacedObject, creature) bool
    }

    class PlacedExamineService {
        +Examine(PlacedObject) PlacedObjectDetail
        +HydrateDeferred(PlacedObject)
    }

    class PlacedObjectDetail {
        +string FullName
        +double Weight
        +string MaterialName
    }

    class ItemStorageService {
        +Store(IContainer, item)
        +TryGet(IContainer, Guid) item
        +Remove(IContainer, Guid) bool
    }

    class ContainerService {
        +GetAllContents(IContainer) list
        +FindBestContainer(creature) IContainer
        +TransferItem(from, to, item) bool
    }

    class ScrapCleanupService {
        +CleanupExpiredScrap(double currentGameSeconds)
        +double ScrapLifetimeGameSeconds
    }

    class DeferredContentGeneratorRegistry {
        +Register(containerType, generator)
        +GetGenerator(containerType) IDeferredContentGenerator
    }

    class IContainer["&lt;&lt;interface&gt;&gt; IContainer"] {
        +TryAdd(item) bool
    }

    PlacedObject *-- PlacedLocationContext
    PlacedObject *-- PlacedObjectCategory

    PlacedPickupService --> PlacedObject : reads
    PlacedPickupService --> IContainer : places into
    PlacedPickupService --> ItemStorageService : resolves via

    PlacedExamineService --> PlacedObject : hydrates
    PlacedExamineService --> PlacedObjectDetail : returns
    PlacedExamineService --> DeferredContentGeneratorRegistry : delegates hydration

    DeferredContentGeneratorRegistry --> PlacedObject : generates contents for

    ScrapCleanupService --> PlacedObject : removes expired scrap

    ContainerService --> IContainer : manages
    ItemStorageService --> IContainer : operates on
```

**Entities in this layer**

| Class | Role |
|---|---|
| `PlacedObject` | Unified runtime proxy for any object placed in the world (renamed from FloorObject, Q24). `IsScrap` flag marks destroyed container remnants (Q11). `GameSecondsCreated` tracks when scrap was created for auto-cleanup (Q23). `IsDeferredContent` for dungeon-generated containers with lazy hydration (Q42). |
| `PlacedLocationContext` | Where in the world the placed object exists |
| `PlacedObjectCategory` | What kind of thing it is — drives which optional fields are populated. `Container` replaces `Furniture` (Q28). |
| `PlacedPickupService` | Validates and executes the act of a creature picking up a placed object |
| `PlacedExamineService` | Read-only hydration of a placed object for the examine UI. Delegates to `DeferredContentGeneratorRegistry` for `IsDeferredContent` hydration — generating random contents on first interaction (Q10, Q42, S4). |
| `PlacedObjectDetail` | Value object returned by examine — name, weight, material only for now. Expandable later (Q14) |
| `ScrapCleanupService` | Removes scrap items from the floor after 1 game-day (86400 game-seconds). Checks `GameSecondsCreated` against `GameTimeService.TotalGameSeconds` (Q23) |
| `DeferredContentGeneratorRegistry` | **NEW (S4/R25), UPDATED (Q57).** Registry pattern: container type -> content generator. All generators register eagerly at application startup (Q57) — fail-fast if a required generator is missing. No lazy/on-demand registration. Generates context-appropriate contents (dungeon level, difficulty, loot tables). After generation, `IsDeferredContent` = false and contents persist normally (Q50). |
| `ItemStorageService` | Handles putting items into and retrieving them from containers |
| `ContainerService` | Higher-level container logic — search, transfer, inventory queries |

--> [Back to index](diagram-proposed-hierarchy-rethink.md)
