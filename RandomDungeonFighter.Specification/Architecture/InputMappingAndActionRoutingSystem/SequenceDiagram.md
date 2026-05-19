# Input Mapping and Action Routing System - Sequence Diagram

```mermaid
sequenceDiagram
    participant Loop as Frame Loop
    participant Source as NezInputActionSource
    participant Map as IKeyMap
    participant Controller
    participant Core

    Loop->>Source: Update()
    Controller->>Source: WasPressed(InputAction)
    Source->>Map: Resolve bindings for action
    Map-->>Source: GameKey set
    Source-->>Controller: true/false
    Controller->>Core: Execute routed action
``