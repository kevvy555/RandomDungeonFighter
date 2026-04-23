using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

internal sealed class CompactSegmentedBodyView
{
    private readonly TextButtonStyle _buttonStyle;
    private readonly LabelStyle _smallStyle;
    private readonly Dictionary<CompactBodyRegion, TextButton> _regionButtons = new();
    private readonly Dictionary<CompactBodyRegion, CompactBodyRegionState> _regionStates = new();

    private Table? _root;
    private Table? _expandListTable;
    private Label? _expandTitle;
    private CompactBodyRegion? _expandedRegion;

    public Action<EntityId>? OnPartSelected { get; set; }
    public EntityId? SelectedPartId { get; set; }

    public CompactSegmentedBodyView(TextButtonStyle buttonStyle, LabelStyle smallStyle)
    {
        _buttonStyle = buttonStyle;
        _smallStyle = smallStyle;
    }

    public Table Build()
    {
        _root = new Table();
        _root.Top().Left();

        var silhouettePanel = new Table();
        silhouettePanel.SetBackground(new PrimitiveDrawable(new Color(10, 20, 35, 200)));
        silhouettePanel.Pad(8);
        silhouettePanel.Defaults().Left();

        AddHeadRow(silhouettePanel);
        AddUpperBodyThreeColumn(silhouettePanel);
        AddLegRows(silhouettePanel);

        _root.Add(silhouettePanel).Left();
        _root.Row().SetPadTop(6);

        _expandTitle = new Label("Zoom/Expand: select hand/foot region", _smallStyle);
        _expandTitle.SetFontColor(Color.LightGray);
        _expandTitle.SetWrap(true);
        _root.Add(_expandTitle).Width(320).Left();
        _root.Row().SetPadTop(4);

        _expandListTable = new Table();
        _expandListTable.Top().Left();
        var expandScroll = new ScrollPane(_expandListTable);
        expandScroll.SetScrollingDisabled(true, false);
        expandScroll.SetFadeScrollBars(false);
        expandScroll.SetOverscroll(false, false);
        _root.Add(expandScroll).Width(330).Height(90).Left();

        return _root;
    }

    public void Update(CompactCombatConditionSnapshot snapshot)
    {
        _regionStates.Clear();
        foreach (var kvp in CompactBodySilhouetteMapper.Build(snapshot))
            _regionStates[kvp.Key] = kvp.Value;

        foreach (var kvp in _regionButtons)
        {
            var region = kvp.Key;
            var button = kvp.Value;
            if (!_regionStates.TryGetValue(region, out var state))
            {
                ApplySolidButtonStyle(button, new Color(50, 60, 70, 120), border: 1);
                continue;
            }

            var border = IsSelected(state) ? 3 : 1;
            ApplySolidButtonStyle(button, state.RenderColor, border);
            button.SetTouchable(state.IsSelectable ? Touchable.Enabled : Touchable.Disabled);
        }

        RebuildExpandedList();
    }

    private bool IsSelected(CompactBodyRegionState state)
    {
        return SelectedPartId.HasValue && state.PrimaryPart is not null && state.PrimaryPart.BodyPartId == SelectedPartId.Value;
    }

    private const float ArmColumnWidth = 48f;
    private const float TorsoColumnWidth = 108f;

    private void AddHeadRow(Table target)
    {
        // Three columns line up with left arm stack | torso | right arm stack.
        target.Add(new Label(" ", _smallStyle)).Width(ArmColumnWidth);
        target.Add(CreateRegionButton(CompactBodyRegion.Head)).Width(90).Height(54).SetPadLeft(9).SetPadRight(9);
        target.Add(new Label(" ", _smallStyle)).Width(ArmColumnWidth);
        target.Row().SetPadTop(2);
    }

