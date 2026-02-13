using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.Api;
using RandomDungeonFighter.Desktop.UI;
using RandomDungeonFighter.Desktop.Input;
using System;
using System.Collections.Generic;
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
    private readonly MouseManager _mouse = new();

    private string _status = "Loading characters...";
    private Task? _loadTask;

    private CharactersDocument? _chars;
    private int _selectedCharacterIndex;
    private Guid _selectedCharacterId;
    private string _selectedCharacterName = "Player";

    private int _selectedGameIndex;
    private Rectangle _startGameButtonRect;

    // ListBox rectangles for click detection
    private List<Rectangle> _characterItemRects = new();
    private List<Rectangle> _gameItemRects = new();
    
    // Action button rectangles
    private Rectangle _characterUpButtonRect;
    private Rectangle _characterDownButtonRect;
    private Rectangle _gameUpButtonRect;
    private Rectangle _gameDownButtonRect;
    private Rectangle _hostButtonRect;
    private Rectangle _joinButtonRect;
    private Rectangle _leaveButtonRect;
    private Rectangle _retryButtonRect;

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
        _mouse.Update(mouse);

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

            // Mouse click on character list
            if (_mouse.WasClicked(mouse))
            {
                for (var i = 0; i < _characterItemRects.Count; i++)
                {
                    if (_characterItemRects[i].Contains(mouse.Position))
                    {
                        _selectedCharacterIndex = i;
                        break;
                    }
                }
            }

            var selected = _chars.Characters[_selectedCharacterIndex];
            _selectedCharacterId = selected.Id;
            _selectedCharacterName = selected.Name;
        }

        // Game selection
        if (_keyboard.WasPressed(k, Keys.OemOpenBrackets))
            _selectedGameIndex = Math.Max(_selectedGameIndex - 1, 0);

        if (_keyboard.WasPressed(k, Keys.OemCloseBrackets))
            _selectedGameIndex++;

        // Mouse click on game list
        if (_mouse.WasClicked(mouse))
        {
            for (var i = 0; i < _gameItemRects.Count; i++)
            {
                if (_gameItemRects[i].Contains(mouse.Position))
                {
                    _selectedGameIndex = i;
                    break;
                }
            }
        }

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
        if (_mouse.WasClicked(mouse))
        {
            if (_startGameButtonRect.Contains(mouse.Position))
            {
                _startDungeonGeneration(_selectedCharacterId);
            }
        }

        if (_keyboard.WasPressed(k, Keys.Escape))
        {
            // Back functionality would be handled by caller
        }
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
            var characterNames = _chars.Characters.Select(c => c.Name).ToList();
            _characterItemRects = _controlDrawer.DrawListBox(spriteBatch, _font, characterNames, _selectedCharacterIndex, new Vector2(charX, charY));
            
            // Draw character navigation buttons
            var charListEndY = charY + (_characterItemRects.Count * 24);
            var buttonSize = 30;
            var buttonSpacing = 10;
            
            _characterUpButtonRect = new Rectangle((int)charX, (int)(charListEndY + buttonSpacing), buttonSize, buttonSize);
            _controlDrawer.DrawButton(spriteBatch, _font, _characterUpButtonRect, "▲", mouse);
            
            if (_mouse.WasClicked(mouse) && _characterUpButtonRect.Contains(mouse.Position))
                _selectedCharacterIndex = Math.Max(_selectedCharacterIndex - 1, 0);
            
            _characterDownButtonRect = new Rectangle((int)(charX + buttonSize + buttonSpacing), (int)(charListEndY + buttonSpacing), buttonSize, buttonSize);
            _controlDrawer.DrawButton(spriteBatch, _font, _characterDownButtonRect, "▼", mouse);
            
            if (_mouse.WasClicked(mouse) && _characterDownButtonRect.Contains(mouse.Position))
                _selectedCharacterIndex = Math.Min(_selectedCharacterIndex + 1, _chars.Characters.Count - 1);
            
            var selected = _chars.Characters[_selectedCharacterIndex];
            _selectedCharacterId = selected.Id;
            _selectedCharacterName = selected.Name;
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
            _gameItemRects.Clear();
        }
        else
        {
            var gameNames = games.Select(g => $"{g.HostName} ({g.PlayerCount}/{g.MaxPlayers})").ToList();
            _gameItemRects = _controlDrawer.DrawListBox(spriteBatch, _font, gameNames, 
                Math.Clamp(_selectedGameIndex, 0, games.Count - 1), new Vector2(lobbyX, lobbyY));
            
            // Draw game navigation buttons
            var gameListEndY = lobbyY + (_gameItemRects.Count * 24);
            var buttonSize = 30;
            var buttonSpacing = 10;
            
            _gameUpButtonRect = new Rectangle((int)lobbyX, (int)(gameListEndY + buttonSpacing), buttonSize, buttonSize);
            _controlDrawer.DrawButton(spriteBatch, _font, _gameUpButtonRect, "◀", mouse);
            
            if (_mouse.WasClicked(mouse) && _gameUpButtonRect.Contains(mouse.Position))
                _selectedGameIndex = Math.Max(_selectedGameIndex - 1, 0);
            
            _gameDownButtonRect = new Rectangle((int)(lobbyX + buttonSize + buttonSpacing), (int)(gameListEndY + buttonSpacing), buttonSize, buttonSize);
            _controlDrawer.DrawButton(spriteBatch, _font, _gameDownButtonRect, "▶", mouse);
            
            if (_mouse.WasClicked(mouse) && _gameDownButtonRect.Contains(mouse.Position))
                _selectedGameIndex = Math.Min(_selectedGameIndex + 1, games.Count - 1);
        }

        var playerListY = games.Count > 0 ? lobbyY + (games.Count * 24) + 60 : lobbyY + 20;
        _controlDrawer.DrawTitle(spriteBatch, _font, "Players", new Vector2(lobbyX, playerListY));
        playerListY += 28;
        foreach (var player in _multiplayer.Players)
        {
            _controlDrawer.DrawSubtitle(spriteBatch, _font, player.Name, new Vector2(lobbyX, playerListY));
            playerListY += 22;
        }
        
        // Multiplayer action buttons
        var actionButtonY = viewport.Height - 100;
        var actionButtonX = 500f;
        var actionButtonWidth = 100;
        var actionButtonHeight = 40;
        var actionButtonSpacing = 15;
        
        // Host button
        _hostButtonRect = new Rectangle((int)actionButtonX, (int)actionButtonY, actionButtonWidth, actionButtonHeight);
        var hostEnabled = !_multiplayer.IsConnected;
        var hostColor = hostEnabled ? Color.White : Color.Gray;
        _controlDrawer.DrawButton(spriteBatch, _font, _hostButtonRect, "Host Game", mouse);
        
        if (_mouse.WasClicked(mouse) && _hostButtonRect.Contains(mouse.Position) && hostEnabled)
        {
            _multiplayer.StartHosting(null, _selectedCharacterName, maxPlayers: 4);
        }
        
        // Join button
        _joinButtonRect = new Rectangle((int)(actionButtonX + actionButtonWidth + actionButtonSpacing), (int)actionButtonY, actionButtonWidth, actionButtonHeight);
        var joinEnabled = !_multiplayer.IsConnected && games.Count > 0;
        _controlDrawer.DrawButton(spriteBatch, _font, _joinButtonRect, "Join Game", mouse);
        
        if (_mouse.WasClicked(mouse) && _joinButtonRect.Contains(mouse.Position) && joinEnabled)
        {
            _selectedGameIndex = Math.Clamp(_selectedGameIndex, 0, games.Count - 1);
            _ = _multiplayer.JoinGameAsync(games[_selectedGameIndex], _selectedCharacterName);
        }
        
        // Leave button
        _leaveButtonRect = new Rectangle((int)(actionButtonX + (actionButtonWidth + actionButtonSpacing) * 2), (int)actionButtonY, actionButtonWidth, actionButtonHeight);
        var leaveEnabled = _multiplayer.IsConnected;
        _controlDrawer.DrawButton(spriteBatch, _font, _leaveButtonRect, "Leave Game", mouse);
        
        if (_mouse.WasClicked(mouse) && _leaveButtonRect.Contains(mouse.Position) && leaveEnabled)
        {
            _multiplayer.LeaveGame();
        }

        // Bottom buttons
        var buttonPadding = 12;
        
        // Start Game button (center)
        var buttonText = "Configure & Start";
        var textSize = _font.MeasureString(buttonText);
        var buttonWidthCenter = textSize.X + buttonPadding * 2;
        var buttonHeightCenter = textSize.Y + buttonPadding * 2;
        var buttonXCenter = (viewport.Width - buttonWidthCenter) * 0.5f;
        var buttonYCenter = viewport.Height - buttonHeightCenter - 30;

        _startGameButtonRect = new Rectangle((int)buttonXCenter, (int)buttonYCenter, (int)buttonWidthCenter, (int)buttonHeightCenter);
        _controlDrawer.DrawButton(spriteBatch, _font, _startGameButtonRect, buttonText, mouse);

        spriteBatch.End();
    }
}
