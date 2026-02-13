using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.Desktop.UI;

public class DropDown
{
    private List<string> _items = new();
    private int _selectedIndex = 0;
    private bool _isExpanded = false;
    private List<Rectangle> _itemRects = new();

    public List<string> Items
    {
        get => _items;
        set => _items = value ?? new List<string>();
    }

    public int SelectedIndex
    {
        get => _selectedIndex;
        set => _selectedIndex = Math.Clamp(value, 0, Math.Max(_items.Count - 1, 0));
    }

    public string SelectedItem
    {
        get => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : "";
        set
        {
            var index = _items.IndexOf(value);
            if (index >= 0)
                _selectedIndex = index;
        }
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set => _isExpanded = value;
    }

    public List<Rectangle> ItemRects => _itemRects;

    public void Toggle()
    {
        if (_items.Count > 0)
            _isExpanded = !_isExpanded;
    }

    public void Expand()
    {
        if (_items.Count > 0)
            _isExpanded = true;
    }

    public void Collapse()
    {
        _isExpanded = false;
    }

    public void SelectItem(int index)
    {
        if (index >= 0 && index < _items.Count)
        {
            _selectedIndex = index;
            _isExpanded = false;
        }
    }

    public void SelectNext()
    {
        if (_items.Count > 0)
            _selectedIndex = Math.Min(_selectedIndex + 1, _items.Count - 1);
    }

    public void SelectPrevious()
    {
        if (_items.Count > 0)
            _selectedIndex = Math.Max(_selectedIndex - 1, 0);
    }

    public void ClearItems()
    {
        _items.Clear();
        _selectedIndex = 0;
        _isExpanded = false;
        _itemRects.Clear();
    }

    public void AddItem(string item)
    {
        _items.Add(item);
    }

    public void RemoveItem(string item)
    {
        _items.Remove(item);
        if (_selectedIndex >= _items.Count)
            _selectedIndex = Math.Max(_items.Count - 1, 0);
    }

    public void RemoveAt(int index)
    {
        if (index >= 0 && index < _items.Count)
        {
            _items.RemoveAt(index);
            if (_selectedIndex >= _items.Count)
                _selectedIndex = Math.Max(_items.Count - 1, 0);
        }
    }
}