    /// <summary>
    /// Left and right limbs in fixed-width columns so segments stack vertically; single torso cell in the center.
    /// </summary>
    private void AddUpperBodyThreeColumn(Table target)
    {
        const float hShoulder = 38f;
        const float hUpperArm = 44f;
        const float hLowerArm = 46f;
        const float hHand = 32f;
        const float gap = 2f;
        var torsoHeight = hShoulder + gap + hUpperArm + gap + hLowerArm + gap + hHand;

        var leftStack = new Table();
        leftStack.Top().Left();
        leftStack.Defaults().Width(ArmColumnWidth).Top();
        leftStack.Add(CreateRegionButton(CompactBodyRegion.LeftShoulder)).Height(hShoulder);
        leftStack.Row().SetPadTop(gap);
        leftStack.Add(CreateRegionButton(CompactBodyRegion.LeftUpperArm)).Height(hUpperArm);
        leftStack.Row().SetPadTop(gap);
        leftStack.Add(CreateRegionButton(CompactBodyRegion.LeftLowerArm)).Height(hLowerArm);
        leftStack.Row().SetPadTop(gap);
        leftStack.Add(CreateRegionButton(CompactBodyRegion.LeftHand)).Height(hHand);

        var rightStack = new Table();
        rightStack.Top().Left();
        rightStack.Defaults().Width(ArmColumnWidth).Top();
        rightStack.Add(CreateRegionButton(CompactBodyRegion.RightShoulder)).Height(hShoulder);
        rightStack.Row().SetPadTop(gap);
        rightStack.Add(CreateRegionButton(CompactBodyRegion.RightUpperArm)).Height(hUpperArm);
        rightStack.Row().SetPadTop(gap);
        rightStack.Add(CreateRegionButton(CompactBodyRegion.RightLowerArm)).Height(hLowerArm);
        rightStack.Row().SetPadTop(gap);
        rightStack.Add(CreateRegionButton(CompactBodyRegion.RightHand)).Height(hHand);

        var torsoBtn = CreateRegionButton(CompactBodyRegion.Torso);
        target.Add(leftStack).Top().Width(ArmColumnWidth);
        target.Add(torsoBtn).Width(TorsoColumnWidth).Height(torsoHeight).SetPadLeft(4).SetPadRight(4).Top();
        target.Add(rightStack).Top().Width(ArmColumnWidth);
        target.Row().SetPadTop(2);
    }

    private void AddLegRows(Table target)
    {
        // Upper body columns total 48 + 108 + 48; keep leg pairs centered under the torso.
        const float legPairWidth = 54f + 6f + 54f;
        const float upperBodyWidth = ArmColumnWidth + TorsoColumnWidth + ArmColumnWidth;
        var legSidePad = (upperBodyWidth - legPairWidth) / 2f;

        var upperLegRow = new Table();
        upperLegRow.Add(new Label(" ", _smallStyle)).Width(legSidePad);
        var upperLegPair = new Table();
        upperLegPair.Add(CreateRegionButton(CompactBodyRegion.LeftUpperLeg)).Width(54).Height(52).SetPadRight(6);
        upperLegPair.Add(CreateRegionButton(CompactBodyRegion.RightUpperLeg)).Width(54).Height(52);
        upperLegRow.Add(upperLegPair);
        upperLegRow.Add(new Label(" ", _smallStyle)).Width(legSidePad);
        target.Add(upperLegRow).SetColspan(3).Left();
        target.Row().SetPadTop(2);

        var lowerLegRow = new Table();
        lowerLegRow.Add(new Label(" ", _smallStyle)).Width(legSidePad);
        var lowerLegPair = new Table();
        lowerLegPair.Add(CreateRegionButton(CompactBodyRegion.LeftLowerLeg)).Width(54).Height(58).SetPadRight(6);
        lowerLegPair.Add(CreateRegionButton(CompactBodyRegion.RightLowerLeg)).Width(54).Height(58);
        lowerLegRow.Add(lowerLegPair);
        lowerLegRow.Add(new Label(" ", _smallStyle)).Width(legSidePad);
        target.Add(lowerLegRow).SetColspan(3).Left();
        target.Row().SetPadTop(2);

        var footRow = new Table();
        footRow.Add(new Label(" ", _smallStyle)).Width(legSidePad);
        var footPair = new Table();
        footPair.Add(CreateRegionButton(CompactBodyRegion.LeftFoot)).Width(54).Height(30).SetPadRight(6);
        footPair.Add(CreateRegionButton(CompactBodyRegion.RightFoot)).Width(54).Height(30);
        footRow.Add(footPair);
        footRow.Add(new Label(" ", _smallStyle)).Width(legSidePad);
        target.Add(footRow).SetColspan(3).Left();
    }

