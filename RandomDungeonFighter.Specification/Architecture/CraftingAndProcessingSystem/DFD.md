# Crafting and Processing System - Data Flow Diagram

```mermaid
flowchart TD
    Player["Player Action"] -->|"Initiate Crafting"| CraftingUI
    CraftingUI -->|"Submit Request"| Stage1ProcessingService
    Stage1ProcessingService -->|"Validate"| ProcessingRecipeDef
    Stage1ProcessingService -->|"Validate"| ProcessingStationDef
    Stage1ProcessingService -->|"Process"| Stage1ProcessRequest
    Stage1ProcessingService -->|"Produce"| Stage1ProcessResult
    Stage1ProcessResult -->|"Output"| Inventory
    Stage1ProcessResult -->|"Warnings"| CraftingUI
``