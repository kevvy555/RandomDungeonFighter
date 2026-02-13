using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.Api;
using RandomDungeonFighter.Desktop.UI;
using RandomDungeonFighter.Desktop.Input;
using System;
using System.Linq;
using System.Threading.Tasks;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Core.Dungeon;
using RandomDungeonFighter.Desktop.Networking;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class MultiplayerLobby : IScreen
{
    private readonly DesktopApiClient _api;
    private readonly SpriteFont? _font;
    private readonly Action<Guid> _startDungeonGeneration;
    private readonly RandomDungeonFighter.Desktop.Networking.MultiplayerManager _multiplayer;
    private readonly ControlDrawer _controlDrawer = new();
    private readonly KeyboardManager _keyboard = new();

    private string _status = "Loading characters...";
    private Task? _loadTask;

    private CharactersDocument? _chars;
    private int _selectedCharacterIndex;
    private Guid _selectedCharacterId;
    private string _selectedCharacterName = "Player";

    private MouseState _prevMouse;

    private int _selectedGameIndex;
    private Rectangle _startGameButtonRect;
    private Rectangle _backButtonRect;

    public MultiplayerLobby(DesktopApiClient api, SpriteFont? font, RandomDungeonFighter.Desktop.Networking.MultiplayerManager multiplayer, Action<Guid> startDungeonGeneration)
    {
        _api = api;
        _font = font;
        _startDungeonGeneration = startDungeonGeneration;
        _multiplayer = multiplayer;

        _multiplayer.StartDiscovery();

        StartLoad();
    }

    private void StartLoad()
    {
        _loadTask = Task.Run(async () =>
        {
            try
            {
                _chars = await _api.CharacterStore.GetAsync();
                _selectedCharacterIndex = 0;
                if (_chars.Characters.Count > 0)
                {
                    var selected = _chars.Characters[0];
                    _selectedCharacterId = selected.Id;
                    _selectedCharacterName = selected.Name;
                    _status = "Ready to play";
                }
                else
                {
                    _status = "No characters found. Create one in the Blazor UI.";
                }
            }
            catch (Exception ex)
            {
                _status = $"API error: {ex.Message}";
            }
        });
    }

    public void Update(GameTime gameTime)
    {
        var k = Keyboard.GetState();
        var mouse = Mouse.GetState();

        _keyboard.Update(k);

        if (_keyboard.WasPressed(k, Keys.R))
        {
            _status = "Retrying...";
            _chars = null;
            StartLoad();
        }

        _multiplayer.UpdateDiscoveredGames();

        // Character selection
        if (_chars is not null && _chars.Characters.Count > 0)
        {
            if (_keyboard.WasPressed(k, Keys.Down))
                _selectedCharacterIndex = Math.Min(_selectedCharacterIndex + 1, _chars.Characters.Count - 1);

            if (_keyboard.WasPressed(k, Keys.Up))
                _selectedCharacterIndex = Math.Max(_selectedCharacterIndex - 1, 0);

            var selected = _chars.Characters[_selectedCharacterIndex];
            _selectedCharacterId = selected.Id;
            _selectedCharacterName = selected.Name;
        }

        // Game selection
        if (_keyboard.WasPressed(k, Keys.OemOpenBrackets))
            _selectedGameIndex = Math.Max(_selectedGameIndex - 1, 0);

        if (_keyboard.WasPressed(k, Keys.OemCloseBrackets))
            _selectedGameIndex++;

        // Multiplayer actions
        if (_keyboard.WasPressed(k, Keys.H) && !_multiplayer.IsConnected)
        {
            _multiplayer.StartHosting(null, _selectedCharacterName, maxPlayers: 4);
        }

        if (_keyboard.WasPressed(k, Keys.J) && !_multiplayer.IsConnected)
        {
            var games = _multiplayer.AvailableGames.ToList();
            if (games.Count > 0)
            {
                _selectedGameIndex = Math.Clamp(_selectedGameIndex, 0, games.Count - 1);
                _ = _multiplayer.JoinGameAsync(games[_selectedGameIndex], _selectedCharacterName);
            }
        }

        if (_keyboard.WasPressed(k, Keys.L) && _multiplayer.IsConnected)
        {
            _multiplayer.LeaveGame();
        }

        // Button clicks
        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (_startGameButtonRect.Contains(mouse.Position))
            {
                _startDungeonGeneration(_selectedCharacterId);
            }

            if (_backButtonRect.Contains(mouse.Position))
            {
                // Back button would need a callback, for now just escape
            }
        }

        if (_keyboard.WasPressed(k, Keys.Escape))
        {
            // Back functionality would be handled by caller
        }

        _prevMouse = mouse;
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        var mouse = Mouse.GetState();
        var viewport = spriteBatch.GraphicsDevice.Viewport;

        spriteBatch.Begin();

        // Title and status
        _controlDrawer.DrawLabel(spriteBatch, _font, "Multiplayer Lobby", new Vector2(20, 20));
        _controlDrawer.DrawSubtitle(spriteBatch, _font, _status, new Vector2(20, 52));
        _controlDrawer.DrawSecondaryText(spriteBatch, _font, "Arrow keys to navigate, H host, J join, L leave, [/] select game", new Vector2(20, 84));

        // LEFT SIDE: Character Selection
        var charX = 20f;
        var charY = 130f;

        _controlDrawer.DrawTitle(spriteBatch, _font, "Select Character", new Vector2(charX, charY));
        charY += 28;

        if (_chars is null)
        {
            spriteBatch.DrawString(_font, "Loading...", new Vector2(charX, charY), Color.White);
        }
        else if (_chars.Characters.Count == 0)
        {
            _controlDrawer.DrawLabel(spriteBatch, _font, "(empty)", new Vector2(charX, charY));
        }
        else
        {
            for (var i = 0; i < _chars.Characters.Count; i++)
            {
                var c = _chars.Characters[i];
                var color = i == _selectedCharacterIndex ? Color.Yellow : Color.White;
                _controlDrawer.DrawText(spriteBatch, _font, $"> {c.Name}", new Vector2(charX, charY), color);
                charY += 24;
            }
        }

        // RIGHT SIDE: Lobby Info
        var lobbyX = 500f;
        var lobbyY = 130f;

        _controlDrawer.DrawTitle(spriteBatch, _font, "Available Games", new Vector2(lobbyX, lobbyY));
        lobbyY += 28;

        var games = _multiplayer.AvailableGames.ToList();
        if (games.Count == 0)
        {
            _controlDrawer.DrawSecondaryText(spriteBatch, _font, "(none)", new Vector2(lobbyX, lobbyY));
        }
        else
        {
            for (var i = 0; i < games.Count; i++)
            {
                var game = games[i];
                var selected = i == Math.Clamp(_selectedGameIndex, 0, games.Count - 1);
                var color = selected ? Color.Yellow : Color.LightGray;
                _controlDrawer.DrawText(spriteBatch, _font, $"> {game.HostName} ({game.PlayerCount}/{game.MaxPlayers})", new Vector2(lobbyX, lobbyY), color);
                lobbyY += 24;
            }
        }

        lobbyY += 20;
        _controlDrawer.DrawTitle(spriteBatch, _font, "Players", new Vector2(lobbyX, lobbyY));
        lobbyY += 28;
        foreach (var player in _multiplayer.Players)
        {
            _controlDrawer.DrawSubtitle(spriteBatch, _font, player.Name, new Vector2(lobbyX, lobbyY));
            lobbyY += 22;
        }

        // Bottom buttons
        var buttonPadding = 12;
        
        // Start Game button (center)
        var buttonText = "Configure & Start";
        var textSize = _font.MeasureString(buttonText);
        var buttonWidth = textSize.X + buttonPadding * 2;
        var buttonHeight = textSize.Y + buttonPadding * 2;
        var buttonX = (viewport.Width - buttonWidth) * 0.5f;
        var buttonY = viewport.Height - buttonHeight - 30;

        _startGameButtonRect = new Rectangle((int)buttonX, (int)buttonY, (int)buttonWidth, (int)buttonHeight);
        _controlDrawer.DrawButton(spriteBatch, _font, _startGameButtonRect, buttonText, mouse);

        spriteBatch.End();
    }
}
