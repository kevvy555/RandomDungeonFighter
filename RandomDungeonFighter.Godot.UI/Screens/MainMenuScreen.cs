using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public static class MainMenuScreen
{
    public static Control Create(GameFlowController flow, string? characterName,
        Action? resume, Action quit)
    {
        var root = new CenterContainer();
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = GameControls.Card(root);
        card.CustomMinimumSize = new Vector2(360, 0);
        card.AddChild(GameControls.Text("RANDOM DUNGEON FIGHTER", 14, GameTheme.Gold));
        card.AddChild(GameControls.Text("Main menu", 32));
        card.AddChild(GameControls.Text(characterName is null
            ? "No current character" : $"Current character: {characterName}", 16, GameTheme.Muted));
        if (resume is not null)
            card.AddChild(GameControls.ActionButton("Continue", resume));
        var start = GameControls.ActionButton("New Single Player Game",
            characterName is null ? flow.GoToCharacterSelection : flow.StartSinglePlayer);
        card.AddChild(start);
        card.AddChild(GameControls.ActionButton("New Multiplayer Game", flow.GoToMultiplayerLobby));
        card.AddChild(GameControls.ActionButton("Create/Select Character", flow.GoToCharacterSelection));
        card.AddChild(GameControls.ActionButton("Settings", flow.GoToSettings));
        card.AddChild(GameControls.ActionButton("Control Testing", flow.GoToControlTesting));
        card.AddChild(GameControls.ActionButton("Arena", flow.GoToArenaSetup));
        card.AddChild(GameControls.ActionButton("Body Generation", flow.GoToBodyGeneration));
        card.AddChild(GameControls.ActionButton("World Generation Lab", flow.GoToWorldGenerationLab));
        card.AddChild(GameControls.ActionButton("Quit", quit));
        start.TreeEntered += () => start.CallDeferred("grab_focus");
        return root;
    }
}
