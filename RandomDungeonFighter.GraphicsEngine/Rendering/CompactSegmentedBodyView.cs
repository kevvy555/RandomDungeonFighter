using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

internal sealed class CompactSegmentedBodyView
{
    /// <summary>Total outer height of the padded silhouette panel (must match <see cref="Build"/> layout).</summary>
    public const float PreferredSilhouettePanelHeight =
        8f + 8f + 54f + 2f + (38f + 2f + 44f + 2f + 46f + 2f + 32f) + 2f + 52f + 2f + 58f + 2f + 30f + 6f + 11f;

    private readonly TextButtonStyle _buttonStyle;
    private readonly LabelStyle _smallStyle;
    private readonly Func<string, Texture2D?> _loadTexture;
    private readonly Dictionary<CompactBodyRegion, TextButton> _regionButtons = new();
    private readonly Dictionary<CompactBodyRegion, CompactBodyRegionState> _regionStates = new();
    private readonly Dictionary<EntityId, TextButton> _digitSegmentButtons = new();
    private readonly Dictionary<CompactBodyRegion, CompactArmourRegionDrawable> _regionArmourDrawables = new();
    private readonly Dictionary<EntityId, CompactArmourRegionDrawable> _digitArmourDrawables = new();
    private readonly Dictionary<Guid, float> _displayedArmourDamageFraction = new();
    private readonly Dictionary<Guid, (int Layer, string Path)> _armourLayerIdentity = new();

    private Table? _root;
    private Table? _leftHandStrip;
    private Table? _rightHandStrip;
    private Table? _leftFootStrip;
    private Table? _rightFootStrip;
    private CompactCombatConditionSnapshot? _lastSnapshot;
    private string _digitStripSignature = string.Empty;
    private readonly List<(Element element, string text)> _legendTooltipTargets = new();
    private bool _legendsRegistered;
    private bool _armourSilhouetteMode;
    private float _frameDelta;

    public Action<EntityId>? OnPartSelected { get; set; }
    public EntityId? SelectedPartId { get; set; }

    public CompactSegmentedBodyView(
        TextButtonStyle buttonStyle,
        LabelStyle smallStyle,
        Func<string, Texture2D?> loadTexture)
    {
        _buttonStyle = buttonStyle;
        _smallStyle = smallStyle;
        _loadTexture = loadTexture ?? (_ => null);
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
        AddLegendRow(silhouettePanel);

        _root.Add(silhouettePanel).Left();

        return _root;
    }

    /// <summary>Registers Nez text tooltips for legend swatches (call once after this view is on a <see cref="Stage"/>).</summary>
    public void RegisterLegendTooltips(Stage stage)
    {
        if (_legendsRegistered || _legendTooltipTargets.Count == 0)
            return;

        var ttStyle = new TextTooltipStyle(_smallStyle, new PrimitiveDrawable(new Color(5, 10, 20, 245)));
        foreach (var (element, text) in _legendTooltipTargets)
        {
            var tt = new TextTooltip(text, element, ttStyle).SetInstant(true);
            stage.AddElement(tt);
        }

        _legendsRegistered = true;
    }

    public void Update(CompactCombatConditionSnapshot snapshot, float deltaTime, bool armourSilhouetteMode)
    {
        _lastSnapshot = snapshot;
        _frameDelta = deltaTime;
        _armourSilhouetteMode = armourSilhouetteMode;
        _regionStates.Clear();
        foreach (var kvp in CompactBodySilhouetteMapper.Build(snapshot))
            _regionStates[kvp.Key] = kvp.Value;

        UpdateArmourDamageLerps(snapshot);

        foreach (var kvp in _regionButtons)
        {
            var region = kvp.Key;
            var button = kvp.Value;
            if (!_regionStates.TryGetValue(region, out var state))
            {
                ApplySolidButtonStyle(button, new Color(50, 60, 70, 120), border: 1);
                continue;
            }

            StyleRegionOrDigitButton(button, snapshot, state.PrimaryPart, region, isDigit: false);
            button.SetTouchable(state.IsSelectable ? Touchable.Enabled : Touchable.Disabled);
        }

        SyncDigitStripsOnDiagram(snapshot);
    }

    private void UpdateArmourDamageLerps(CompactCombatConditionSnapshot snapshot)
    {
        foreach (var part in snapshot.BodyPartStates)
        {
            var id = part.BodyPartId.Value;
            var vis = CompactBodySilhouetteMapper.GetOutermostIntactArmourLayer(part);
            if (vis is null)
            {
                _displayedArmourDamageFraction.Remove(id);
                _armourLayerIdentity.Remove(id);
                continue;
            }

            var key = (vis.LayerIndex, vis.SpriteAssetPath ?? string.Empty);
            var target = 1f - vis.DurabilityRatio;
            if (!_armourLayerIdentity.TryGetValue(id, out var prev) || prev != key)
            {
                _displayedArmourDamageFraction[id] = target;
                _armourLayerIdentity[id] = key;
                continue;
            }

            var cur = _displayedArmourDamageFraction.GetValueOrDefault(id, target);
            const float rate = 14f;
            var t = 1f - (float)Math.Exp(-_frameDelta * rate);
            cur += (target - cur) * t;
            if (Math.Abs(cur - target) < 0.002f)
                cur = target;
            _displayedArmourDamageFraction[id] = cur;
        }
    }

