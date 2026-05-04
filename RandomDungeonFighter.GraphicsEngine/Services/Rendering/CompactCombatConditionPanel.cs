using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

internal sealed class CompactCombatConditionPanel
{
    public enum WoundAction
    {
        Cut,
        Wound,
        Severe
    }

    private enum DetailKind
    {
        None,
        BodyPart,
        Blood
    }

    private readonly LabelStyle _smallStyle;
    private readonly LabelStyle _mediumStyle;
    private readonly TextButtonStyle _buttonStyle;
    private readonly Nez.UI.IDrawable? _detailIconDrawable;
    private readonly Nez.UI.IDrawable? _bloodIconDrawable;
    private readonly Nez.UI.IDrawable? _recentHitIconDrawable;
    private readonly Nez.UI.IDrawable? _warningsIconDrawable;
    private readonly Nez.UI.IDrawable? _penaltiesIconDrawable;
    private readonly CheckBoxStyle _checkBoxStyle;
    private readonly Func<string, Texture2D?> _loadTexture;
    private readonly Action<EntityId, WoundAction>? _onApplyWoundAction;

    private Table? _root;
    private CompactSegmentedBodyView? _bodySilhouetteView;
    private CompactBloodMeterElement? _bloodMeter;
    private Label? _contextHeaderLabel;
    private Image? _contextHeaderIcon;
    private Table? _contextContentTable;
    private Table? _recentHitTable;
    private Table? _warningsTable;
    private Table? _effectsTable;
    private ScrollPane? _combatPanelScroll;

    private CompactCombatConditionSnapshot? _latest;
    private EntityId? _selectedBodyPartId;
    private DetailKind _detailKind;
    private CheckBox? _woundViewCheck;
    private CheckBox? _armourViewCheck;
    private bool _suppressViewModeToggle;
    private bool _armourSilhouetteMode;

