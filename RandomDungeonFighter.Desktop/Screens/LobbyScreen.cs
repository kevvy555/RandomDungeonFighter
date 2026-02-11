using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.Api;
using System;
using System.Threading.Tasks;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class LobbyScreen : IScreen
{
    private readonly DesktopApiClient _api;
    private readonly SpriteFont? _font;

    private string _status = "Connecting...";
    private Task? _loadTask;

    public LobbyScreen(DesktopApiClient api, SpriteFont? font)
    {
        _api = api;
        _font = font;

        StartLoad();
    }

    private void StartLoad()
    {
        _loadTask = Task.Run(async () =>
        {
            try
            {
                var charsDoc = await _api.CharacterStore.GetAsync();
                _status = $"API OK. Characters: {charsDoc.Characters.Count}";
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
        if (k.IsKeyDown(Keys.R))
        {
            _status = "Retrying...";
            StartLoad();
        }
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        spriteBatch.Begin();
        spriteBatch.DrawString(_font, "Lobby", new Vector2(20, 20), Color.White);
        spriteBatch.DrawString(_font, _status, new Vector2(20, 60), Color.White);
        spriteBatch.DrawString(_font, "Press R to retry", new Vector2(20, 100), Color.Gray);
        spriteBatch.End();
    }
}
