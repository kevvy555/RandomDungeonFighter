using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

/// <summary>
/// Small click-position popup for choosing one item from a flat pickup list.
/// </summary>
public sealed class MultiItemPickupPopup
{
    private const float Pad = 8f;
    private const float RowHeight = 28f;
    private const float MaxWidth = 280f;
    private const float MaxListHeight = 180f;

    private readonly GameSkin _skin;
    private readonly TextButtonStyle _rowButtonStyle;

    private Stage? _stage;
    private Table? _root;
    private Table? _panel;
    private Action<PickupChoiceEntry>? _onPickup;
    private Action? _onClosed;
    private IReadOnlyList<PickupChoiceEntry>? _entries;
    private Vector2? _anchorStagePosition;
    private int _focusGraceFrames;

    public bool IsOpen => _root?.IsVisible() ?? false;

    /// <summary>True when <paramref name="hit"/> is the popup panel or a descendant (not the full-screen root).</summary>
    public bool ContainsHitTarget(Element? hit) => IsDescendantOf(hit, _panel);

    public MultiItemPickupPopup(GameSkin skin, LabelStyle rowStyle, TextButtonStyle buttonStyle)
    {
        _skin = skin ?? throw new ArgumentNullException(nameof(skin));
        _ = rowStyle ?? throw new ArgumentNullException(nameof(rowStyle));
        _rowButtonStyle = buttonStyle ?? throw new ArgumentNullException(nameof(buttonStyle));
    }

    public void AddToStage(Stage stage)
    {
        _stage = stage ?? throw new ArgumentNullException(nameof(stage));
        _root = stage.AddElement(new Table());
        _root.SetFillParent(true);
        _root.SetVisible(false);
        _root.SetTouchable(Touchable.Disabled);
    }

    public void Show(
        PickupChoiceMenu menu,
        Vector2 screenPosition,
        Action<PickupChoiceEntry> onPickup,
        Action? onClosed = null,
        bool anchorAtMouse = true)
    {
        if (_root is null || _stage is null)
            throw new InvalidOperationException("Call AddToStage before Show.");

        if (anchorAtMouse)
            Close();
        else if (!IsOpen)
            Close();

        _onPickup = onPickup ?? throw new ArgumentNullException(nameof(onPickup));
        _onClosed = onClosed;
        _entries = menu.Entries;

        _panel = new Table();
        _panel.Top().Left();
        _panel.Pad(Pad);
        _panel.SetTouchable(Touchable.Enabled);
        _panel.SetBackground(new PrimitiveDrawable(new Color(30, 27, 22, 240)));

        var title = new Label(menu.Title, _skin, "default");
        title.SetFontScale(0.85f);
        _panel.Add(title).Left().SetPadBottom(4f);
        _panel.Row();

        var listTable = new Table();
        listTable.Top().Left();

        foreach (var entry in menu.Entries)
            AddClickableRow(listTable, FormatEntryLabel(entry), () => PickEntry(entry));

        AddClickableRow(listTable, "Take All", TakeAll);

        var scroll = new ScrollPane(listTable, _skin);
        scroll.SetScrollingDisabled(true, false);
        scroll.SetFadeScrollBars(false);
        _panel.Add(scroll)
            .SetExpandX()
            .SetFillX()
            .Width(MaxWidth - Pad * 2)
            .Height(MaxListHeight);

        _root.ClearChildren();
        _root.SetVisible(true);
        _root.SetTouchable(Touchable.ChildrenOnly);
        _root.Add(_panel).Left().Top();
        _focusGraceFrames = 5;

        if (anchorAtMouse || _anchorStagePosition is null)
            _anchorStagePosition = _stage.ScreenToStageCoordinates(_stage.GetMousePosition());

        var panelW = MaxWidth;
        var panelH = MaxListHeight + Pad * 2 + 24f;
        var maxX = Math.Max(0, Screen.Width - panelW);
        var maxY = Math.Max(0, Screen.Height - panelH);
        var anchor = _anchorStagePosition.Value;
        var x = Math.Clamp(anchor.X, 0, maxX);
        var y = Math.Clamp(anchor.Y, 0, maxY);
        _panel.SetPosition(x, y);
        _panel.Invalidate();
    }

    /// <summary>Closes when the cursor leaves the popup bounds (lost focus).</summary>
    public void UpdateFocus()
    {
        if (!IsOpen || _panel is null || _stage is null)
            return;

        if (_focusGraceFrames > 0)
        {
            _focusGraceFrames--;
            return;
        }

        var mousePos = _stage.GetMousePosition();
        var stageCoords = _stage.ScreenToStageCoordinates(mousePos);
        _panel.Validate();

        var hit = _stage.Hit(stageCoords);
        if (IsDescendantOf(hit, _panel) || IsPointOverPanel(stageCoords))
            return;

        Close();
    }

    public void Close()
    {
        if (_root is null)
            return;

        _root.SetVisible(false);
        _root.SetTouchable(Touchable.Disabled);
        _root.ClearChildren();
        _panel = null;
        _focusGraceFrames = 0;
        _onPickup = null;
        _entries = null;
        _anchorStagePosition = null;
        var closed = _onClosed;
        _onClosed = null;
        closed?.Invoke();
    }

    private void AddClickableRow(Table parent, string labelText, Action onClick)
    {
        var rowBtn = new AtlasTextButton(labelText, _rowButtonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
        rowBtn.SetBackgroundTransparent();
        rowBtn.OnClicked += _ => onClick();
        parent.Add(rowBtn).SetExpandX().SetFillX().Left().SetMinHeight(RowHeight).SetMaxHeight(RowHeight);
        parent.Row();
    }

    private static string FormatEntryLabel(PickupChoiceEntry entry) =>
        string.IsNullOrWhiteSpace(entry.Subtitle)
            ? entry.DisplayName
            : $"{entry.DisplayName} ({entry.Subtitle})";

    private static bool IsDescendantOf(Element? node, Element ancestor)
    {
        while (node is not null)
        {
            if (node == ancestor)
                return true;
            node = node.GetParent();
        }

        return false;
    }

    private bool IsPointOverPanel(Vector2 stageCoords)
    {
        if (_panel is null || _root is null)
            return false;

        var rootLocal = _root.ParentToLocalCoordinates(stageCoords);
        var panelLocal = _panel.ParentToLocalCoordinates(rootLocal);
        return panelLocal.X >= 0 && panelLocal.Y >= 0
            && panelLocal.X < _panel.GetWidth()
            && panelLocal.Y < _panel.GetHeight();
    }

    private void PickEntry(PickupChoiceEntry entry) => _onPickup?.Invoke(entry);

    private void TakeAll()
    {
        if (_onPickup is null || _entries is null)
            return;

        foreach (var entry in _entries)
            _onPickup(entry);

        Close();
    }
}
