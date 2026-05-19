# Storage and Save Infrastructure System - Sequence Diagram

```mermaid
sequenceDiagram
    participant Caller
    participant Save as GameSaveService
    participant Char as CharacterService
    participant Ser as SaveGameSerializer
    participant Store as DesktopStorageClient

    Caller->>Save: SaveAllAsync(session)
    Save->>Char: SaveCurrentCharacterAsync()
    Save->>Save: ItemStorage.FlushToDisk()
    alt split save enabled
      Save->>Ser: ToSessionDocument(session)
      Save->>Ser: ToWorldDocument(session)
      Ser-->>Save: sessionDoc + worldDoc
      Save->>Store: SaveSessionSaveAsync(sessionDoc)
      Save->>Store: SaveWorldSaveAsync(worldDoc)
    else legacy single file
      Save->>Ser: ToDocument(session)
      Ser-->>Save: saveGameDoc
      Save->>Store: SaveSaveGameAsync(saveGameDoc)
    end
``