    private void StyleRegionOrDigitButton(
        TextButton button,
        CompactCombatConditionSnapshot snapshot,
        CompactBodyPartStateSnapshot? part,
        CompactBodyRegion? regionKey,
        bool isDigit)
    {
        if (part is null)
        {
            ApplySolidButtonStyle(button, new Color(50, 60, 70, 120), border: 1);
            return;
        }

        int border;
        if (isDigit)
            border = SelectedPartId.HasValue && SelectedPartId.Value == part.BodyPartId ? 3 : DigitSegmentBorder;
        else
        {
            border = 1;
            if (regionKey.HasValue && _regionStates.TryGetValue(regionKey.Value, out var st) && IsSelected(st))
                border = 3;
        }

        if (_armourSilhouetteMode && part.IsPresent && !part.IsSevered)
        {
            var vis = CompactBodySilhouetteMapper.GetOutermostIntactArmourLayer(part);
            CompactArmourRegionDrawable? drawable = null;
            if (vis is not null)
            {
                if (isDigit)
                    _digitArmourDrawables.TryGetValue(part.BodyPartId, out drawable);
                else if (regionKey.HasValue)
                    _regionArmourDrawables.TryGetValue(regionKey.Value, out drawable);
            }

            if (drawable is not null)
            {
                var displayed = _displayedArmourDamageFraction.GetValueOrDefault(part.BodyPartId.Value, 1f - vis!.DurabilityRatio);
                drawable.SetVisualState(vis!.SpriteAssetPath, displayed, part.WasRecentlyHit, border);
                ApplyArmourDrawableStyle(button, drawable);
                return;
            }
        }

        var fill = CompactBodySilhouetteMapper.GetRenderColorForPart(snapshot, part);
        ApplySolidButtonStyle(button, fill, border);
    }

    private static void ApplyArmourDrawableStyle(TextButton button, CompactArmourRegionDrawable drawable)
    {
        var style = button.GetStyle();
        style.Up = style.Down = style.Over = drawable;
        style.Checked = style.CheckedOver = drawable;
        button.SetStyle(style);
    }

    private bool IsSelected(CompactBodyRegionState state)
    {
        return SelectedPartId.HasValue && state.PrimaryPart is not null && state.PrimaryPart.BodyPartId == SelectedPartId.Value;
    }

    private const float ArmColumnWidth = 48f;
    private const float TorsoColumnWidth = 108f;
    private const float FootStripWidth = 54f;
    private const int DigitSegmentBorder = 2;
    /// <summary>Horizontal space between finger/toe buttons so panel background shows through (readable “comb”).</summary>
    private const float DigitSegmentGap = 4f;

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
    /// Hands/feet are horizontal strips of finger/toe segments (see reference mannequin).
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
        _leftHandStrip = new Table();
        leftStack.Add(_leftHandStrip).Height(hHand).Width(ArmColumnWidth);

        var rightStack = new Table();
        rightStack.Top().Left();
        rightStack.Defaults().Width(ArmColumnWidth).Top();
        rightStack.Add(CreateRegionButton(CompactBodyRegion.RightShoulder)).Height(hShoulder);
        rightStack.Row().SetPadTop(gap);
        rightStack.Add(CreateRegionButton(CompactBodyRegion.RightUpperArm)).Height(hUpperArm);
        rightStack.Row().SetPadTop(gap);
        rightStack.Add(CreateRegionButton(CompactBodyRegion.RightLowerArm)).Height(hLowerArm);
        rightStack.Row().SetPadTop(gap);
        _rightHandStrip = new Table();
        rightStack.Add(_rightHandStrip).Height(hHand).Width(ArmColumnWidth);

