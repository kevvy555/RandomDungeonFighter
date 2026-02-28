using System;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Services;

/// <summary>
/// Coordinates saving all game subsystems to disk in a single "Save Game" operation.
/// Handles: character progress, crafted items, part library, and game definitions.
/// Dungeon session persistence is not yet supported.
/// </summary>
public sealed class GameSaveService
{
    private readonly CharacterService _characterService;
    private readonly GameDefinitionsStorage? _definitionsStorage;
    private readonly GameDefinitionsDocument? _definitionsDocument;

    public GameSaveService(
        CharacterService characterService,
        GameDefinitionsStorage? definitionsStorage = null,
        GameDefinitionsDocument? definitionsDocument = null)
    {
        _characterService = characterService;
        _definitionsStorage = definitionsStorage;
        _definitionsDocument = definitionsDocument;
    }

    /// <summary>
    /// Saves all game state to disk. Returns a summary of what was saved.
    /// </summary>
    public async Task<SaveResult> SaveAllAsync(CancellationToken cancellationToken = default)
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

        result.Success = result.Errors.Count == 0;
        System.Diagnostics.Debug.WriteLine($"GameSaveService: Save complete. Success={result.Success}");
        return result;
    }
}

public sealed class SaveResult
{
    public bool Success { get; set; }
    public bool CharacterSaved { get; set; }
    public bool ItemsSaved { get; set; }
    public bool DefinitionsSaved { get; set; }
    public bool PartsSaved { get; set; }
    public System.Collections.Generic.List<string> Errors { get; } = new();
}
