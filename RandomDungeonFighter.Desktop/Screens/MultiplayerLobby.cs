using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.Input;
using RandomDungeonFighter.Desktop.UI;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Input;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class MultiplayerLobby : IScreen
{
    private readonly SpriteFont? _font;
    private readonly Action<EntityId> _startDungeonGeneration;
    private readonly MultiplayerLobbyController _controller;
    private readonly ControlDrawer _controlDrawer = new();
    private readonly MouseManager _mouse = new();
    private readonly DesktopInputActionSource _input = new();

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

    public MultiplayerLobby(ICharacterStore characterStore, SpriteFont? font, MultiplayerManager multiplayer, Action<EntityId> startDungeonGeneration)
    {
        _font = font;
        _startDungeonGeneration = startDungeonGeneration;
        _controller = new MultiplayerLobbyController(characterStore, multiplayer);
    }

    public void Update(GameTime gameTime)
    {
        var mouse = Mouse.GetState();

        _input.Update();
        _mouse.Update(mouse);

        if (_input.WasPressed(InputAction.Retry))
        {
            _controller.RetryLoadCharacters();
        }

        _controller.UpdateDiscoveredGames();

        // Character selection
        if (_controller.Characters is not null && _controller.Characters.Characters.Count > 0)
        {
            if (_input.WasPressed(InputAction.MenuDown))
                _controller.MoveCharacterSelection(1);

            if (_input.WasPressed(InputAction.MenuUp))
                _controller.MoveCharacterSelection(-1);

            // Mouse click on character list
            if (_mouse.WasClicked(mouse))
            {
                for (var i = 0; i < _characterItemRects.Count; i++)
                {
                    if (_characterItemRects[i].Contains(mouse.Position))
                    {
                        _controller.SelectCharacterAt(i);
                        break;
                    }
                }
            }
        }

        // Game selection
        if (_input.WasPressed(InputAction.MenuLeft))
            _controller.MoveGameSelection(-1);

        if (_input.WasPressed(InputAction.MenuRight))
            _controller.MoveGameSelection(1);

        // Mouse click on game list
        if (_mouse.WasClicked(mouse))
        {
            for (var i = 0; i < _gameItemRects.Count; i++)
            {
                if (_gameItemRects[i].Contains(mouse.Position))
                {
                    _controller.SelectGameAt(i);
                    break;
                }
            }
        }

        // Multiplayer actions
        if (_input.WasPressed(InputAction.HostGame) && !_controller.IsConnected)
        {
            _controller.StartHosting(maxPlayers: 4);
        }

        if (_input.WasPressed(InputAction.JoinGame) && !_controller.IsConnected)
        {
            _ = _controller.JoinSelectedGameAsync();
        }

        if (_input.WasPressed(InputAction.LeaveGame) && _controller.IsConnected)
        {
            _controller.LeaveGame();
        }

        // Button clicks
        if (_mouse.WasClicked(mouse))
        {
            if (_startGameButtonRect.Contains(mouse.Position))
            {
                _startDungeonGeneration(_controller.SelectedCharacterId);
            }
        }

        if (_input.WasPressed(InputAction.Cancel))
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
        _controlDrawer.DrawSubtitle(spriteBatch, _font, _controller.Status, new Vector2(20, 52));
        _controlDrawer.DrawSecondaryText(spriteBatch, _font, "Arrow keys to navigate, H host, J join, L leave, [/] select game", new Vector2(20, 84));

        // LEFT SIDE: Character Selection
        var charX = 20f;
        var charY = 130f;

        _controlDrawer.DrawTitle(spriteBatch, _font, "Select Character", new Vector2(charX, charY));
        charY += 28;

        if (_controller.Characters is null)
        {
            spriteBatch.DrawString(_font, "Loading...", new Vector2(charX, charY), Color.White);
        }
        else if (_controller.Characters.Characters.Count == 0)
        {
            _controlDrawer.DrawLabel(spriteBatch, _font, "(empty)", new Vector2(charX, charY));
        }
        else
        {
            var characterNames = _controller.Characters.Characters.Select(c => c.Name).ToList();
            _characterItemRects = _controlDrawer.DrawListBox(spriteBatch, _font, characterNames, _controller.SelectedCharacterIndex, new Vector2(charX, charY));
            
            // Draw character navigation buttons
            var charListEndY = charY + (_characterItemRects.Count * 24);
            var buttonSize = 30;
            var buttonSpacing = 10;
            
            _characterUpButtonRect = new Rectangle((int)charX, (int)(charListEndY + buttonSpacing), buttonSize, buttonSize);
            _controlDrawer.DrawButton(spriteBatch, _font, _characterUpButtonRect, "▲", mouse);
            
            if (_mouse.WasClicked(mouse) && _characterUpButtonRect.Contains(mouse.Position))
                _controller.MoveCharacterSelection(-1);
            
            _characterDownButtonRect = new Rectangle((int)(charX + buttonSize + buttonSpacing), (int)(charListEndY + buttonSpacing), buttonSize, buttonSize);
            _controlDrawer.DrawButton(spriteBatch, _font, _characterDownButtonRect, "▼", mouse);
            
            if (_mouse.WasClicked(mouse) && _characterDownButtonRect.Contains(mouse.Position))
                _controller.MoveCharacterSelection(1);
        }

        // RIGHT SIDE: Lobby Info
        var lobbyX = 500f;
        var lobbyY = 130f;

        _controlDrawer.DrawTitle(spriteBatch, _font, "Available Games", new Vector2(lobbyX, lobbyY));
        lobbyY += 28;

        var games = _controller.AvailableGames.ToList();
        if (games.Count == 0)
        {
            _controlDrawer.DrawSecondaryText(spriteBatch, _font, "(none)", new Vector2(lobbyX, lobbyY));
            _gameItemRects.Clear();
        }
        else
        {
            var gameNames = games.Select(g => $"{g.HostName} ({g.PlayerCount}/{g.MaxPlayers})").ToList();
            _gameItemRects = _controlDrawer.DrawListBox(spriteBatch, _font, gameNames, 
                Math.Clamp(_controller.SelectedGameIndex, 0, games.Count - 1), new Vector2(lobbyX, lobbyY));
            
            // Draw game navigation buttons
            var gameListEndY = lobbyY + (_gameItemRects.Count * 24);
            var buttonSize = 30;
            var buttonSpacing = 10;
            
            _gameUpButtonRect = new Rectangle((int)lobbyX, (int)(gameListEndY + buttonSpacing), buttonSize, buttonSize);
            _controlDrawer.DrawButton(spriteBatch, _font, _gameUpButtonRect, "◀", mouse);
            
            if (_mouse.WasClicked(mouse) && _gameUpButtonRect.Contains(mouse.Position))
                _controller.MoveGameSelection(-1);
            
            _gameDownButtonRect = new Rectangle((int)(lobbyX + buttonSize + buttonSpacing), (int)(gameListEndY + buttonSpacing), buttonSize, buttonSize);
            _controlDrawer.DrawButton(spriteBatch, _font, _gameDownButtonRect, "▶", mouse);
            
            if (_mouse.WasClicked(mouse) && _gameDownButtonRect.Contains(mouse.Position))
                _controller.MoveGameSelection(1);
        }

        var playerListY = games.Count > 0 ? lobbyY + (games.Count * 24) + 60 : lobbyY + 20;
        _controlDrawer.DrawTitle(spriteBatch, _font, "Players", new Vector2(lobbyX, playerListY));
        playerListY += 28;
        foreach (var player in _controller.Players)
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
        var hostEnabled = !_controller.IsConnected;
        var hostColor = hostEnabled ? Color.White : Color.Gray;
        _controlDrawer.DrawButton(spriteBatch, _font, _hostButtonRect, "Host Game", mouse);
        
        if (_mouse.WasClicked(mouse) && _hostButtonRect.Contains(mouse.Position) && hostEnabled)
        {
            _controller.StartHosting(maxPlayers: 4);
        }
        
        // Join button
        _joinButtonRect = new Rectangle((int)(actionButtonX + actionButtonWidth + actionButtonSpacing), (int)actionButtonY, actionButtonWidth, actionButtonHeight);
        var joinEnabled = !_controller.IsConnected && games.Count > 0;
        _controlDrawer.DrawButton(spriteBatch, _font, _joinButtonRect, "Join Game", mouse);
        
        if (_mouse.WasClicked(mouse) && _joinButtonRect.Contains(mouse.Position) && joinEnabled)
        {
            _ = _controller.JoinSelectedGameAsync();
        }
        
        // Leave button
        _leaveButtonRect = new Rectangle((int)(actionButtonX + (actionButtonWidth + actionButtonSpacing) * 2), (int)actionButtonY, actionButtonWidth, actionButtonHeight);
        var leaveEnabled = _controller.IsConnected;
        _controlDrawer.DrawButton(spriteBatch, _font, _leaveButtonRect, "Leave Game", mouse);
        
        if (_mouse.WasClicked(mouse) && _leaveButtonRect.Contains(mouse.Position) && leaveEnabled)
        {
            _controller.LeaveGame();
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
