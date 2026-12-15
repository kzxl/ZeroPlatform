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
    /// Multi-select checked list box editor.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Checked list box for multi-value selection")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroCheckedComboBox.bmp")]
    public class ZCheckedListBox : ControlBase, IZeroEditor
    {
        private readonly CheckedListBox _list = new CheckedListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            CheckOnClick = true
        };

        public event EventHandler? EditValueChanged;
        public event ItemCheckEventHandler? ItemCheck;

        public ZCheckedListBox()
        {
            Height = 120;
            _list.ItemCheck += (s, e) =>
            {
                ItemCheck?.Invoke(this, e);
                BeginInvoke(new Action(() =>
                {
                    IsModified = true;
                    EditValueChanged?.Invoke(this, EventArgs.Empty);
                }));
            };
            Controls.Add(_list);
            ZeroTheme.ThemeChanged += (s, e) => ApplyTheme();
            ApplyTheme();
        }

        [Browsable(false)]
        public CheckedListBox.ObjectCollection Items => _list.Items;

        [Browsable(false)]
        public object? EditValue
        {
            get
            {
                var selected = new List<object>();
                foreach (var item in _list.CheckedItems)
                    selected.Add(item);
                return selected;
            }
            set
            {
                for (int i = 0; i < _list.Items.Count; i++)
                    _list.SetItemChecked(i, false);

                if (value is IEnumerable<object> objs)
                {
                    foreach (var obj in objs)
                    {
                        int idx = _list.Items.IndexOf(obj);
                        if (idx >= 0) _list.SetItemChecked(idx, true);
                    }
                }
            }
        }

        public bool IsModified { get; set; }
        public bool ReadOnly
        {
            get => !_list.Enabled;
            set => _list.Enabled = !value;
        }

        public void Reset()
        {
            for (int i = 0; i < _list.Items.Count; i++)
                _list.SetItemChecked(i, false);
            IsModified = false;
        }

        public void Clear()
        {
            _list.Items.Clear();
            IsModified = false;
        }

        private void ApplyTheme()
        {
            _list.BackColor = ZeroTheme.Colors.Surface;
            _list.ForeColor = ZeroTheme.Colors.TextPrimary;
            BackColor = ZeroTheme.Colors.Surface;
        }
    }
}