        var torsoBtn = CreateRegionButton(CompactBodyRegion.Torso);
        target.Add(leftStack).Top().Width(ArmColumnWidth);
        target.Add(torsoBtn).Width(TorsoColumnWidth).Height(torsoHeight).SetPadLeft(4).SetPadRight(4).Top();
        target.Add(rightStack).Top().Width(ArmColumnWidth);
        target.Row().SetPadTop(2);
    }

    private void AddLegRows(Table target)
    {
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
        _leftFootStrip = new Table();
        _rightFootStrip = new Table();
        footPair.Add(_leftFootStrip).Width(FootStripWidth).Height(30).SetPadRight(6);
        footPair.Add(_rightFootStrip).Width(FootStripWidth).Height(30);
        footRow.Add(footPair);
        footRow.Add(new Label(" ", _smallStyle)).Width(legSidePad);
        target.Add(footRow).SetColspan(3).Left();
    }

    private void AddLegendRow(Table silhouettePanel)
    {
        const float swatch = 11f;
        const float gap = 3f;

        var left = new Table();

        void TrackWound(CompactBodyPartVisibleState state, string tooltip)
        {
            var btn = CreateLegendSwatch(CompactBodySilhouetteMapper.BaseColorForWoundState(state), swatch);
            left.Add(btn);
            _legendTooltipTargets.Add((btn, tooltip));
        }

        left.Bottom().Left();
        left.Defaults().Size(swatch, swatch).SetPadRight(gap).Bottom();
        TrackWound(CompactBodyPartVisibleState.Healthy, "Body: healthy skin (no wound)");
        TrackWound(CompactBodyPartVisibleState.Scratch, "Body: scratch");
        TrackWound(CompactBodyPartVisibleState.Cut, "Body: cut");
        TrackWound(CompactBodyPartVisibleState.DeepWound, "Body: deep wound");
        TrackWound(CompactBodyPartVisibleState.Severed, "Body: severed");
        TrackWound(CompactBodyPartVisibleState.Missing, "Body: missing");

        var legendRow = new Table();
        legendRow.Add(left).Left().Bottom();
        legendRow.Add().SetExpandX().SetFillX();

        silhouettePanel.Row().SetPadTop(6);
        silhouettePanel.Add(legendRow).SetColspan(3).SetFillX().Bottom().Left();
    }

    private TextButton CreateLegendSwatch(Color fill, float size)
    {
        var style = _buttonStyle.Clone();
        if (_smallStyle.Font is not null)
            style.Font = _smallStyle.Font;

        var drawable = new PrimitiveDrawable(fill, 1)
        {
            MinWidth = size,
            MinHeight = size
        };
        style.Up = style.Down = style.Over = drawable;
        style.Checked = style.CheckedOver = drawable;

        var button = new TextButton(" ", style);
        button.GetLabel().SetText(" ");
        return button;
    }

    private TextButton CreateRegionButton(CompactBodyRegion region)
    {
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
        _regionArmourDrawables[region] = new CompactArmourRegionDrawable(_loadTexture);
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

        if (SelectedPartId.HasValue)
            OnPartSelected?.Invoke(SelectedPartId.Value);

        if (_lastSnapshot is not null)
            RefreshDigitSegmentStyles(_lastSnapshot);
    }

    private static string StripSignature(CompactCombatConditionSnapshot snapshot)
    {
        static string Sig(IEnumerable<CompactBodyPartStateSnapshot> q)
            => string.Join(",", q.OrderBy(p => p.SideIndex).ThenBy(p => p.InstanceOrdinalWithinType).Select(p => p.BodyPartId.Value));

        var fingers = snapshot.BodyPartStates.Where(p => p.PartType == BodyPartType.Finger);
        var toes = snapshot.BodyPartStates.Where(p => p.PartType == BodyPartType.Toe);
        return Sig(fingers) + "|" + Sig(toes);
    }

    private void SyncDigitStripsOnDiagram(CompactCombatConditionSnapshot snapshot)
    {
        if (_leftHandStrip is null || _rightHandStrip is null || _leftFootStrip is null || _rightFootStrip is null)
            return;

        var sig = StripSignature(snapshot);
        if (sig != _digitStripSignature)
        {
            _digitStripSignature = sig;
            foreach (var b in _digitSegmentButtons.Values.ToList())
                b.Remove();
            _digitSegmentButtons.Clear();
            _digitArmourDrawables.Clear();

            FillHandStrip(_leftHandStrip, snapshot, side: 0, ArmColumnWidth, 32f);
            FillHandStrip(_rightHandStrip, snapshot, side: 1, ArmColumnWidth, 32f);
            FillFootStrip(_leftFootStrip, snapshot, side: 0, FootStripWidth, 30f);
            FillFootStrip(_rightFootStrip, snapshot, side: 1, FootStripWidth, 30f);
        }
        else
            RefreshDigitSegmentStyles(snapshot);
    }

    private void FillHandStrip(
        Table host,
        CompactCombatConditionSnapshot snapshot,
        int side,
        float totalWidth,
        float height)
    {
        host.ClearChildren();
        var digits = snapshot.BodyPartStates
            .Where(p => p.PartType == BodyPartType.Finger && p.SideIndex == side)
            .OrderBy(p => p.InstanceOrdinalWithinType)
            .ThenBy(p => p.BodyPartId.Value)
            .ToList();

        if (digits.Count == 0)
        {
            var palm = FindPrimaryPart(snapshot, BodyPartType.Hand, side);
            if (palm is not null)
                AddSegmentCell(host, snapshot, palm, totalWidth, height, gapAfterCell: 0f);
            return;
        }

        var gapCount = Math.Max(0, digits.Count - 1);
        var gapTotal = gapCount * DigitSegmentGap;
        var cellW = digits.Count > 0 ? Math.Max(4f, (totalWidth - gapTotal) / digits.Count) : 0f;
        for (var i = 0; i < digits.Count; i++)
        {
            var gapAfter = i < digits.Count - 1 ? DigitSegmentGap : 0f;
            AddSegmentCell(host, snapshot, digits[i], cellW, height, gapAfter);
        }
    }

    private void FillFootStrip(
        Table host,
        CompactCombatConditionSnapshot snapshot,
        int side,
        float totalWidth,
        float height)
    {
        host.ClearChildren();
        var digits = snapshot.BodyPartStates
            .Where(p => p.PartType == BodyPartType.Toe && p.SideIndex == side)
            .OrderBy(p => p.InstanceOrdinalWithinType)
            .ThenBy(p => p.BodyPartId.Value)
            .ToList();

        if (digits.Count == 0)
        {
            var foot = FindPrimaryPart(snapshot, BodyPartType.Foot, side);
            if (foot is not null)
                AddSegmentCell(host, snapshot, foot, totalWidth, height, gapAfterCell: 0f);
            return;
        }

        var gapCount = Math.Max(0, digits.Count - 1);
        var gapTotal = gapCount * DigitSegmentGap;
        var cellW = digits.Count > 0 ? Math.Max(4f, (totalWidth - gapTotal) / digits.Count) : 0f;
        for (var i = 0; i < digits.Count; i++)
        {
            var gapAfter = i < digits.Count - 1 ? DigitSegmentGap : 0f;
            AddSegmentCell(host, snapshot, digits[i], cellW, height, gapAfter);
        }
    }

    private static CompactBodyPartStateSnapshot? FindPrimaryPart(
        CompactCombatConditionSnapshot snapshot,
        BodyPartType type,
        int side)
    {
        var match = snapshot.BodyPartStates
            .Where(p => p.PartType == type && p.SideIndex == side)
            .OrderBy(p => p.InstanceOrdinalWithinType)
            .ThenBy(p => p.BodyPartId.Value)
            .FirstOrDefault();

        if (match is not null)
            return match;

        return snapshot.BodyPartStates.FirstOrDefault(p => p.PartType == type);
    }

    private void AddSegmentCell(
        Table host,
        CompactCombatConditionSnapshot snapshot,
        CompactBodyPartStateSnapshot part,
        float cellWidth,
        float height,
        float gapAfterCell)
    {
        var btn = CreateDigitSegmentButton(snapshot, part);
        var cell = host.Add(btn).Width(cellWidth).Height(height);
        if (gapAfterCell > 0f)
            cell.SetPadRight(gapAfterCell);
    }

    private TextButton CreateDigitSegmentButton(CompactCombatConditionSnapshot snapshot, CompactBodyPartStateSnapshot part)
    {
        var style = _buttonStyle.Clone();
        if (_smallStyle.Font is not null)
            style.Font = _smallStyle.Font;

        var initial = new PrimitiveDrawable(new Color(50, 60, 70, 120), DigitSegmentBorder);
        style.Up = style.Down = style.Over = initial;
        style.Checked = style.CheckedOver = initial;

        var button = new TextButton(" ", style);
        button.GetLabel().SetText(" ");
        StyleDigitSegment(snapshot, part, button);

        var id = part.BodyPartId;
        button.OnClicked += _ =>
        {
            SelectedPartId = id;
            OnPartSelected?.Invoke(id);
            if (_lastSnapshot is not null)
                RefreshDigitSegmentStyles(_lastSnapshot);
        };

        _digitSegmentButtons[id] = button;
        _digitArmourDrawables[id] = new CompactArmourRegionDrawable(_loadTexture);
        return button;
    }

    private void RefreshDigitSegmentStyles(CompactCombatConditionSnapshot snapshot)
    {
        foreach (var kvp in _digitSegmentButtons)
        {
            var id = kvp.Key;
            var btn = kvp.Value;
            var part = snapshot.BodyPartStates.FirstOrDefault(p => p.BodyPartId == id);
            if (part is null)
                continue;
            StyleDigitSegment(snapshot, part, btn);
        }
    }

    private void StyleDigitSegment(CompactCombatConditionSnapshot snapshot, CompactBodyPartStateSnapshot part, TextButton button)
    {
        StyleRegionOrDigitButton(button, snapshot, part, regionKey: null, isDigit: true);
    }
}
