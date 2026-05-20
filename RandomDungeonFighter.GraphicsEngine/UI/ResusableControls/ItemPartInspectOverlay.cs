using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

/// <summary>
/// Full-screen scrollable inspect overlay shared by inventory Inspect and floor Shift+right-click.
/// </summary>
public sealed class ItemPartInspectOverlay
{
    private const float Pad = 16f;
    private const float SectionGap = 10f;
    private const float ReferencePopupWidthPct = 0.70f;
    private const float ReferencePopupHeightPct = 0.70f;

    private static readonly Color GoldColor = new(255, 215, 0);
    private static readonly Color AttrLabelColor = new(180, 175, 160);
    private static readonly Color AttrValueColor = Color.White;

    private readonly GameSkin _skin;
    private readonly LabelStyle _fontSmallStyle;
    private readonly SpriteAtlas? _forgeAtlas;

    private Table? _root;
    private Table? _bodyTable;
    private FancyLabel? _titleLabel;
    private AtlasTextButton? _btnClose;

    public bool IsOpen => _root?.IsVisible() ?? false;

    public ItemPartInspectOverlay(GameSkin skin, LabelStyle fontSmallStyle, SpriteAtlas? forgeAtlas)
    {
        _skin = skin;
        _fontSmallStyle = fontSmallStyle;
        _forgeAtlas = forgeAtlas;
    }

    public void AddToStage(Stage stage)
    {
        var screenW = Screen.Width;
        var screenH = Screen.Height;
        var refPopupW = screenW * ReferencePopupWidthPct;
        var refPopupH = screenH * ReferencePopupHeightPct;

        _root = stage.AddElement(new Table());
        _root.SetFillParent(true);
        _root.SetVisible(false);
        _root.SetTouchable(Touchable.Disabled);
        _root.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 150)));

        var inner = new Table();
        inner.Top().Left();
        inner.Pad(Pad);
        var innerBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
        if (innerBorder != null)
        {
            innerBorder.MinWidth = 0;
            innerBorder.MinHeight = 0;
            inner.SetBackground(innerBorder);
        }
        else
        {
            inner.SetBackground(new PrimitiveDrawable(new Color(30, 27, 22)));
        }

        _titleLabel = new FancyLabel("INSPECT ITEM PARTS", _skin);
        _titleLabel.SetFontColor(GoldColor);
        inner.Add(_titleLabel).Center().SetExpandX();
        inner.Row().SetPadTop(SectionGap);

        _bodyTable = new Table();
        _bodyTable.Top().Left();
        var scroll = new ScrollPane(_bodyTable, _skin);
        scroll.SetFadeScrollBars(true);
        inner.Add(scroll).Expand().Fill()
            .SetMinHeight(Math.Min(screenH * 0.5f, 420f));
        inner.Row().SetPadTop(SectionGap);

        var footer = new Table();
        footer.Left();
        footer.Add().SetExpandX().SetFillX();
        _btnClose = MakeButton("Close");
        _btnClose.OnClicked += _ => Close();
        footer.Add(_btnClose).Right()
            .SetMinWidth(InventoryInspectLayout.CloseButtonMinWidth)
            .SetMinHeight(InventoryInspectLayout.CloseButtonMinHeight);
        inner.Add(footer).SetExpandX().SetFillX();

        var maxInnerW = Math.Min(screenW * 0.85f, refPopupW + 120f);
        var maxInnerH = Math.Min(screenH * 0.85f, refPopupH + 120f);
        _root.Add(inner).Center()
            .SetMaxWidth(maxInnerW).SetMaxHeight(maxInnerH);
    }

    public void ShowItem(ItemInstance item, IDefinitionStore? store)
    {
        Show(InventoryPartInspectFormatter.BuildSections(item, store), "INSPECT ITEM PARTS");
    }

    internal void Show(IReadOnlyList<PartInspectSection> sections, string title)
    {
        if (_root == null || _bodyTable == null)
            return;

        _titleLabel?.SetText(title);
        PopulateBody(sections);

        _root.SetVisible(true);
        _root.SetTouchable(Touchable.Enabled);
    }

    public void Close()
    {
        _root?.SetVisible(false);
        _root?.SetTouchable(Touchable.Disabled);
    }

    private void PopulateBody(IReadOnlyList<PartInspectSection> sections)
    {
        if (_bodyTable == null)
            return;

        _bodyTable.ClearChildren();
        foreach (var section in sections)
        {
            var head = new FancyLabel(section.Heading, _skin);
            head.SetFontColor(GoldColor);
            _bodyTable.Add(head).Left().SetExpandX();
            _bodyTable.Row().SetPadTop(4);

            foreach (var line in section.Lines)
            {
                var row = new Table();
                row.Left();
                var lbl = new FancyLabel(line.Label, _skin);
                lbl.SetFontColor(AttrLabelColor);
                row.Add(lbl).Left().SetExpandX().SetPadRight(8);
                var val = new FancyLabel(line.Value, _skin);
                val.SetFontColor(AttrValueColor);
                row.Add(val).Right();
                _bodyTable.Add(row).SetExpandX().SetFillX();
                _bodyTable.Row().SetPadTop(2);
            }

            _bodyTable.Row().SetPadTop(12);
        }
    }

    private AtlasTextButton MakeButton(string text)
    {
        var style = new TextButtonStyle
        {
            Font = _fontSmallStyle.Font,
            FontColor = new Color(230, 215, 181)
        };

        if (_forgeAtlas != null)
        {
            style.Up = UIDrawableManager.GetNineSlice(_forgeAtlas, "NotClickedButton2", 20, 20, 15, 15);
            style.Over = UIDrawableManager.GetNineSlice(_forgeAtlas, "ButtonHover2", 20, 20, 15, 15);
            style.Down = UIDrawableManager.GetNineSlice(_forgeAtlas, "ClickedButton2", 20, 20, 15, 15);
        }

        return new AtlasTextButton(text, style, Color.Black, new Vector2(2f, 2f), enableChecked: false);
    }
}
