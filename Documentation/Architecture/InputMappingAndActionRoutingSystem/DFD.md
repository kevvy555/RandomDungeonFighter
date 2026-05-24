# Input Mapping and Action Routing System - Data Flow Diagram

```mermaid
flowchart TD
    Keyboard[Keyboard State] --> NezInputActionSource
    ActiveKeyMap[IKeyMap implementation] --> NezInputActionSource
    NezInputActionSource -->|IsPressed/WasPressed| InputAction
    InputAction --> ControllerLayer[Scene Controllers]
    ControllerLayer --> GameplayLogic[Core Gameplay Actions]
    InputModifier --> NezInputActionSource
``