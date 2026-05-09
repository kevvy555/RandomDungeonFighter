using System;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;

using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
namespace RandomDungeonFighter.CoreGameEngine.Services.Persistence;

/// <summary>
/// Coordinates saving all game subsystems to disk in a single "Save Game" operation.
/// Handles: character progress, crafted items, part library, game definitions,
/// and optionally the full dungeon/spatial session state.
/// </summary>
public sealed class GameSaveService
{
    private readonly CharacterService _characterService;
    private readonly GameDefinitionsStorage? _definitionsStorage;
    private readonly GameDefinitionsDocument? _definitionsDocument;
    private readonly GameTimeService? _gameTimeService;

    /// <summary>
    /// Delegate used to persist the save-game document to storage.
    /// Injected at construction so the service stays storage-agnostic.
    /// </summary>
    private readonly Func<SaveGameDocument, CancellationToken, Task>? _saveSaveGame;

    /// <summary>
    /// Optional delegate for writing the split session document (savegame-session.json).
    /// When provided alongside <see cref="_saveWorldDocument"/>, the split-file path is used.
    /// </summary>
    private readonly Func<SessionSaveDocument, CancellationToken, Task>? _saveSessionDocument;

    /// <summary>
    /// Optional delegate for writing the split world document (savegame-world.json).
    /// </summary>
    private readonly Func<WorldSaveDocument, CancellationToken, Task>? _saveWorldDocument;

    public GameSaveService(
        CharacterService characterService,
        GameDefinitionsStorage? definitionsStorage = null,
        GameDefinitionsDocument? definitionsDocument = null,
        Func<SaveGameDocument, CancellationToken, Task>? saveSaveGame = null,
        GameTimeService? gameTimeService = null,
        Func<SessionSaveDocument, CancellationToken, Task>? saveSessionDocument = null,
        Func<WorldSaveDocument, CancellationToken, Task>? saveWorldDocument = null)
    {
        _characterService = characterService;
        _definitionsStorage = definitionsStorage;
        _definitionsDocument = definitionsDocument;
        _saveSaveGame = saveSaveGame;
        _gameTimeService = gameTimeService;
        _saveSessionDocument = saveSessionDocument;
        _saveWorldDocument = saveWorldDocument;
    }

    /// <summary>
    /// Saves all game state to disk. When a <paramref name="session"/> is supplied
    /// the full spatial/dungeon state is also persisted.
    /// </summary>
    public async Task<SaveResult> SaveAllAsync(GameSession? session = null, CancellationToken cancellationToken = default)
    {
        var result = new SaveResult();

        // 1. Save current character progress
        try
        {
            await _characterService.SaveCurrentCharacterAsync(cancellationToken);
            result.CharacterSaved = _characterService.CurrentCharacter != null;
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Character save failed: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"GameSaveService: Character save failed: {ex.Message}");
        }

        // 2. Flush items (auto-persisted on change, but flush to be safe)
        try
        {
            _characterService.ItemStorage.FlushToDisk();
            result.ItemsSaved = true;
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Items save failed: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"GameSaveService: Items save failed: {ex.Message}");
        }

        // 3. Save definitions (if modified at runtime)
        try
        {
            if (_definitionsStorage != null && _definitionsDocument != null)
            {
                _definitionsStorage.Save(_definitionsDocument);
                result.DefinitionsSaved = true;
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Definitions save failed: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"GameSaveService: Definitions save failed: {ex.Message}");
        }

        // Parts are saved immediately on edit via StubPartDefinitionService,
        // so no explicit flush is needed here.
        result.PartsSaved = true;

        // 4. Save session state (spatial + dig states)
        if (session?.Spatial != null && (_saveSaveGame != null || (_saveSessionDocument != null && _saveWorldDocument != null)))
        {
            try
            {
                if (_saveSessionDocument != null && _saveWorldDocument != null)
                {
                    // Split-file path (preferred)
                    var sessionDoc = SaveGameSerializer.ToSessionDocument(session);
                    var worldDoc = SaveGameSerializer.ToWorldDocument(session);

                    if (_gameTimeService != null)
                        sessionDoc.TotalGameSeconds = _gameTimeService.TotalGameSeconds;

                    await _saveSessionDocument(sessionDoc, cancellationToken);
                    await _saveWorldDocument(worldDoc, cancellationToken);
                }
                else
                {
                    // Legacy single-file path
                    var doc = SaveGameSerializer.ToDocument(session);

                    if (_gameTimeService != null)
                        doc.TotalGameSeconds = _gameTimeService.TotalGameSeconds;

                    await _saveSaveGame!(doc, cancellationToken);
                }

                result.SessionSaved = true;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Session save failed: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"GameSaveService: Session save failed: {ex.Message}");
            }
        }

        result.Success = result.Errors.Count == 0;
        System.Diagnostics.Debug.WriteLine($"GameSaveService: Save complete. Success={result.Success}");
        return result;
    }

    /// <summary>
    /// Restores accumulated game time from a loaded save document.
    /// Call after <see cref="SaveGameSerializer.FromDocument"/> to resume the game clock.
    /// </summary>
    public void RestoreGameTime(SaveGameDocument document)
    {
        if (_gameTimeService != null && document != null)
            _gameTimeService.TotalGameSeconds = document.TotalGameSeconds;
    }

    /// <summary>
    /// Restores accumulated game time from a split session document.
    /// </summary>
    public void RestoreGameTime(SessionSaveDocument document)
    {
        if (_gameTimeService != null && document != null)
            _gameTimeService.TotalGameSeconds = document.TotalGameSeconds;
    }
}

public sealed class SaveResult
{
    public bool Success { get; set; }
    public bool CharacterSaved { get; set; }
    public bool ItemsSaved { get; set; }
    public bool DefinitionsSaved { get; set; }
    public bool PartsSaved { get; set; }
    public bool SessionSaved { get; set; }
    public System.Collections.Generic.List<string> Errors { get; } = new();
}
