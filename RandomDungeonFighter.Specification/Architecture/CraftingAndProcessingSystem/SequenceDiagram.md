# Crafting and Processing System - Sequence Diagram

```mermaid
sequenceDiagram
    participant Player
    participant UI as CraftingUI
    participant Service as Stage1ProcessingService
    participant Recipe as ProcessingRecipeDef
    participant Station as ProcessingStationDef
    participant Request as Stage1ProcessRequest
    participant Result as Stage1ProcessResult
    participant Inventory

    Player->>UI: Initiate crafting
    UI->>Service: Submit request
    Service->>Recipe: Validate recipe
    Service->>Station: Validate station
    Service->>Request: Process inputs
    Service->>Result: Produce outputs
    Result->>Inventory: Store outputs
    Result->>UI: Show warnings
``