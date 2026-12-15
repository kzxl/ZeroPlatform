using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Editors;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Combo editor item carrying optional image + display text + value.
    /// </summary>
    public sealed class ZImageComboBoxItem
    {
        public object? Value { get; set; }
        public string Text { get; set; } = string.Empty;
        public Image? Image { get; set; }

        public ZImageComboBoxItem() { }

        public ZImageComboBoxItem(object? value, string text, Image? image = null)
        {
            Value = value;
            Text = text;
            Image = image;
        }

        public override string ToString() => Text;
    }

    /// <summary>
    /// Image + text combo editor (<c>ZImageComboBoxEdit</c>).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Combo box editor with image and text items")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroComboBox.bmp")]
    public class ZImageComboBoxEdit : ControlBase, IZeroEditor
    {
        private readonly List<ZImageComboBoxItem> _items = new List<ZImageComboBoxItem>();
        private int _selectedIndex = -1;
        private readonly ComboBox _inner;

        public event EventHandler? EditValueChanged;
        public event EventHandler? SelectedIndexChanged;

        public ZImageComboBoxEdit()
        {
            Height = 28;
            _inner = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 22,
                IntegralHeight = false
            };
            _inner.DrawItem += OnDrawItem;
            _inner.SelectedIndexChanged += (s, e) =>
            {
                _selectedIndex = _inner.SelectedIndex;
                IsModified = true;
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            };
            Controls.Add(_inner);
            ZeroTheme.ThemeChanged += (s, e) => ApplyTheme();
            ApplyTheme();
        }

        [Browsable(false)]
        public IList<ZImageComboBoxItem> Items => _items;

        [Browsable(false)]
        public object? EditValue
        {
            get => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex].Value : null;
            set
            {
                int idx = _items.FindIndex(i => Equals(i.Value, value));
                SelectedIndex = idx;
            }
        }

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                _selectedIndex = value;
                if (_inner.SelectedIndex != value && value >= -1 && value < _inner.Items.Count)
                    _inner.SelectedIndex = value;
            }
        }

        public bool IsModified { get; set; }
        public bool ReadOnly
        {
            get => !_inner.Enabled;
            set => _inner.Enabled = !value;
        }

        public void Reset() { SelectedIndex = -1; IsModified = false; }
        public void Clear() => Reset();

        public void RefreshItems()
        {
            _inner.BeginUpdate();
            _inner.Items.Clear();
            foreach (var item in _items)
                _inner.Items.Add(item);
            _inner.EndUpdate();
            if (_selectedIndex >= 0 && _selectedIndex < _inner.Items.Count)
                _inner.SelectedIndex = _selectedIndex;
        }

        private void OnDrawItem(object? sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0 || e.Index >= _items.Count) return;
            var item = _items[e.Index];
            int x = e.Bounds.X + 4;
            if (item.Image != null)
            {
                e.Graphics.DrawImage(item.Image, x, e.Bounds.Y + 2, 16, 16);
                x += 20;
            }
            TextRenderer.DrawText(e.Graphics, item.Text, Font,
                new Rectangle(x, e.Bounds.Y, e.Bounds.Width - x, e.Bounds.Height),
                e.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        }

        private void ApplyTheme()
        {
            _inner.BackColor = ZeroTheme.Colors.Surface;
            _inner.ForeColor = ZeroTheme.Colors.TextPrimary;
            BackColor = ZeroTheme.Colors.Surface;
        }
    }
}
