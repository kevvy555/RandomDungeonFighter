using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

internal sealed class CompactCombatConditionPanel
{
    private readonly LabelStyle _smallStyle;
    private readonly LabelStyle _mediumStyle;
    private readonly TextButtonStyle _buttonStyle;

    private Table? _root;
    private Label? _bloodLabel;
    private Label? _recentHitLabel;
    private Label? _bodyDetailLabel;
    private CompactSegmentedBodyView? _bodySilhouetteView;
    private Table? _warningsTable;
    private Table? _effectsTable;
    private ScrollPane? _combatPanelScroll;

    private CompactCombatConditionSnapshot? _latest;
    private EntityId? _selectedBodyPartId;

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
        // Do not fix height: the silhouette plus expand UI is taller than the old 330px cap and was drawing over the detail label.
        panel.Add(_bodySilhouetteView.Build()).Width(340).Top().Left();
        panel.Row().SetPadTop(10);

        _bodyDetailLabel = new Label("Select a body part for details.", _smallStyle);
        _bodyDetailLabel.SetWrap(true);
        panel.Add(_bodyDetailLabel).Width(330).Left();
        panel.Row().SetPadTop(6);

        panel.Add(new Label("Blood", _smallStyle).SetFontColor(Color.LightCoral)).Left();
        panel.Row().SetPadTop(2);
        _bloodLabel = new Label("Blood: -", _smallStyle);
        _bloodLabel.SetWrap(true);
        panel.Add(_bloodLabel).Width(330).Left();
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
    }

    /// <summary>
    /// True when the pointer is over the combat condition panel subtree (including nested scroll areas),
    /// so game-level scroll zoom can be suppressed while the wheel is used for HUD scrolling.
    /// </summary>
    public bool IsMouseOverCombatPanel(Vector2 screenMousePosition)
    {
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

        UpdateBlood(snapshot.Blood);
        UpdateRecentHit(snapshot.RecentHit);
        _bodySilhouetteView?.Update(snapshot);
        RebuildWarnings(snapshot.InternalWarnings);
        RebuildEffects(snapshot.ActivePenalties, snapshot.ActiveSpecialEffects);
        RefreshSelectedBodyPartDetail();
    }

    private void UpdateBlood(CompactBloodSnapshot blood)
    {
        if (_bloodLabel is null)
            return;

        _bloodLabel.SetText(
            $"Blood: {blood.CurrentBloodLitres:F2}L / {blood.TotalBloodLitres:F2}L ({blood.BloodRatio * 100.0:F0}%)\n" +
            $"Bleed: {blood.TotalBleedRateLitresPerSec:F3} L/s\n" +
            $"State: {ToBloodStateLabel(blood.BloodLossState)}");
        _bloodLabel.SetFontColor(blood.BloodLossState == CompactBloodLossState.CriticalLoss
            ? Color.IndianRed
            : Color.WhiteSmoke);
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
        _selectedBodyPartId = partId;
        if (_bodySilhouetteView is not null)
            _bodySilhouetteView.SelectedPartId = partId;
        if (_latest is not null)
            _bodySilhouetteView?.Update(_latest);
        RefreshSelectedBodyPartDetail();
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

    private void RefreshSelectedBodyPartDetail()
    {
        if (_bodyDetailLabel is null || _latest is null)
            return;

        CompactBodyPartStateSnapshot? selected = null;
        if (_selectedBodyPartId.HasValue)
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
            if (_bodySilhouetteView is not null)
                _bodySilhouetteView.SelectedPartId = null;
            _bodyDetailLabel.SetText("Select a body part for details.");
            _bodyDetailLabel.SetFontColor(Color.LightGray);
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
