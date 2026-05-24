# Persistence System Sequence Diagrams

## Save Game Flow

```mermaid
sequenceDiagram
    participant GameLogic
    participant SaveGameSerializer
    participant DesktopStorageClient
    participant LocalCharacterStore
    participant JsonFileCharactersRepository
    participant FileSystem

    GameLogic->>SaveGameSerializer: ToDocument(GameSession)
    SaveGameSerializer->>SaveGameSerializer: Convert session state
    SaveGameSerializer-->>GameLogic: SaveGameDocument
    GameLogic->>DesktopStorageClient: SaveCharactersAsync(doc)
    DesktopStorageClient->>LocalCharacterStore: SaveAsync()
    LocalCharacterStore->>JsonFileCharactersRepository: SaveAsync()
    JsonFileCharactersRepository->>FileSystem: Write JSON File
    FileSystem-->>JsonFileCharactersRepository: File Written
    JsonFileCharactersRepository-->>LocalCharacterStore: Success
    LocalCharacterStore-->>DesktopStorageClient: Success
    DesktopStorageClient-->>GameLogic: Saved
```

## Load Game Flow

```mermaid
sequenceDiagram
    participant GameLogic
    participant DesktopStorageClient
    participant LocalCharacterStore
    participant JsonFileCharactersRepository
    participant FileSystem
    participant SaveGameSerializer

    GameLogic->>DesktopStorageClient: LoadCharactersAsync()
    DesktopStorageClient->>LocalCharacterStore: GetAsync()
    LocalCharacterStore->>JsonFileCharactersRepository: LoadAsync()
    JsonFileCharactersRepository->>FileSystem: Read JSON File
    FileSystem-->>JsonFileCharactersRepository: JSON Data
    JsonFileCharactersRepository-->>LocalCharacterStore: CharactersDocument
    LocalCharacterStore-->>DesktopStorageClient: Document
    DesktopStorageClient-->>GameLogic: CharactersDocument
    GameLogic->>SaveGameSerializer: FromDocument(SaveGameDocument)
    SaveGameSerializer->>SaveGameSerializer: Reconstruct GameSession
    SaveGameSerializer-->>GameLogic: GameSession
```
