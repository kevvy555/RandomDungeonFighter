using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;

/// <summary>
/// Displayed when the player dies. Shows a "You Died" message and offers
/// a button to return to the main menu.
/// </summary>
public sealed class GameOverScene : BaseScene
{
    private readonly Action _returnToMenu;

    public GameOverScene(Action returnToMenu)
    {
        _returnToMenu = returnToMenu;
    }

    public override void Initialize()
    {
        base.Initialize();
        ClearColor = GameOverScenePolicy.BackgroundColor;
        AddRenderer(new DefaultRenderer());

        InitializeMenuScene(ClearColor);

        var table = new Table();
        table.SetFillParent(true);
        table.Center();

        var gameSkin = CustomSkinHelper.CreateGameSkin(Content);

        // "YOU DIED" heading
        if (Fonts.Count > 4)
        {
            var heading = new FancyLabel("YOU DIED", Fonts[4], Color.DarkRed, new Color(80, 0, 0), new Vector2(3f, 3f));
            table.Add(heading).SetPadBottom(40f);
            table.Row();
        }

        // Message
        if (Fonts.Count > 1)
        {
            var message = new FancyLabel("Your journey has ended...", Fonts[1], Color.Gray, new Color(40, 40, 40), new Vector2(2f, 2f));
            table.Add(message).SetPadBottom(60f);
            table.Row();
        }

        // Return to menu button
        {
            var btn = new AtlasTextButton("Return to Menu", gameSkin, enableChecked: false);
            btn.OnClicked += _ => _returnToMenu();
            table.Add(btn).SetMinWidth(300f).SetMinHeight(60f);
        }

        var canvas = CreateEntity("ui").AddComponent(new UICanvas());
        canvas.Stage.AddElement(table);
    }

    public override void Update()
    {
        base.Update();

        // Also allow Enter or Escape to return
        if (Nez.Input.IsKeyPressed(Keys.Enter) || Nez.Input.IsKeyPressed(Keys.Escape))
        {
            _returnToMenu();
        }
    }
}
