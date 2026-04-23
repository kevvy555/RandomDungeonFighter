using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

internal sealed class CompactCombatConditionPanel
{
    private enum DetailKind
    {
        None,
        BodyPart,
        Blood
    }

    private readonly LabelStyle _smallStyle;
    private readonly LabelStyle _mediumStyle;
    private readonly TextButtonStyle _buttonStyle;

    private Table? _root;
    private Label? _recentHitLabel;
    private Label? _bodyDetailLabel;
    private CompactSegmentedBodyView? _bodySilhouetteView;
    private CompactBloodMeterElement? _bloodMeter;
    private Table? _warningsTable;
    private Table? _effectsTable;
    private ScrollPane? _combatPanelScroll;

    private CompactCombatConditionSnapshot? _latest;
    private EntityId? _selectedBodyPartId;
    private DetailKind _detailKind;

    public CompactCombatConditionPanel(
        LabelStyle smallStyle,
        LabelStyle mediumStyle,
        TextButtonStyle buttonStyle)
    {
        _smallStyle = smallStyle;
        _mediumStyle = mediumStyle;
        _buttonStyle = buttonStyle;
    }

    public void AddToStage(Stage stage)
    {
        _root = stage.AddElement(new Table());
        _root.SetFillParent(true);
        _root.Top().Left().PadTop(16).PadLeft(20);
        _root.SetTouchable(Touchable.ChildrenOnly);

        // Full height from near top of screen to above arena bottom-left "Quit Fight" (pad + control + margin).
        const float topPad = 16f;
        const float bottomReserveForQuit = 90f;
        var panelViewportHeight = Math.Max(320f, stage.GetHeight() - topPad - bottomReserveForQuit);

        var panel = new Table();
        panel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 175)));
        panel.Pad(8);
        panel.Defaults().Left();

        panel.Add(new Label("Combat Condition", _mediumStyle).SetFontColor(Color.Orange)).Left();
        panel.Row().SetPadTop(4);

        // Body silhouette first so the fixed outer viewport shows the full figure without scrolling past blood/hit text.
        panel.Add(new Label("Body Visual", _smallStyle).SetFontColor(Color.LightGreen)).Left();
        panel.Row().SetPadTop(2);

        _bodySilhouetteView = new CompactSegmentedBodyView(_buttonStyle, _smallStyle);
        _bodySilhouetteView.OnPartSelected = OnBodyPartSelectedFromSilhouette;

        _bloodMeter = new CompactBloodMeterElement();
        _bloodMeter.OnClicked += OnBloodMeterClicked;

        var bodyAndBlood = new Table();
        bodyAndBlood.Top().Left();
        bodyAndBlood.Add(_bodySilhouetteView.Build()).Top().Left();
        bodyAndBlood.Add(_bloodMeter).Width(14f).Height(CompactSegmentedBodyView.PreferredSilhouettePanelHeight).Top().SetPadLeft(6f);
        panel.Add(bodyAndBlood).Top().Left();
        panel.Row().SetPadTop(10);

        _bodyDetailLabel = new Label("Select a body part or the blood bar for details.", _smallStyle);
        _bodyDetailLabel.SetWrap(true);
        panel.Add(_bodyDetailLabel).Width(330).Left();
        panel.Row().SetPadTop(6);

        panel.Add(new Label("Recent Hit", _smallStyle).SetFontColor(Color.LightGoldenrodYellow)).Left();
        panel.Row().SetPadTop(2);
        _recentHitLabel = new Label("No recent hit", _smallStyle);
        _recentHitLabel.SetWrap(true);
        panel.Add(_recentHitLabel).Width(330).Left();
        panel.Row().SetPadTop(6);

        panel.Add(new Label("Internal Warnings", _smallStyle).SetFontColor(Color.OrangeRed)).Left();
        panel.Row().SetPadTop(2);
        _warningsTable = new Table();
        _warningsTable.Top().Left();
        var warningScroll = new ScrollPane(_warningsTable);
        warningScroll.SetScrollingDisabled(true, false);
        warningScroll.SetFadeScrollBars(false);
        warningScroll.SetOverscroll(false, false);
        panel.Add(warningScroll).Width(340).Height(170).Left();
        panel.Row().SetPadTop(6);

        panel.Add(new Label("Active Penalties", _smallStyle).SetFontColor(Color.LightSalmon)).Left();
        panel.Row().SetPadTop(2);
        _effectsTable = new Table();
        _effectsTable.Top().Left();
        var effectsScroll = new ScrollPane(_effectsTable);
        effectsScroll.SetScrollingDisabled(true, false);
        effectsScroll.SetFadeScrollBars(false);
        effectsScroll.SetOverscroll(false, false);
        panel.Add(effectsScroll).Width(340).Height(160).Left();

        var panelScroll = new ScrollPane(panel);
        panelScroll.SetScrollingDisabled(true, false);
        panelScroll.SetFadeScrollBars(false);
        panelScroll.SetOverscroll(false, false);
        _combatPanelScroll = panelScroll;
        _root.Add(panelScroll).Width(370).Height(panelViewportHeight).Top().Left();
        _root.SetVisible(true);

        _bodySilhouetteView?.RegisterLegendTooltips(stage);
    }

    /// <summary>Whether the combat condition HUD root is shown (default key <c>B</c> in the dungeon scene).</summary>
    public bool IsHudVisible => _root?.IsVisible() ?? false;

    public void SetHudVisible(bool visible) => _root?.SetVisible(visible);

    /// <summary>
    /// True when the pointer is over the combat condition panel subtree (including nested scroll areas),
    /// so game-level scroll zoom can be suppressed while the wheel is used for HUD scrolling.
    /// </summary>
    public bool IsMouseOverCombatPanel(Vector2 screenMousePosition)
    {
        if (_root is null || !_root.IsVisible())
            return false;

        if (_combatPanelScroll?.GetStage() is not { } stage)
            return false;

        if (!_combatPanelScroll.IsVisible())
            return false;

        var coords = stage.ScreenToStageCoordinates(screenMousePosition);
        var hit = stage.Hit(coords);
        return NezUiHitTest.IsDescendantOf(hit, _combatPanelScroll);
    }

    public void UpdateSnapshot(CompactCombatConditionSnapshot snapshot)
    {
        _latest = snapshot ?? throw new ArgumentNullException(nameof(snapshot));

        UpdateBloodMeter(snapshot.Blood);
        UpdateRecentHit(snapshot.RecentHit);
        _bodySilhouetteView?.Update(snapshot);
        RebuildWarnings(snapshot.InternalWarnings);
        RebuildEffects(snapshot.ActivePenalties, snapshot.ActiveSpecialEffects);
        RefreshDetailPanel();
    }

    private void UpdateBloodMeter(CompactBloodSnapshot blood)
    {
        if (_bloodMeter is null)
            return;

        _bloodMeter.SetBloodFillRatio((float)Math.Clamp(blood.BloodRatio, 0.0, 1.0));
        _bloodMeter.SetDetailSelected(_detailKind == DetailKind.Blood);
    }

    private void UpdateRecentHit(CompactRecentHitSnapshot hit)
    {
        if (_recentHitLabel is null)
            return;

        if (!hit.HasRecentHit)
        {
            _recentHitLabel.SetText("No recent hit.");
            _recentHitLabel.SetFontColor(Color.LightGray);
            return;
        }

        var organs = hit.LastOrgansHit.Count == 0
            ? "-"
            : string.Join(", ", hit.LastOrgansHit);
        var specials = hit.LastSpecialEffectsTriggered.Count == 0
            ? "-"
            : string.Join(", ", hit.LastSpecialEffectsTriggered);
        _recentHitLabel.SetText(
            $"Result: {hit.LastHitResult}\n" +
            $"Part: {hit.LastHitBodyPart}\n" +
            $"Damage: {hit.LastDamageAfterArmour:F2}\n" +
            $"Wound: {hit.LastWoundSeverity}\n" +
            $"Bleed Delta: {hit.LastBleedDelta:F3} L/s\n" +
            $"Organs: {organs}\n" +
            $"Armour: {hit.LastArmourOutcome}\n" +
            $"Special: {specials}");
        _recentHitLabel.SetFontColor(hit.LastHitResult == CompactRecentHitResult.Fatal
            ? Color.IndianRed
            : Color.WhiteSmoke);
    }

    private void OnBodyPartSelectedFromSilhouette(EntityId partId)
    {
        _detailKind = DetailKind.BodyPart;
        _selectedBodyPartId = partId;
        if (_bodySilhouetteView is not null)
            _bodySilhouetteView.SelectedPartId = partId;
        if (_latest is not null)
        {
            _bodySilhouetteView?.Update(_latest);
            UpdateBloodMeter(_latest.Blood);
        }

        RefreshDetailPanel();
    }

    private void OnBloodMeterClicked()
    {
        _detailKind = DetailKind.Blood;
        _selectedBodyPartId = null;
        if (_bodySilhouetteView is not null)
            _bodySilhouetteView.SelectedPartId = null;
        if (_latest is not null)
        {
            _bodySilhouetteView?.Update(_latest);
            UpdateBloodMeter(_latest.Blood);
        }

        RefreshDetailPanel();
    }

    private void RebuildWarnings(IReadOnlyList<CompactInternalWarningSnapshot> warnings)
    {
        if (_warningsTable is null)
            return;

        _warningsTable.ClearChildren();
        if (warnings.Count == 0)
        {
            _warningsTable.Add(new Label("No active warnings", _smallStyle).SetFontColor(Color.LightGray)).Left();
            return;
        }

        foreach (var warning in warnings)
        {
            var suffix = string.IsNullOrWhiteSpace(warning.Countdown)
                ? string.Empty
                : $" ({warning.Countdown})";
            var label = new Label($"- {warning.Label}{suffix}", _smallStyle);
            label.SetWrap(true);
            label.SetFontColor(ColorForWarning(warning.Severity));
            _warningsTable.Add(label).Width(320).Left();
            _warningsTable.Row().SetPadTop(2);
        }
    }

    private void RebuildEffects(IReadOnlyList<string> penalties, IReadOnlyList<string> specials)
    {
        if (_effectsTable is null)
            return;

        _effectsTable.ClearChildren();
        var hasAny = false;
        foreach (var penalty in penalties)
        {
            hasAny = true;
            _effectsTable.Add(new Label($"- {penalty}", _smallStyle).SetFontColor(Color.LightSalmon)).Width(320).Left();
            _effectsTable.Row().SetPadTop(2);
        }

        foreach (var effect in specials)
        {
            hasAny = true;
            _effectsTable.Add(new Label($"- {effect}", _smallStyle).SetFontColor(Color.Khaki)).Width(320).Left();
            _effectsTable.Row().SetPadTop(2);
        }

        if (!hasAny)
            _effectsTable.Add(new Label("No active penalties", _smallStyle).SetFontColor(Color.LightGray)).Left();
    }

    private void RefreshDetailPanel()
    {
        if (_bodyDetailLabel is null || _latest is null)
            return;

        if (_detailKind == DetailKind.Blood)
        {
            var blood = _latest.Blood;
            _bodyDetailLabel.SetText(FormatBloodDetailText(blood));
            _bodyDetailLabel.SetFontColor(blood.BloodLossState == CompactBloodLossState.CriticalLoss
                ? Color.IndianRed
                : Color.WhiteSmoke);
            return;
        }

        CompactBodyPartStateSnapshot? selected = null;
        if (_detailKind == DetailKind.BodyPart && _selectedBodyPartId.HasValue)
        {
            foreach (var body in _latest.BodyPartStates)
            {
                if (body.BodyPartId == _selectedBodyPartId.Value)
                {
                    selected = body;
                    break;
                }
            }
        }

        if (selected is null)
        {
            _detailKind = DetailKind.None;
            if (_bodySilhouetteView is not null)
                _bodySilhouetteView.SelectedPartId = null;
            _bodyDetailLabel.SetText("Select a body part or the blood bar for details.");
            _bodyDetailLabel.SetFontColor(Color.LightGray);
            if (_bloodMeter is not null)
                _bloodMeter.SetDetailSelected(false);
            return;
        }

        if (_bodySilhouetteView is not null)
            _bodySilhouetteView.SelectedPartId = selected.BodyPartId;

        var organSummary = BuildLinkedOrganSummary(selected.LinkedOrgans);
        _bodyDetailLabel.SetText(
            $"Detail: {selected.DisplayName}\n" +
            $"PartType: {selected.PartType} (Side {selected.SideIndex}, #{selected.InstanceOrdinalWithinType + 1})\n" +
            $"State: {selected.WorstVisibleWoundState}\n" +
            $"Severed: {(selected.IsSevered ? "Yes" : "No")}  Present: {(selected.IsPresent ? "Yes" : "No")}\n" +
            $"Armour: {selected.ArmourState}\n" +
            $"Bleed: {selected.BleedRate:F3} L/s\n" +
            $"Organs: {organSummary}");
        _bodyDetailLabel.SetFontColor(Color.WhiteSmoke);
        _bloodMeter?.SetDetailSelected(false);
    }

    private static string FormatBloodDetailText(CompactBloodSnapshot blood)
    {
        var pct = blood.TotalBloodLitres > 0.0
            ? blood.BloodRatio * 100.0
            : 0.0;
        return
            $"Blood: {blood.CurrentBloodLitres:F2}L / {blood.TotalBloodLitres:F2}L ({pct:F0}%)\n" +
            $"Bleed: {blood.TotalBleedRateLitresPerSec:F3} L/s\n" +
            $"State: {ToBloodStateLabel(blood.BloodLossState)}";
    }

    private static string BuildLinkedOrganSummary(IReadOnlyList<CompactLinkedOrganSnapshot> linkedOrgans)
    {
        if (linkedOrgans.Count == 0)
            return "-";

        var lines = new List<string>(linkedOrgans.Count);
        foreach (var organ in linkedOrgans)
        {
            var health = organ.OrganHealth.HasValue ? $"{organ.OrganHealth.Value * 100f:F0}%" : "-";
            lines.Add($"{organ.OrganType} {organ.StateLabel} ({health})");
        }

        return string.Join(", ", lines);
    }

    private static Color ColorForWarning(CompactInternalWarningSeverity severity)
    {
        return severity switch
        {
            CompactInternalWarningSeverity.Fatal => Color.IndianRed,
            CompactInternalWarningSeverity.Critical => Color.OrangeRed,
            CompactInternalWarningSeverity.High => Color.Orange,
            CompactInternalWarningSeverity.Medium => Color.Goldenrod,
            _ => Color.LightGray
        };
    }

    private static string ToBloodStateLabel(CompactBloodLossState state)
    {
        return state switch
        {
            CompactBloodLossState.Stable => "Stable",
            CompactBloodLossState.LosingSlowly => "Losing Slowly",
            CompactBloodLossState.LosingModerately => "Losing Moderately",
            CompactBloodLossState.LosingQuickly => "Losing Quickly",
            CompactBloodLossState.CriticalLoss => "Critical Loss",
            _ => "Unknown"
        };
    }
}