    private TextButton CreateRegionButton(CompactBodyRegion region)
    {
        // Nez Button.Draw reapplies style.Up/Over every frame, so each region needs its own TextButtonStyle instance
        // with PrimitiveDrawable backgrounds (shared atlas styles would overwrite SetBackground immediately).
        var style = _buttonStyle.Clone();
        if (_smallStyle.Font is not null)
            style.Font = _smallStyle.Font;

        var initial = new PrimitiveDrawable(new Color(50, 60, 70, 120), 1);
        style.Up = style.Down = style.Over = initial;
        style.Checked = style.CheckedOver = initial;

        var button = new TextButton(" ", style);
        button.GetLabel().SetText(" ");
        button.OnClicked += _ => OnRegionClicked(region);
        _regionButtons[region] = button;
        return button;
    }

    private static void ApplySolidButtonStyle(TextButton button, Color fill, int border)
    {
        var drawable = new PrimitiveDrawable(fill, border);
        var style = button.GetStyle();
        style.Up = style.Down = style.Over = drawable;
        style.Checked = style.CheckedOver = drawable;
        button.SetStyle(style);
    }

    private void OnRegionClicked(CompactBodyRegion region)
    {
        if (!_regionStates.TryGetValue(region, out var state))
            return;

        if (state.PrimaryPart is not null)
            SelectedPartId = state.PrimaryPart.BodyPartId;

        if (state.SupportsExpansion)
        {
            _expandedRegion = _expandedRegion == region ? null : region;
        }
        else
        {
            _expandedRegion = null;
        }

        if (SelectedPartId.HasValue)
            OnPartSelected?.Invoke(SelectedPartId.Value);

        RebuildExpandedList();
    }

    private void RebuildExpandedList()
    {
        if (_expandListTable is null || _expandTitle is null)
            return;

        _expandListTable.ClearChildren();
        if (!_expandedRegion.HasValue || !_regionStates.TryGetValue(_expandedRegion.Value, out var state) || state.ExpandableParts.Count == 0)
        {
            _expandTitle.SetText("Zoom/Expand: select hand/foot region");
            _expandTitle.SetFontColor(Color.LightGray);
            _expandListTable.Add(new Label("No expanded region.", _smallStyle).SetFontColor(Color.LightGray)).Left();
            return;
        }

        var title = _expandedRegion.Value switch
        {
            CompactBodyRegion.LeftHand => "Left hand digits",
            CompactBodyRegion.RightHand => "Right hand digits",
            CompactBodyRegion.LeftFoot => "Left foot digits",
            CompactBodyRegion.RightFoot => "Right foot digits",
            _ => "Expanded region"
        };
        _expandTitle.SetText($"Zoom/Expand: {title}");
        _expandTitle.SetFontColor(Color.LightGoldenrodYellow);

        foreach (var part in state.ExpandableParts)
        {
            var local = part;
            var rowStyle = _buttonStyle.Clone();
            if (_smallStyle.Font is not null)
                rowStyle.Font = _smallStyle.Font;

            var rowColor = SelectedPartId.HasValue && SelectedPartId.Value == local.BodyPartId
                ? new Color(70, 95, 120)
                : new Color(30, 40, 55);
            var rowDrawable = new PrimitiveDrawable(rowColor, 1);
            rowStyle.Up = rowStyle.Down = rowStyle.Over = rowDrawable;
            rowStyle.Checked = rowStyle.CheckedOver = rowDrawable;

            var button = new TextButton(local.DisplayName, rowStyle);
            button.GetLabel().SetAlignment(Align.Left);
            button.OnClicked += _ =>
            {
                SelectedPartId = local.BodyPartId;
                OnPartSelected?.Invoke(local.BodyPartId);
                RebuildExpandedList();
            };
            _expandListTable.Add(button).Width(315).Left();
            _expandListTable.Row().SetPadTop(2);
        }
    }
}
