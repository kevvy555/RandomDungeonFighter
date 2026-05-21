using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Services.World.Pickup;

/// <summary>
/// Routes multi-entry pickup targets to <see cref="MultiItemPickupPopup"/> or immediate pickup.
/// </summary>
public sealed class PickupChoiceCoordinator
{
    private readonly IReadOnlyDictionary<PickupClickTargetKind, IPickupChoiceProvider> _providers;
    private readonly MultiItemPickupPopup _popup;
    private readonly Action<string> _showMessage;
    private PickupChoiceContext? _activeContext;
    private Vector2 _lastScreenPosition;

    public PickupChoiceCoordinator(
        MultiItemPickupPopup popup,
        Action<string> showMessage,
        IEnumerable<KeyValuePair<PickupClickTargetKind, IPickupChoiceProvider>>? providers = null)
    {
        _popup = popup ?? throw new ArgumentNullException(nameof(popup));
        _showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
        _providers = providers is not null
            ? new Dictionary<PickupClickTargetKind, IPickupChoiceProvider>(providers)
            : new Dictionary<PickupClickTargetKind, IPickupChoiceProvider>
            {
                [PickupClickTargetKind.Corpse] = new CorpsePickupChoiceProvider()
            };
    }

    public bool IsPopupOpen => _popup.IsOpen;

    public void UpdateFocus() => _popup.UpdateFocus();

    /// <returns>True when the click was handled (popup shown or immediate pickup).</returns>
    public bool TryHandleClick(
        PickupClickTarget target,
        PickupChoiceContext context,
        Vector2 screenPosition)
    {
        if (!_providers.TryGetValue(target.Kind, out var provider))
            return false;

        _activeContext = context;
        _lastScreenPosition = screenPosition;

        if (!provider.TryBuildMenu(context, out var menu) || menu.Entries.Count == 0)
            return false;

        if (menu.Entries.Count == 1)
        {
            var result = provider.TryPickupEntry(context, menu.Entries[0]);
            if (!string.IsNullOrEmpty(result.Message))
                _showMessage(result.Message);
            return true;
        }

        _popup.Show(menu, screenPosition, entry => OnEntryPicked(provider, entry, showMessages: true));
        return true;
    }

    private void OnEntryPicked(IPickupChoiceProvider provider, PickupChoiceEntry entry, bool showMessages)
    {
        if (_activeContext is null)
            return;

        var result = provider.TryPickupEntry(_activeContext, entry);
        if (showMessages && !string.IsNullOrEmpty(result.Message))
            _showMessage(result.Message);

        if (!provider.TryBuildMenu(_activeContext, out var menu) || menu.Entries.Count == 0)
        {
            _popup.Close();
            return;
        }

        if (menu.Entries.Count == 1)
        {
            OnEntryPicked(provider, menu.Entries[0], showMessages: true);
            _popup.Close();
            return;
        }

        _popup.Show(menu, _lastScreenPosition, e => OnEntryPicked(provider, e, showMessages: true), anchorAtMouse: false);
    }
}
