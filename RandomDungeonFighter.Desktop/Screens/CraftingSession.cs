using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Shared state for the crafting workflow across screens.
    /// Maintains the selected part and other crafting session data.
    /// </summary>
    public sealed class CraftingSession
    {
        public PartDefStub? SelectedPartForCanvas { get; set; }
        public ItemTemplate? SelectedTemplate { get; set; }

        public void Clear()
        {
            SelectedPartForCanvas = null;
            SelectedTemplate = null;
        }
    }
}