    public CompactCombatConditionPanel(
        LabelStyle smallStyle,
        LabelStyle mediumStyle,
        TextButtonStyle buttonStyle,
        Texture2D? detailIconTexture,
        Texture2D? bloodIconTexture,
        Texture2D? recentHitIconTexture,
        Texture2D? warningsIconTexture,
        Texture2D? penaltiesIconTexture,
        CheckBoxStyle checkBoxStyle,
        Func<string, Texture2D?> loadTexture,
        Action<EntityId, WoundAction>? onApplyWoundAction)
    {
        _smallStyle = smallStyle;
        _mediumStyle = mediumStyle;
        _buttonStyle = buttonStyle;
        _checkBoxStyle = checkBoxStyle;
        _loadTexture = loadTexture ?? (_ => null);
        _onApplyWoundAction = onApplyWoundAction;
        _detailIconDrawable = BuildIconDrawable(detailIconTexture);
        _bloodIconDrawable = BuildIconDrawable(bloodIconTexture);
        _recentHitIconDrawable = BuildIconDrawable(recentHitIconTexture);
        _warningsIconDrawable = BuildIconDrawable(warningsIconTexture);
        _penaltiesIconDrawable = BuildIconDrawable(penaltiesIconTexture);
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

        var shell = new Table();
        shell.SetBackground(new PrimitiveDrawable(BorderColor));
        shell.Pad(1f);
        shell.Defaults().Left();

        var panel = new Table();
        panel.SetBackground(new PrimitiveDrawable(PanelBackgroundColor));
        panel.Pad(8f);
        panel.Defaults().Left();

        panel.Add(CreateMediumLabel("COMBAT CONDITION", DefaultTextColor)).Left();
        panel.Row().SetPadTop(4);

        // Body silhouette first so the fixed outer viewport shows the full figure without scrolling past blood/hit text.
        panel.Add(CreateSmallLabel("BODY VISUAL", HeaderDetailColor)).Left();
        panel.Row().SetPadTop(2);

        var viewModeRow = new Table();
        viewModeRow.Left().Top();
        _woundViewCheck = new CheckBox("Wound view", _checkBoxStyle);
        _armourViewCheck = new CheckBox("Armour view", _checkBoxStyle);
        _woundViewCheck.IsChecked = true;
        _armourViewCheck.IsChecked = false;
        _armourSilhouetteMode = false;
        _woundViewCheck.OnChanged += OnWoundViewModeChanged;
        _armourViewCheck.OnChanged += OnArmourViewModeChanged;
        viewModeRow.Add(_woundViewCheck).Left().SetPadRight(12f);
        viewModeRow.Add(_armourViewCheck).Left();
        panel.Add(viewModeRow).Left();
        panel.Row().SetPadTop(4);

        _bodySilhouetteView = new CompactSegmentedBodyView(_buttonStyle, _smallStyle, _loadTexture);
        _bodySilhouetteView.OnPartSelected = OnBodyPartSelectedFromSilhouette;

        _bloodMeter = new CompactBloodMeterElement();
        _bloodMeter.OnClicked += OnBloodMeterClicked;

        var bodyAndBlood = new Table();
        bodyAndBlood.Top().Left();
        bodyAndBlood.Add(_bodySilhouetteView.Build()).Top().Left();
        bodyAndBlood.Add(_bloodMeter).Width(14f).Height(CompactSegmentedBodyView.PreferredSilhouettePanelHeight).Top().SetPadLeft(6f);
        panel.Add(bodyAndBlood).Top().Left();
        AddDivider(panel);

        panel.Add(CreateSectionHeaderRow(_detailIconDrawable, "DETAIL", HeaderDetailColor, out _contextHeaderLabel, out _contextHeaderIcon)).Width(330).Left();
        panel.Row().SetPadTop(2f);
        _contextContentTable = new Table();
        _contextContentTable.Top().Left();
        panel.Add(_contextContentTable).Width(330).Left();
        AddDivider(panel);

        panel.Add(CreateSectionHeaderRow(_recentHitIconDrawable, "RECENT HIT", HeaderDetailColor, out _, out _)).Width(330).Left();
        panel.Row().SetPadTop(2f);
        _recentHitTable = new Table();
        _recentHitTable.Top().Left();
        panel.Add(_recentHitTable).Width(330).Left();
        AddDivider(panel);

        panel.Add(CreateSectionHeaderRow(_warningsIconDrawable, "INTERNAL WARNINGS", HeaderWarningColor, out _, out _)).Width(330).Left();
        panel.Row().SetPadTop(2f);
        _warningsTable = new Table();
        _warningsTable.Top().Left();
        panel.Add(_warningsTable).Width(330).Left();
        AddDivider(panel);

        panel.Add(CreateSectionHeaderRow(_penaltiesIconDrawable, "ACTIVE PENALTIES", HeaderPenaltyColor, out _, out _)).Width(330).Left();
        panel.Row().SetPadTop(2f);
        _effectsTable = new Table();
        _effectsTable.Top().Left();
        panel.Add(_effectsTable).Width(330).Left();

        shell.Add(panel).Left().Top();

        var panelScroll = new ScrollPane(shell);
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

    public void UpdateSnapshot(CompactCombatConditionSnapshot snapshot, float deltaTime = 0f)
    {
        _latest = snapshot ?? throw new ArgumentNullException(nameof(snapshot));

        UpdateBloodMeter(snapshot.Blood);
        UpdateRecentHit(snapshot.RecentHit);
        _bodySilhouetteView?.Update(snapshot, deltaTime, _armourSilhouetteMode);
        RebuildWarnings(snapshot.InternalWarnings);
        RebuildEffects(snapshot.ActivePenalties, snapshot.ActiveSpecialEffects);
        RefreshDetailPanel();
    }

    private void OnWoundViewModeChanged(bool woundSelected)
    {
        if (_suppressViewModeToggle)
            return;
        if (woundSelected)
        {
            _suppressViewModeToggle = true;
            if (_armourViewCheck is not null)
                _armourViewCheck.IsChecked = false;
            _suppressViewModeToggle = false;
            _armourSilhouetteMode = false;
        }
        else if (_armourViewCheck is null || !_armourViewCheck.IsChecked)
        {
            _suppressViewModeToggle = true;
            if (_woundViewCheck is not null)
                _woundViewCheck.IsChecked = true;
            _suppressViewModeToggle = false;
            _armourSilhouetteMode = false;
        }

        RefreshSilhouetteAfterViewModeChange();
    }

    private void OnArmourViewModeChanged(bool armourSelected)
    {
        if (_suppressViewModeToggle)
            return;
        if (armourSelected)
        {
            _suppressViewModeToggle = true;
            if (_woundViewCheck is not null)
                _woundViewCheck.IsChecked = false;
            _suppressViewModeToggle = false;
            _armourSilhouetteMode = true;
        }
        else if (_woundViewCheck is null || !_woundViewCheck.IsChecked)
        {
            _suppressViewModeToggle = true;
            if (_woundViewCheck is not null)
                _woundViewCheck.IsChecked = true;
            _suppressViewModeToggle = false;
            _armourSilhouetteMode = false;
        }

        RefreshSilhouetteAfterViewModeChange();
    }

    private void RefreshSilhouetteAfterViewModeChange()
    {
        if (_latest is null || _bodySilhouetteView is null)
            return;
        UpdateBloodMeter(_latest.Blood);
        _bodySilhouetteView.Update(_latest, 0f, _armourSilhouetteMode);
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
        if (_recentHitTable is null)
            return;

        _recentHitTable.ClearChildren();
        if (!hit.HasRecentHit)
        {
            _recentHitTable.Add(CreateSmallLabel("No recent hit.", MutedValueColor)).Left();
            return;
        }

        var organs = hit.LastOrgansHit.Count == 0
            ? "-"
            : string.Join(", ", hit.LastOrgansHit);
        var specials = hit.LastSpecialEffectsTriggered.Count == 0
            ? "-"
            : string.Join(", ", hit.LastSpecialEffectsTriggered);

        AddKeyValueRow(_recentHitTable, "Result", hit.LastHitResult.ToString(), ColorForRecentHitResult(hit.LastHitResult));
        AddKeyValueRow(_recentHitTable, "Part", hit.LastHitBodyPart, DefaultTextColor);
        AddKeyValueRow(_recentHitTable, "Damage", $"{hit.LastDamageAfterArmour:F2}", DamageValueColor);
        AddKeyValueRow(_recentHitTable, "Wound", hit.LastWoundSeverity.ToString(), DamageValueColor);
        AddKeyValueRow(_recentHitTable, "Bleed Delta", $"{hit.LastBleedDelta:F3} L/s", InfoValueColor);
        AddKeyValueRow(_recentHitTable, "Organs", organs, DefaultTextColor, wrapValue: true);
        AddKeyValueRow(_recentHitTable, "Armour", hit.LastArmourOutcome, AccentValueColor);
        AddKeyValueRow(
            _recentHitTable,
            "Armour bypass",
            hit.LastArmourPartialCoverageBypassed ? "Yes" : "No",
            InfoValueColor);
        AddKeyValueRow(_recentHitTable, "Special", specials, DefaultTextColor, wrapValue: true);
    }

    private void OnBodyPartSelectedFromSilhouette(EntityId partId)
    {
        _detailKind = DetailKind.BodyPart;
        _selectedBodyPartId = partId;
        if (_bodySilhouetteView is not null)
            _bodySilhouetteView.SelectedPartId = partId;
        if (_latest is not null)
        {
            _bodySilhouetteView?.Update(_latest, 0f, _armourSilhouetteMode);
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
            _bodySilhouetteView?.Update(_latest, 0f, _armourSilhouetteMode);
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
            _warningsTable.Add(CreateSmallLabel("No active warnings", MutedValueColor)).Left();
            return;
        }

        foreach (var warning in warnings)
        {
            var suffix = string.IsNullOrWhiteSpace(warning.Countdown)
                ? string.Empty
                : $" ({warning.Countdown})";
            var label = CreateSmallLabel($"- {warning.Label}{suffix}", ColorForWarning(warning.Severity));
            label.SetWrap(true);
            _warningsTable.Add(label).Width(330).Left();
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
            _effectsTable.Add(CreateSmallLabel($"- {penalty}", DamageValueColor)).Width(330).Left();
            _effectsTable.Row().SetPadTop(2);
        }

        foreach (var effect in specials)
        {
            hasAny = true;
            _effectsTable.Add(CreateSmallLabel($"- {effect}", AccentValueColor)).Width(330).Left();
            _effectsTable.Row().SetPadTop(2);
        }

        if (!hasAny)
            _effectsTable.Add(CreateSmallLabel("No active penalties", MutedValueColor)).Left();
    }

    private void RefreshDetailPanel()
    {
        if (_contextContentTable is null || _latest is null)
            return;

        _contextContentTable.ClearChildren();
        if (_detailKind == DetailKind.Blood)
        {
            var blood = _latest.Blood;
            SetContextHeaderForBlood(true);
            AddKeyValueRow(_contextContentTable, "Blood", $"{blood.CurrentBloodLitres:F2}L / {blood.TotalBloodLitres:F2}L", DefaultTextColor);
            AddKeyValueRow(_contextContentTable, "Bleed", $"{blood.TotalBleedRateLitresPerSec:F3} L/s", InfoValueColor);
            AddKeyValueRow(_contextContentTable, "State", ToBloodStateLabel(blood.BloodLossState), ColorForBloodState(blood.BloodLossState));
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
            SetContextHeaderForBlood(false);
            _contextContentTable.Add(CreateSmallLabel("Select a body part or the blood bar for details.", MutedValueColor)).Width(330).Left();
            if (_bloodMeter is not null)
                _bloodMeter.SetDetailSelected(false);
            return;
        }

        if (_bodySilhouetteView is not null)
            _bodySilhouetteView.SelectedPartId = selected.BodyPartId;

        SetContextHeaderForBlood(false);
        AddKeyValueRow(_contextContentTable, "Detail", selected.DisplayName, DefaultTextColor);
        AddKeyValueRow(_contextContentTable, "PartType", selected.PartType.ToString(), DefaultTextColor);
        AddKeyValueRow(_contextContentTable, "State", selected.WorstVisibleWoundState.ToString(), DamageValueColor);
        AddKeyValueRow(_contextContentTable, "Severed", selected.IsSevered ? "Yes" : "No", selected.IsSevered ? DamageValueColor : HealthyValueColor);
        AddKeyValueRow(_contextContentTable, "Present", selected.IsPresent ? "Yes" : "No", selected.IsPresent ? HealthyValueColor : DamageValueColor);
        AddKeyValueRow(
            _contextContentTable,
            "Armour",
            FormatArmourDetailValue(selected),
            selected.ArmourState == CompactArmourState.Absent ? MutedValueColor : AccentValueColor);
        AddArmourLayerDetailRows(_contextContentTable, selected);
        AddKeyValueRow(_contextContentTable, "Bleed", $"{selected.BleedRate:F3} L/s", InfoValueColor);
        AddLinkedOrganRows(_contextContentTable, selected.LinkedOrgans);
        AddWoundActionButtons(_contextContentTable, selected.BodyPartId);
        _bloodMeter?.SetDetailSelected(false);
    }

    private void AddWoundActionButtons(Table table, EntityId bodyPartId)
    {
        if (_onApplyWoundAction is null)
            return;

        table.Row().SetPadTop(6f);
        table.Add(CreateSmallLabel("Apply wound:", MutedLabelColor)).Left();
        table.Row().SetPadTop(3f);

        var row = new Table();
        row.Left().Top();
        row.Add(CreateWoundActionButton("Cut", bodyPartId, WoundAction.Cut)).Width(100f).Left().SetPadRight(4f);
        row.Add(CreateWoundActionButton("Wound", bodyPartId, WoundAction.Wound)).Width(100f).Left().SetPadRight(4f);
        row.Add(CreateWoundActionButton("Severe", bodyPartId, WoundAction.Severe)).Width(100f).Left();
        table.Add(row).Width(330f).Left();
        table.Row().SetPadTop(2f);
    }

    private TextButton CreateWoundActionButton(string text, EntityId bodyPartId, WoundAction action)
    {
        var style = _buttonStyle.Clone();
        style.FontColor = Color.White;
        style.DownFontColor = Color.White;
        style.OverFontColor = Color.White;

        var button = new TextButton(text, style);
        button.SetColor(new Color(190, 45, 45));
        button.OnClicked += _ => _onApplyWoundAction?.Invoke(bodyPartId, action);
        return button;
    }

    private static Color ColorForWarning(CompactInternalWarningSeverity severity)
    {
        return severity switch
        {
            CompactInternalWarningSeverity.Fatal => DamageValueColor,
            CompactInternalWarningSeverity.Critical => new Color(235, 128, 70),
            CompactInternalWarningSeverity.High => HeaderWarningColor,
            CompactInternalWarningSeverity.Medium => new Color(180, 155, 105),
            _ => MutedValueColor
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

    private static readonly Color PanelBackgroundColor = new(0x0f, 0x15, 0x1b);
    private static readonly Color BorderColor = new(58, 72, 88, 220);
    private static readonly Color DefaultTextColor = new(232, 236, 241);
    private static readonly Color MutedLabelColor = new(155, 173, 191);
    private static readonly Color MutedValueColor = new(122, 132, 144);
    private static readonly Color HeaderDetailColor = new(0x8e, 0xc6, 0xff);
    private static readonly Color HeaderBloodColor = new(0xe2, 0x62, 0x53);
    private static readonly Color HeaderWarningColor = new(0xe6, 0xba, 0x5c);
    private static readonly Color HeaderPenaltyColor = new(0x94, 0x69, 0xc6);
    private static readonly Color HealthyValueColor = new(0x66, 0xcb, 0x5d);
    private static readonly Color DamageValueColor = new(0xe2, 0x62, 0x53);
    private static readonly Color InfoValueColor = new(0x8e, 0xc6, 0xff);
    private static readonly Color AccentValueColor = new(0x94, 0x69, 0xc6);

    private static Nez.UI.IDrawable? BuildIconDrawable(Texture2D? texture)
    {
        if (texture is null)
            return null;
        return new SpriteDrawable(texture);
    }

    private static Color ColorForRecentHitResult(CompactRecentHitResult result)
    {
        return result switch
        {
            CompactRecentHitResult.Fatal => DamageValueColor,
            CompactRecentHitResult.Severed => DamageValueColor,
            CompactRecentHitResult.Hit => DamageValueColor,
            CompactRecentHitResult.Blocked => AccentValueColor,
            CompactRecentHitResult.Miss => MutedValueColor,
            _ => DefaultTextColor
        };
    }

    private static Color ColorForBloodState(CompactBloodLossState state)
    {
        return state switch
        {
            CompactBloodLossState.Stable => HealthyValueColor,
            CompactBloodLossState.LosingSlowly => InfoValueColor,
            CompactBloodLossState.LosingModerately => HeaderWarningColor,
            CompactBloodLossState.LosingQuickly => new Color(235, 128, 70),
            CompactBloodLossState.CriticalLoss => DamageValueColor,
            _ => MutedValueColor
        };
    }

    private void AddDivider(Table panel)
    {
        panel.Row().SetPadTop(6f);
        var divider = new Table();
        divider.SetBackground(new PrimitiveDrawable(BorderColor));
        panel.Add(divider).Width(340).Height(1f).Left();
        panel.Row().SetPadTop(6f);
    }

    private Table CreateSectionHeaderRow(
        Nez.UI.IDrawable? icon,
        string text,
        Color color,
        out Label? headerLabel,
        out Image? headerIcon)
    {
        var row = new Table();
        row.Left().Top();

        headerIcon = null;
        if (icon is not null)
        {
            headerIcon = new Image(icon);
            row.Add(headerIcon).Size(14f, 14f).Left().SetPadRight(6f);
        }

        headerLabel = CreateSmallLabel(text, color);
        row.Add(headerLabel).Left();
        return row;
    }

    private void SetContextHeaderForBlood(bool bloodMode)
    {
        if (_contextHeaderLabel is null)
            return;

        _contextHeaderLabel.SetText(bloodMode ? "BLOOD" : "DETAIL");
        _contextHeaderLabel.SetFontColor(bloodMode ? HeaderBloodColor : HeaderDetailColor);
        if (_contextHeaderIcon is not null)
            _contextHeaderIcon.SetDrawable(bloodMode ? _bloodIconDrawable : _detailIconDrawable);
    }

    private void AddKeyValueRow(Table table, string label, string value, Color valueColor, bool wrapValue = false)
    {
        var row = new Table();
        row.Left().Top();

        var labelText = string.IsNullOrWhiteSpace(label) ? string.Empty : $"{label}:";
        var labelElement = CreateSmallLabel(labelText, MutedLabelColor);
        var valueElement = CreateSmallLabel(string.IsNullOrWhiteSpace(value) ? "-" : value, valueColor);
        valueElement.SetWrap(wrapValue);

        row.Add(labelElement).Width(110f).Left().Top();
        row.Add(valueElement).Width(220f).Left().Top();

        table.Add(row).Width(330f).Left();
        table.Row().SetPadTop(2f);
    }

    /// <summary>
    /// Shows only the percentage of durability lost for this body part armour state.
    /// </summary>
    private void AddArmourLayerDetailRows(Table table, CompactBodyPartStateSnapshot selected)
    {
        if (selected.ArmourLayers.Count == 0)
            return;

        AddKeyValueRow(table, "Armour layers", string.Empty, MutedLabelColor);
        for (var i = 0; i < selected.ArmourLayers.Count; i++)
        {
            var layer = selected.ArmourLayers[i];
            var name = string.IsNullOrWhiteSpace(layer.PartDisplayName)
                ? layer.MaterialCategory
                : layer.PartDisplayName;
            if (string.IsNullOrWhiteSpace(name))
                name = "Layer";
            var pct = layer.IsDestroyed
                ? "destroyed"
                : string.Create(CultureInfo.InvariantCulture, $"{layer.DurabilityRatio * 100f:F0}%");
            var value = string.Create(CultureInfo.InvariantCulture, $"{i + 1}. {name} ({pct})");
            AddKeyValueRow(table, string.Empty, value, layer.IsDestroyed ? MutedValueColor : AccentValueColor, wrapValue: true);
        }
    }

    private static string FormatArmourDetailValue(CompactBodyPartStateSnapshot selected)
    {
        if (selected.ArmourState == CompactArmourState.Absent)
            return selected.ArmourState.ToString();

        var rem = selected.ArmourDurabilityRemaining;
        var max = selected.ArmourDurabilityMax;
        if (rem is null || max is null || max.Value <= 0.0)
            return selected.ArmourState.ToString();

        var damagePct = 100.0 * (1.0 - rem.Value / max.Value);
        damagePct = Math.Clamp(damagePct, 0.0, 100.0);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{damagePct:F1}% damage");
    }

    private void AddLinkedOrganRows(Table table, IReadOnlyList<CompactLinkedOrganSnapshot> linkedOrgans)
    {
        if (linkedOrgans.Count == 0)
        {
            AddKeyValueRow(table, "Organs", "-", MutedValueColor);
            return;
        }

        AddKeyValueRow(table, "Organs", string.Empty, DefaultTextColor);
        foreach (var organ in linkedOrgans)
        {
            var health = organ.OrganHealth.HasValue ? $"{organ.OrganHealth.Value * 100f:F0}%" : "-";
            var value = $"- {organ.OrganType} {organ.StateLabel} ({health})";
            AddKeyValueRow(table, string.Empty, value, ColorForWarning(organ.Severity), wrapValue: true);
        }
    }

    // Label.SetFontColor mutates LabelStyle.FontColor; skin styles are shared, so clone per label.
    private Label CreateSmallLabel(string text, Color fontColor)
    {
        var style = _smallStyle.Clone();
        style.FontColor = fontColor;
        return new Label(text, style);
    }

    private Label CreateMediumLabel(string text, Color fontColor)
    {
        var style = _mediumStyle.Clone();
        style.FontColor = fontColor;
        return new Label(text, style);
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
