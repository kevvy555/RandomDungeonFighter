using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class MultiplayerLobbyController
{
    private readonly ICharacterStore _characterStore;
    private readonly MultiplayerManager _multiplayer;

    private Task? _loadTask;
    private List<Character>? _characters;
    private readonly EntityId? _initialCharacter;

    public MultiplayerLobbyController(ICharacterStore characterStore, MultiplayerManager multiplayer, EntityId? initialCharacter = null)
    {
        _characterStore = characterStore;
        _multiplayer = multiplayer;
        _initialCharacter = initialCharacter;
        Status = "Loading characters...";
        _loadTask = LoadCharactersAsync();
    }

    public string Status { get; private set; }
    public IReadOnlyList<Character>? Characters => _characters;
    public Task? LoadTask => _loadTask;

    public EntityId SelectedCharacterId { get; private set; }
    public string SelectedCharacterName { get; private set; } = "Player";
    public int SelectedCharacterIndex { get; private set; }
    public int SelectedGameIndex { get; private set; }

    public IReadOnlyCollection<DiscoveredGame> AvailableGames => _multiplayer.AvailableGames;
    public IReadOnlyCollection<PlayerInfo> Players => _multiplayer.Players;
    public bool IsConnected => _multiplayer.IsConnected;
    public bool IsHosting => _multiplayer.IsHosting;
    public string? NetworkError => _multiplayer.LastError;
    public void StartDiscovery() => _multiplayer.StartDiscovery();

    public void RetryLoadCharacters()
    {
        Status = "Retrying...";
        _characters = null;
        _loadTask = LoadCharactersAsync();
    }

    public void UpdateDiscoveredGames()
    {
        _multiplayer.UpdateDiscoveredGames();
    }

    public void MoveCharacterSelection(int delta)
    {
        if (_characters is null || _characters.Count == 0)
            return;

        SelectedCharacterIndex = Math.Clamp(SelectedCharacterIndex + delta, 0, _characters.Count - 1);
        UpdateSelectedCharacter();
    }

    public void SelectCharacterAt(int index)
    {
        if (_characters is null || _characters.Count == 0)
            return;

        SelectedCharacterIndex = Math.Clamp(index, 0, _characters.Count - 1);
        UpdateSelectedCharacter();
    }

    public void MoveGameSelection(int delta)
    {
        var games = AvailableGames.ToList();
        if (games.Count == 0)
            return;

        SelectedGameIndex = Math.Clamp(SelectedGameIndex + delta, 0, games.Count - 1);
    }

    public void SelectGameAt(int index)
    {
        var games = AvailableGames.ToList();
        if (games.Count == 0)
            return;

        SelectedGameIndex = Math.Clamp(index, 0, games.Count - 1);
    }

    public void StartHosting(int maxPlayers = 4, bool physical = false)
    {
        EnsureCharacterSelected();
        _multiplayer.StartHosting(null!, SelectedCharacterName, maxPlayers: maxPlayers, physical: physical);
    }

    public async Task JoinSelectedGameAsync()
    {
        var games = AvailableGames.ToList();
        if (games.Count == 0)
            return;

        SelectedGameIndex = Math.Clamp(SelectedGameIndex, 0, games.Count - 1);
        await JoinGameAsync(games[SelectedGameIndex].GameId);
    }

    public async Task JoinGameAsync(Guid gameId, bool physical = false)
    {
        EnsureCharacterSelected();
        var game = AvailableGames.FirstOrDefault(g => g.GameId == gameId)
            ?? throw new InvalidOperationException("Selected lobby is no longer available.");
        await _multiplayer.JoinGameAsync(game, SelectedCharacterName, physical);
    }

    private void EnsureCharacterSelected()
    {
        if (_characters is null || !_characters.Any(c => c.Id == SelectedCharacterId && !c.IsDead))
            throw new InvalidOperationException("Select a living character first.");
    }

    public void LeaveGame()
    {
        _multiplayer.LeaveGame();
    }

    private async Task LoadCharactersAsync()
    {
        try
        {
            var doc = await _characterStore.GetAsync();
            _characters = doc.Characters.Select(dto => dto.ToDomain()).ToList();
            Status = _characters.Count > 0 ? "Ready" : "No characters found - create one in Character Selection";
            if (_initialCharacter is { } id)
            {
                var index = _characters.FindIndex(c => c.Id == id);
                if (index >= 0) SelectedCharacterIndex = index;
            }
            UpdateSelectedCharacter();
        }
        catch (Exception ex)
        {
            Status = $"Error loading characters: {ex.Message}";
            System.Diagnostics.Debug.WriteLine($"Error loading characters: {ex.Message}");
        }
    }

    private void UpdateSelectedCharacter()
    {
        if (_characters is null || _characters.Count == 0)
            return;

        SelectedCharacterIndex = Math.Clamp(SelectedCharacterIndex, 0, _characters.Count - 1);
        var selected = _characters[SelectedCharacterIndex];
        SelectedCharacterId = selected.Id;
        SelectedCharacterName = selected.Name;
    }
}
