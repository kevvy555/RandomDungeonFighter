# Local Storage Migration Guide

## Overview
The RandomDungeonFighter Desktop game has been migrated from API-based storage to local file-based storage. All game data (characters and settings) are now persisted locally in the user's AppData directory.

## Storage Location
All game data is stored in:
```
C:\Users\[YourUsername]\AppData\Roaming\RandomDungeonFighter\
```

### Files Created
- `characters.json` - All character data (name, race, class)
- `settings.json` - Game settings (tile size, fullscreen, speed, etc.)

## Architecture Changes

### New Classes

#### 1. **DesktopStorageClient** (`RandomDungeonFighter.Desktop/Storage/DesktopStorageClient.cs`)
Core storage client that handles all file I/O operations:
- `LoadCharactersAsync()` - Load characters from JSON
- `SaveCharactersAsync()` - Save characters to JSON
- `LoadSettingsAsync()` - Load settings from JSON
- `SaveSettingsAsync()` - Save settings to JSON

**Features:**
- Thread-safe with `SemaphoreSlim` gates for concurrent access protection
- Automatic directory creation
- Exception handling and debug logging

#### 2. **LocalCharacterStore** (`RandomDungeonFighter.Desktop/Storage/LocalCharacterStore.cs`)
Implements `ICharacterStore` interface for local character persistence:
- Wraps `DesktopStorageClient` for character operations
- Compatible with existing `CharacterService`

#### 3. **LocalGameSettingsStore** (`RandomDungeonFighter.Desktop/Storage/LocalGameSettingsStore.cs`)
Manages game settings with caching:
- `LoadAsync()` - Load settings and cache them
- `SaveAsync()` - Save settings to disk
- `GetCached()` - Get in-memory copy without I/O
- `UpdateCache()` - Update cached settings

**Features:**
- Caching for performance during gameplay
- Async I/O for non-blocking operations

### Updated Classes

#### **Game1.cs**
- Instantiates `DesktopStorageClient`, `LocalCharacterStore`, and `LocalGameSettingsStore`
- Removed `HttpClient` and `DesktopApiClient` dependencies
- Added `OnExiting()` override to persist settings when game closes
- Updated screen navigation to pass local stores instead of API client

#### **CharacterCreationAndSelection.cs**
- Accepts `ICharacterStore` instead of `DesktopApiClient`
- All character CRUD operations use local store
- Character data persists to disk immediately on create/update/delete

#### **MultiplayerLobby.cs**
- Accepts `ICharacterStore` instead of `DesktopApiClient`
- Characters loaded from local storage for multiplayer selection

## Data Persistence Flow

### On Game Start
1. `Game1` initializes `DesktopStorageClient`
2. `LocalGameSettingsStore.LoadAsync()` reads settings from disk
3. Character list is loaded on-demand when needed

### During Gameplay
- Settings are kept in memory cache via `LocalGameSettingsStore`
- Characters are loaded/saved through `ICharacterStore` interface

### On Game Exit
- `Game1.OnExiting()` calls `PersistGameSettingsOnExitAsync()`
- Cached settings are written to disk
- Game closes cleanly

### Character Operations
- **Create**: New character saved to disk immediately
- **Update**: Changes persisted to disk immediately
- **Delete**: Removed from disk immediately
- **Select**: Current character managed by `CharacterService`

## File Format Examples

### characters.json
```json
{
  "characters": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440000",
      "name": "Aragorn",
      "race": 1,
      "class": 0
    }
  ]
}
```

### settings.json
```json
{
  "dungeonTileSize": 40,
  "dungeonFullscreen": true,
  "playerSpeedPerSecond": 0.35,
  "dungeonScrollMargin": 480,
  "dungeonZoomMultiplier": 1.35
}
```

## Benefits

✅ **No API Dependency** - Game works entirely offline  
✅ **Instant Persistence** - No network latency  
✅ **User Privacy** - All data stored locally  
✅ **Easier Deployment** - No backend server required  
✅ **Better Performance** - File I/O faster than HTTP  
✅ **Easy Backup** - Users can backup AppData folder  

## Migration Notes

- Existing API-based code has been completely removed from Desktop project
- `DesktopApiClient` is no longer used (still exists in other projects)
- Thread safety is maintained with `SemaphoreSlim` gates
- All async operations properly support `CancellationToken`
- Settings are cached during gameplay for optimal performance

## Future Enhancements

Possible improvements:
- Encryption for sensitive data
- Cloud sync with fallback to local storage
- Multiple character profiles per user
- Automatic backups
- Data import/export tools
