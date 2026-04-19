using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Left panel for limb inspection: select one <see cref="BodyPartType"/> at a time (left checkbox,
/// exclusive), toggle part visibility (right checkbox, checked = visible), and drive the player
/// limb inspector keys. Works in both debug and full-graphics render modes.
/// </summary>
internal sealed class LimbInspectorPanel
{
    private static readonly BodyPartType[] InspectorPartOrder =
    [
        BodyPartType.Head,
        BodyPartType.Torso,
        BodyPartType.Shoulder,
        BodyPartType.UpperArm,
        BodyPartType.LowerArm,
        BodyPartType.Hand,
        BodyPartType.Finger,
        BodyPartType.UpperLeg,
        BodyPartType.LowerLeg,
        BodyPartType.Foot,
        BodyPartType.Toe,
        BodyPartType.Ear,
        BodyPartType.Nose,
        BodyPartType.Eye,
        BodyPartType.Tail,
        BodyPartType.Wing,
        BodyPartType.Antenna,
        BodyPartType.Mandible,
        BodyPartType.Brain,
        BodyPartType.Heart,
        BodyPartType.Lung,
        BodyPartType.Liver,
        BodyPartType.Kidney,
        BodyPartType.Stomach
    ];

    private readonly HashSet<BodyPartType> _hiddenTypes = new();
    private readonly List<CheckBox> _selectionBoxes = new();
    /// <summary>Parallel list to <see cref="_selectionBoxes"/>: one visibility checkbox per part type.</summary>
    private readonly List<(BodyPartType PartType, CheckBox Box)> _visibilityBoxes = new();
    /// <summary>Parallel list: one P/Y/R label per part type, updated each frame.</summary>
    private readonly List<(BodyPartType PartType, Label PyrLabel)> _pyrLabels = new();
    private Table? _root;
    private bool _suspendSelectionChanged;
    private bool _suspendVisibilityChanged;

    /// <summary>Types hidden from creature rendering (player + monsters).</summary>
    public HashSet<BodyPartType> HiddenTypes => _hiddenTypes;

    /// <summary>The type currently selected for keyboard adjustment, or null if none.</summary>
    public BodyPartType? SelectedPartType { get; private set; }

    /// <summary>
    /// Builds the panel UI and adds it to the given <paramref name="stage"/>.
    /// </summary>
    public void AddToStage(Stage stage, CheckBoxStyle checkBoxStyle)
    {
        _root = stage.AddElement(new Table());
        _root.SetFillParent(true);
        _root.Top().Left();
        _root.SetTouchable(Touchable.ChildrenOnly);

        var panel = new Table();
        panel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));
        panel.Pad(6).Top().Left();

        var header = new Label("Limb inspector");
        header.SetFontColor(Color.Cyan);
        panel.Add(header).Left().SetColspan(2).SetPadBottom(2);
        panel.Row();

        var hint = new Label("Sel = select | Vis = visible | Arrows = rot/pitch | Ins = row | Back = all");
        hint.SetFontColor(Color.LightGray);
        panel.Add(hint).Left().SetColspan(2).SetPadBottom(4);
        panel.Row();

        // Column headers
        var selHeader = new Label("Sel");
        selHeader.SetFontColor(Color.Yellow);
        panel.Add(selHeader).Left().SetPadRight(4);

        var visHeader = new Label("Vis");
        visHeader.SetFontColor(Color.LightGreen);
        panel.Add(visHeader).Left().SetPadRight(8);

        var pyrHeader = new Label("P / Y / R");
        pyrHeader.SetFontColor(Color.LightSteelBlue);
        panel.Add(pyrHeader).Left();
        panel.Row();

        foreach (var partType in InspectorPartOrder)
        {
            var localType = partType;

            // Left checkbox: selection
            var selCb = new CheckBox(partType.ToString(), checkBoxStyle);
            selCb.IsChecked = false;
            selCb.OnChanged += isChecked => OnSelectionCheckboxChanged(localType, selCb, isChecked);
            _selectionBoxes.Add(selCb);
            panel.Add(selCb).Left().SetPadTop(2).SetPadRight(8);

            // Middle checkbox: visibility (checked = visible, default on)
            var visCb = new CheckBox("", checkBoxStyle);
            visCb.IsChecked = true;
            visCb.OnChanged += isChecked => OnVisibilityCheckboxChanged(localType, isChecked);
            _visibilityBoxes.Add((localType, visCb));
            panel.Add(visCb).Left().SetPadTop(2).SetPadRight(8);

            // Right label: P / Y / R values
            var pyrLabel = new Label("P=0 Y=0 R=0");
            pyrLabel.SetFontColor(Color.LightSteelBlue);
            _pyrLabels.Add((localType, pyrLabel));
            panel.Add(pyrLabel).Left().SetPadTop(2);

            panel.Row();
        }

        // Reset all visible button
        panel.Row().SetPadTop(6);
        var resetBtn = new TextButton("Reset All Visible", new TextButtonStyle
        {
            Up = new PrimitiveDrawable(new Color(40, 40, 40, 200)),
            Over = new PrimitiveDrawable(new Color(60, 60, 60, 220)),
            Down = new PrimitiveDrawable(new Color(20, 20, 20, 220)),
            FontColor = Color.White,
        });
        resetBtn.OnClicked += _ => ResetAllVisible();
        panel.Add(resetBtn).SetColspan(3).SetExpandX().SetFillX().SetPadTop(4).SetMinHeight(28);

        _root.Add(panel).SetPadLeft(10);
        _root.SetVisible(false);
    }

    private void OnSelectionCheckboxChanged(BodyPartType partType, CheckBox source, bool isChecked)
    {
        if (_suspendSelectionChanged)
            return;

        if (isChecked)
        {
            _suspendSelectionChanged = true;
            SelectedPartType = partType;
            foreach (var other in _selectionBoxes)
            {
                if (!ReferenceEquals(other, source))
                    other.IsChecked = false;
            }
            _suspendSelectionChanged = false;
        }
        else if (SelectedPartType == partType)
        {
            SelectedPartType = null;
        }
    }

    private void OnVisibilityCheckboxChanged(BodyPartType partType, bool isVisible)
    {
        if (_suspendVisibilityChanged)
            return;

        if (isVisible)
            _hiddenTypes.Remove(partType);
        else
            _hiddenTypes.Add(partType);
    }

    /// <summary>
    /// Clears all hidden types and resets every visibility checkbox to checked (visible).
    /// Works in both debug and full-graphics render modes.
    /// </summary>
    public void ResetAllVisible()
    {
        _suspendVisibilityChanged = true;
        _hiddenTypes.Clear();
        foreach (var (_, box) in _visibilityBoxes)
            box.IsChecked = true;
        _suspendVisibilityChanged = false;
    }

    /// <summary>
    /// Updates panel visibility. Pass <c>true</c> when the panel should be shown
    /// (whenever creatures are drawn: debug shapes or full graphics).
    /// </summary>
    public void UpdateVisibility(bool isVisible)
    {
        _root?.SetVisible(isVisible);
    }

    /// <summary>
    /// Refreshes the P/Y/R label for each body part row from the current inspector offsets.
    /// Call once per frame after <see cref="LimbInspectorRuntimeState.ApplyToPose"/> has run.
    /// Values are displayed in whole degrees for readability.
    /// </summary>
    public void RefreshPyrLabels(LimbInspectorRuntimeState state)
    {
        const float RadToDeg = 180f / MathF.PI;

        foreach (var (partType, label) in _pyrLabels)
        {
            // Accumulate pitch and rotation across all side instances of this part type.
            // Most parts have one instance; paired parts (arms, legs) show the average.
            var totalPitch = 0f;
            var totalRot = 0f;
            var count = 0;

            foreach (var kvp in state.Offsets)
            {
                if (kvp.Key.PartType != partType) continue;
                totalPitch += kvp.Value.Pitch;
                totalRot += kvp.Value.Rot;
                count++;
            }

            if (count == 0)
            {
                label.SetText("P=0 Y=0 R=0");
                label.SetFontColor(Color.LightSteelBlue);
            }
            else
            {
                var avgPitch = (totalPitch / count) * RadToDeg;
                var avgYaw   = (totalRot   / count) * RadToDeg;
                // Roll is not yet exposed via the runtime state (offsets only carry Rot/Pitch),
                // so display 0 for now and expand when roll offsets are added.
                label.SetText($"P={avgPitch:F0} Y={avgYaw:F0} R=0");
                label.SetFontColor(Color.LightYellow);
            }
        }
    }
}
