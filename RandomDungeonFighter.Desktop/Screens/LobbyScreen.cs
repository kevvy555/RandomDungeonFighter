using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.Api;
using System;
using System.Threading.Tasks;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Core.Dungeon;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class LobbyScreen : IScreen
{
    private readonly DesktopApiClient _api;
    private readonly SpriteFont? _font;
    private readonly Action _startDungeon;

    private string _status = "Loading characters...";
    private Task? _loadTask;

    private CharactersDocument? _chars;
    private int _selectedIndex;

    private KeyboardState _prevKeyboard;

    public LobbyScreen(DesktopApiClient api, SpriteFont? font, Action startDungeon)
    {
        _api = api;
        _font = font;
        _startDungeon = startDungeon;

        StartLoad();
    }

    private void StartLoad()
    {
        _loadTask = Task.Run(async () =>
        {
            try
            {
                _chars = await _api.CharacterStore.GetAsync();
                _selectedIndex = 0;
                _status = _chars.Characters.Count == 0
                    ? "No characters found. Create one in the Blazor UI for now."
                    : "Select a character and press Enter to start.";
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

        if (WasPressed(k, Keys.R))
        {
            _status = "Retrying...";
            _chars = null;
            StartLoad();
        }

        if (_chars is not null && _chars.Characters.Count > 0)
        {
            if (WasPressed(k, Keys.Down))
                _selectedIndex = Math.Min(_selectedIndex + 1, _chars.Characters.Count - 1);

            if (WasPressed(k, Keys.Up))
                _selectedIndex = Math.Max(_selectedIndex - 1, 0);

            if (WasPressed(k, Keys.Enter))
            {
                var selected = _chars.Characters[_selectedIndex];
                DungeonSessionStore.StartNew(
                    selected.Id,
                    new DungeonSessionConfig(
                        Width: 64,
                        Height: 40,
                        Seed: Environment.TickCount,
                        PlayerSpeedTilesPerSecond: 6f));

                _startDungeon();
            }
        }

        _prevKeyboard = k;
    }

    private bool WasPressed(KeyboardState current, Keys key)
        => current.IsKeyDown(key) && !_prevKeyboard.IsKeyDown(key);

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        spriteBatch.Begin();

        spriteBatch.DrawString(_font, "Game Lobby", new Vector2(20, 20), Color.White);
        spriteBatch.DrawString(_font, _status, new Vector2(20, 52), Color.LightGray);

        spriteBatch.DrawString(_font, "Controls: Up/Down select, Enter start, R retry", new Vector2(20, 84), Color.Gray);

        var y = 130f;
        if (_chars is null)
        {
            spriteBatch.DrawString(_font, "Loading...", new Vector2(20, y), Color.White);
        }
        else if (_chars.Characters.Count == 0)
        {
            spriteBatch.DrawString(_font, "(empty)", new Vector2(20, y), Color.White);
        }
        else
        {
            for (var i = 0; i < _chars.Characters.Count; i++)
            {
                var c = _chars.Characters[i];
                var isSelected = i == _selectedIndex;
                var prefix = isSelected ? "> " : "  ";
                var color = isSelected ? Color.Yellow : Color.White;
                spriteBatch.DrawString(_font, $"{prefix}{c.Name}", new Vector2(20, y), color);
                y += 26;
            }
        }

        spriteBatch.End();
    }
}
