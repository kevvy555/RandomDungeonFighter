using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Native LAN lobby. Existing Core controller owns selection and networking.</summary>
public sealed class MultiplayerLobbyScreen
{
    private readonly MultiplayerLobbyController _controller;
    private readonly Action<EntityId> _select;
    private readonly Action<EntityId> _configure;
    private readonly ItemList _characters = new();
    private readonly ItemList _games = new();
    private readonly ItemList _players = new();
    private readonly Label _status = GameControls.Text("", 14, GameTheme.Muted);
    private readonly Button _host, _join, _leave, _start, _retry, _back;
    private Guid[] _gameIds = Array.Empty<Guid>();
    private string[] _gameRows = Array.Empty<string>();
    private string[] _playerRows = Array.Empty<string>();
    private IReadOnlyList<RandomDungeonFighter.CoreGameEngine.Models.Character>? _characterRows;
    private Guid? _selectedGame;
    private Task? _pending;
    private string? _error;
    public Control Root { get; }

    public MultiplayerLobbyScreen(MultiplayerLobbyController controller, Action<EntityId> select,
        Action<EntityId> configure, Action back)
    {
        _controller = controller;
        _select = select;
        _configure = configure;
        var root = new MarginContainer();
        Root = root;
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            root.AddThemeConstantOverride("margin_" + side, 24);
        var stack = GameControls.Stack();
        root.AddChild(stack);
        stack.AddChild(GameControls.Text("Multiplayer lobby", 32));
        stack.AddChild(GameControls.Text("Select a living character, then host or join a LAN game."));
        stack.AddChild(_status);
        var columns = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        stack.AddChild(columns);
        var left = GameControls.Card(columns);
        left.AddChild(GameControls.Text("Characters", 20, GameTheme.Gold));
        AddList(left, _characters);
        _characters.ItemSelected += index =>
        {
            if (_controller.IsConnected || _pending is not null) return;
            _controller.SelectCharacterAt((int)index);
            _select(_controller.SelectedCharacterId);
            UpdateButtons();
        };
        _retry = GameControls.ActionButton("Retry loading characters", () =>
        {
            _controller.RetryLoadCharacters();
            _error = null;
        });
        left.AddChild(_retry);
        var right = GameControls.Card(columns);
        right.AddChild(GameControls.Text("Available LAN games", 20, GameTheme.Gold));
        AddList(right, _games);
        _games.ItemSelected += index =>
        {
            if (index >= 0 && index < _gameIds.Length) _selectedGame = _gameIds[(int)index];
            UpdateButtons();
        };
        right.AddChild(GameControls.Text("Connected players", 20, GameTheme.Gold));
        AddList(right, _players);

        var actions = new HBoxContainer();
        stack.AddChild(actions);
        _host = GameControls.ActionButton("Host game", Host);
        _join = GameControls.ActionButton("Join game", Join);
        _leave = GameControls.ActionButton("Leave game", Leave);
        _start = GameControls.ActionButton("Configure & start", () => _configure(_controller.SelectedCharacterId));
        _back = GameControls.ActionButton("Back", () => { _controller.LeaveGame(); back(); });
        foreach (var button in new[] { _back, _host, _join, _leave, _start }) actions.AddChild(button);
        var poll = new Godot.Timer { Autostart = true, WaitTime = .25 };
        root.AddChild(poll);
        poll.Timeout += Refresh;
        Discover();
        Refresh();
    }

    private static void AddList(VBoxContainer parent, ItemList list)
    {
        list.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        list.CustomMinimumSize = new Vector2(0, 100);
        parent.AddChild(list);
    }

    private void Discover()
    {
        try { if (!_controller.IsConnected) _controller.StartDiscovery(); }
        catch (Exception error) { _error = error.Message; }
    }

    private void Host()
    {
        try
        {
            _error = null;
            _select(_controller.SelectedCharacterId);
            _controller.StartHosting(physical: true);
        }
        catch (Exception error) { _error = error.Message; Discover(); }
        Refresh();
    }

    private void Join()
    {
        if (_selectedGame is not { } id || _pending is not null) return;
        _error = null;
        _select(_controller.SelectedCharacterId);
        _pending = _controller.JoinGameAsync(id, physical: true);
        UpdateButtons();
    }

    private void Leave()
    {
        _controller.LeaveGame();
        _error = null;
        _pending = null;
        Discover();
        Refresh();
    }

    private void Refresh()
    {
        if (_pending is { IsCompleted: true } task)
        {
            _pending = null;
            if (!task.IsCompletedSuccessfully)
            {
                _error = task.Exception?.GetBaseException().Message ?? "Join cancelled.";
                Discover();
            }
        }
        _controller.UpdateDiscoveredGames();
        var characters = _controller.Characters;
        if (!ReferenceEquals(_characterRows, characters))
        {
            _characterRows = characters;
            _characters.Clear();
            if (characters is not null)
            {
                foreach (var character in characters)
                {
                    var index = _characters.ItemCount;
                    _characters.AddItem($"{character.Name} ({character.Race} {character.Class})" +
                        (character.IsDead ? " - dead" : ""));
                    _characters.SetItemDisabled(index, character.IsDead);
                }
                if (characters.Count > 0)
                {
                    _characters.Select(_controller.SelectedCharacterIndex);
                    _select(_controller.SelectedCharacterId);
                }
            }
        }
        var games = _controller.AvailableGames.Where(g => g.ProtocolVersion == DiscoveryAnnouncement.PhysicalProtocol).ToArray();
        var ids = games.Select(g => g.GameId).ToArray();
        var rows = games.Select(g => $"{g.HostName} ({g.PlayerCount}/{g.MaxPlayers})").ToArray();
        if (!_gameIds.SequenceEqual(ids) || !_gameRows.SequenceEqual(rows))
        {
            _gameIds = ids;
            _gameRows = rows;
            _games.Clear();
            foreach (var row in rows) _games.AddItem(row);
            var selected = _selectedGame is { } id ? Array.IndexOf(ids, id) : -1;
            if (selected < 0) _selectedGame = null;
            else _games.Select(selected);
        }
        var players = _controller.Players.OrderBy(p => p.PlayerId).Select(p => p.Name).ToArray();
        if (!_playerRows.SequenceEqual(players))
        {
            _playerRows = players;
            _players.Clear();
            foreach (var player in players) _players.AddItem(player);
        }
        _status.Text = _error ?? _controller.NetworkError ?? (_pending is not null ? "Joining..." :
            _controller.IsHosting ? "Hosting - configure and start when ready." :
            _controller.IsConnected ? "Connected - waiting for host to start." : _controller.Status);
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var selected = _controller.Characters?.Any(c => c.Id == _controller.SelectedCharacterId && !c.IsDead) == true;
        var busy = _pending is not null;
        _host.Disabled = busy || !selected || _controller.IsConnected;
        _join.Disabled = busy || !selected || _controller.IsConnected || _selectedGame is null;
        _leave.Disabled = !_controller.IsConnected && !busy;
        _start.Disabled = busy || !selected || !_controller.IsHosting;
        _retry.Disabled = busy || _controller.IsConnected || _controller.LoadTask?.IsCompleted != true;
        _characters.MouseFilter = busy || _controller.IsConnected ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop;
        _characters.FocusMode = busy || _controller.IsConnected ? Control.FocusModeEnum.None : Control.FocusModeEnum.All;
    }
}
