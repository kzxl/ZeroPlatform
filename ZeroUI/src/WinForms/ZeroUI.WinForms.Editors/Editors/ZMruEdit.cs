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
    /// Most-recently-used text editor with dropdown history.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Text editor that remembers recent values")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroTextEdit.bmp")]
    public class ZMruEdit : ControlBase, IZeroEditor
    {
        private readonly ComboBox _inner = new ComboBox { Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat };
        private readonly List<string> _history = new List<string>();
        private int _maxHistory = 12;

        public event EventHandler? EditValueChanged;

        public ZMruEdit()
        {
            Height = 28;
            _inner.DropDownStyle = ComboBoxStyle.DropDown;
            _inner.TextChanged += (s, e) =>
            {
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            };
            _inner.Leave += (s, e) => RememberCurrent();
            Controls.Add(_inner);
            ZeroTheme.ThemeChanged += (s, e) => ApplyTheme();
            ApplyTheme();
        }

        [DefaultValue(12)]
        public int MaxHistory
        {
            get => _maxHistory;
            set => _maxHistory = Math.Max(1, value);
        }

        [Browsable(false)]
        public object? EditValue
        {
            get => _inner.Text;
            set => _inner.Text = value?.ToString() ?? string.Empty;
        }

        public bool IsModified { get; set; }
        public bool ReadOnly
        {
            get => _inner.DropDownStyle == ComboBoxStyle.Simple && !_inner.Enabled;
            set => _inner.Enabled = !value;
        }

        public void Reset() { _inner.Text = string.Empty; IsModified = false; }
        public void Clear() => Reset();

        public void RememberCurrent()
        {
            string text = _inner.Text?.Trim() ?? string.Empty;
            if (text.Length == 0) return;
            _history.RemoveAll(h => string.Equals(h, text, StringComparison.OrdinalIgnoreCase));
            _history.Insert(0, text);
            while (_history.Count > _maxHistory)
                _history.RemoveAt(_history.Count - 1);
            _inner.Items.Clear();
            foreach (var h in _history)
                _inner.Items.Add(h);
        }

        private void ApplyTheme()
        {
            _inner.BackColor = ZeroTheme.Colors.Surface;
            _inner.ForeColor = ZeroTheme.Colors.TextPrimary;
            BackColor = ZeroTheme.Colors.Surface;
        }
    }
}
