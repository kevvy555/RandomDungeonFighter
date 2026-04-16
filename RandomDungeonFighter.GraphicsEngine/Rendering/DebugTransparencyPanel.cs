using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// A debug-only UI panel that displays a checkbox for each external <see cref="BodyPartType"/>.
/// Checked types are hidden completely from rendering.
/// The panel is placed middle-left and only visible when creature render mode is Debug.
/// </summary>
internal sealed class DebugTransparencyPanel
{
    private static readonly BodyPartType[] ExternalParts =
    [
        BodyPartType.Head,
        BodyPartType.Torso,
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
        BodyPartType.Mandible
    ];

    private readonly HashSet<BodyPartType> _hiddenTypes = new();
    private Table? _root;

    /// <summary>
    /// The set of body part types currently hidden from rendering.
    /// </summary>
    public HashSet<BodyPartType> HiddenTypes => _hiddenTypes;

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

        var header = new Label("Hide Limbs");
        header.SetFontColor(Color.Cyan);
        panel.Add(header).Left().SetPadBottom(4);
        panel.Row();

        foreach (var partType in ExternalParts)
        {
            var localPartType = partType; // Capture the current iteration value
            var cb = new CheckBox(partType.ToString(), checkBoxStyle);

            // Start with all parts hidden (checked = hidden)
            cb.IsChecked = true;
            _hiddenTypes.Add(localPartType);

            cb.OnChanged += isChecked =>
            {
                System.Diagnostics.Debug.WriteLine($"[DebugPanel] {localPartType} checkbox changed to {isChecked}");
                if (isChecked)
                {
                    _hiddenTypes.Add(localPartType);
                    System.Diagnostics.Debug.WriteLine($"[DebugPanel] Added {localPartType} to hidden set. Count: {_hiddenTypes.Count}");
                }
                else
                {
                    _hiddenTypes.Remove(localPartType);
                    System.Diagnostics.Debug.WriteLine($"[DebugPanel] Removed {localPartType} from hidden set. Count: {_hiddenTypes.Count}");
                }
            };
            panel.Add(cb).Left().SetPadTop(2);
            panel.Row();
        }

        _root.Add(panel).SetPadLeft(10);
        _root.SetVisible(false);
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