/// <summary>Tall thin blood-remaining meter beside the silhouette; click opens blood detail in the shared detail label.</summary>
internal sealed class CompactBloodMeterElement : Element, IInputListener
{
    public Action? OnClicked;

    private float _fillRatio;
    private bool _detailSelected;

    public override float PreferredWidth => 14f;

    public override float PreferredHeight => CompactSegmentedBodyView.PreferredSilhouettePanelHeight;

    public void SetBloodFillRatio(float ratio)
    {
        _fillRatio = Math.Clamp(ratio, 0f, 1f);
        Invalidate();
    }

    public void SetDetailSelected(bool selected)
    {
        _detailSelected = selected;
        Invalidate();
    }

    public override void Draw(Batcher batcher, float parentAlpha)
    {
        Validate();
        var px = GetX();
        var py = GetY();
        var w = GetWidth();
        var h = GetHeight();
        var alpha = parentAlpha * (color.A / 255f);
        var trackAi = Math.Clamp((int)(240 * alpha), 0, 255);
        batcher.DrawRect(px, py, w, h, new Color(18, 28, 42, trackAi));

        var fillH = h * _fillRatio;
        if (fillH >= 1f)
        {
            var fillAi = Math.Clamp((int)(255 * alpha), 0, 255);
            batcher.DrawRect(px, py + h - fillH, w, fillH, new Color(200, 35, 45, fillAi));
        }

        var borderAi = Math.Clamp((int)((_detailSelected ? 220 : 180) * alpha), 0, 255);
        var borderCol = _detailSelected
            ? new Color(255, 220, 120, borderAi)
            : new Color(0, 0, 0, borderAi);
        batcher.DrawHollowRect(px, py, w, h, borderCol);
    }

    void IInputListener.OnMouseEnter()
    {
    }

    void IInputListener.OnMouseExit()
    {
    }

    bool IInputListener.OnLeftMousePressed(Vector2 mousePos) => true;

    bool IInputListener.OnRightMousePressed(Vector2 mousePos) => false;

    void IInputListener.OnMouseMoved(Vector2 mousePos)
    {
    }

    void IInputListener.OnLeftMouseUp(Vector2 mousePos) => OnClicked?.Invoke();

    void IInputListener.OnRightMouseUp(Vector2 mousePos)
    {
    }

    bool IInputListener.OnMouseScrolled(int mouseWheelDelta) => false;
}
