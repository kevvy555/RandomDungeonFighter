using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// A debug-only UI panel that displays a checkbox for each external <see cref="BodyPartType"/>.
/// Checked types are rendered at 50% alpha in the per-limb creature renderer.
/// The panel is placed middle-left and only visible when <see cref="RenderModeState.IsDebugMode"/> is true.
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

    private readonly HashSet<BodyPartType> _transparentTypes = new();
    private Table? _root;

    /// <summary>
    /// The set of body part types currently marked as transparent (50% alpha).
    /// </summary>
    public HashSet<BodyPartType> TransparentTypes => _transparentTypes;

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

        var header = new Label("Limb Transparency");
        header.SetFontColor(Color.Cyan);
        panel.Add(header).Left().SetPadBottom(4);
        panel.Row();

        foreach (var partType in ExternalParts)
        {
            var cb = new CheckBox(partType.ToString(), checkBoxStyle);
            cb.IsChecked = false;
            cb.OnChanged += isChecked =>
            {
                if (isChecked)
                    _transparentTypes.Add(partType);
                else
                    _transparentTypes.Remove(partType);
            };
            panel.Add(cb).Left().SetPadTop(2);
            panel.Row();
        }

        _root.Add(panel).SetPadLeft(10);
        _root.SetVisible(false);
    }

    /// <summary>
    /// Updates visibility based on the current debug mode state.
    /// Call each frame from the scene update loop.
    /// </summary>
    public void UpdateVisibility()
    {
        _root?.SetVisible(RenderModeState.IsDebugMode);
    }
}
