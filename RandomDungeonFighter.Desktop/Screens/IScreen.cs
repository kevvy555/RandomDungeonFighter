using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RandomDungeonFighter.Desktop.Screens;

public interface IScreen
{
    void Update(GameTime gameTime);

    void Draw(GameTime gameTime, SpriteBatch spriteBatch);
}
