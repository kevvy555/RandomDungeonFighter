using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public static class CraftingHubScreen
{
    public static Control Create(GameFlowController flow)
    {
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = GameControls.Card(center);
        card.CustomMinimumSize = new Vector2(420, 0);
        card.AddChild(GameControls.Text("CRAFTING WORKSHOP", 14, GameTheme.Gold));
        card.AddChild(GameControls.Text("Crafting", 32));
        var assembly=GameControls.ActionButton("Create new item", flow.GoToAssemblyCanvas, "Assemble items from parts");
        assembly.Disabled=!flow.HasCraftingCharacter;card.AddChild(assembly);
        card.AddChild(GameControls.ActionButton("Browse templates", flow.GoToTemplateBrowser));
        var processing=GameControls.ActionButton("Manage materials", flow.GoToProcessing);
        processing.Disabled=!flow.HasCraftingCharacter;card.AddChild(processing);
        if(!flow.HasCraftingCharacter)card.AddChild(GameControls.Text("Select a living character to fabricate or process materials.",14,GameTheme.Muted));
        card.AddChild(GameControls.ActionButton("Build parts", flow.GoToPartLibrary));
        card.AddChild(GameControls.ActionButton("Forge", flow.GoToForge));
        card.AddChild(GameControls.ActionButton("Back", flow.BackFromCrafting));
        return center;
    }
}
