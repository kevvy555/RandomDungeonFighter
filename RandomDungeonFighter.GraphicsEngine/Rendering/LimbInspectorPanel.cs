using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Debug-only left panel: select one <see cref="BodyPartType"/> at a time (checkboxes, exclusive),
/// track type-level hidden parts for rendering, and drive the player limb inspector keys.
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
    private Table? _root;
    private bool _suspendSelectionChanged;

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
        panel.Add(header).Left().SetPadBottom(2);
        panel.Row();

        var hint = new Label("Check = select | Arrows = rot/pitch | PgUp = hide | Ins = row | Back = all");
        hint.SetFontColor(Color.LightGray);
        panel.Add(hint).Left().SetPadBottom(4);
        panel.Row();

        foreach (var partType in InspectorPartOrder)
        {
            var localType = partType;
            var cb = new CheckBox(partType.ToString(), checkBoxStyle);
            cb.IsChecked = false;

            cb.OnChanged += isChecked => OnSelectionCheckboxChanged(localType, cb, isChecked);

            _selectionBoxes.Add(cb);
            panel.Add(cb).Left().SetPadTop(2);
            panel.Row();
        }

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

    /// <summary>
    /// Updates panel visibility based on the current creature debug mode state.
    /// Call each frame from the scene update loop.
    /// </summary>
    public void UpdateVisibility(bool isCreatureDebugMode)
    {
        _root?.SetVisible(isCreatureDebugMode);
    }
}
