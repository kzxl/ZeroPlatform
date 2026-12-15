using System;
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
    /// Single-line display with multi-line memo popup editor.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Memo editor with popup multi-line text area")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroMemoEdit.bmp")]
    public class ZMemoExEdit : ControlBase, IZeroEditor
    {
        private readonly TextBox _display = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, ReadOnly = true };
        private readonly Button _btn = new Button { Dock = DockStyle.Right, Width = 28, Text = "…", FlatStyle = FlatStyle.Flat };
        private string _value = string.Empty;

        public event EventHandler? EditValueChanged;

        public ZMemoExEdit()
        {
            Height = 28;
            Padding = new Padding(4, 4, 0, 4);
            _btn.Click += (s, e) => ShowMemoPopup();
            Controls.Add(_display);
            Controls.Add(_btn);
            ZeroTheme.ThemeChanged += (s, e) => ApplyTheme();
            ApplyTheme();
        }

        [Browsable(false)]
        public object? EditValue
        {
            get => _value;
            set
            {
                _value = value?.ToString() ?? string.Empty;
                _display.Text = _value.Replace("\r\n", " ").Replace('\n', ' ');
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool IsModified { get; set; }
        public bool ReadOnly
        {
            get => !_btn.Enabled;
            set => _btn.Enabled = !value;
        }

        public void Reset() { EditValue = string.Empty; IsModified = false; }
        public void Clear() => Reset();

        private void ShowMemoPopup()
        {
            using var form = new Form
            {
                Text = "Memo",
                StartPosition = FormStartPosition.Manual,
                FormBorderStyle = FormBorderStyle.SizableToolWindow,
                Size = new Size(420, 280),
                ShowInTaskbar = false
            };
            form.Location = PointToScreen(new Point(0, Height));
            var box = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Text = _value,
                ReadOnly = ReadOnly
            };
            var ok = new Button { Text = "OK", Dock = DockStyle.Bottom, Height = 32, DialogResult = DialogResult.OK };
            form.Controls.Add(box);
            form.Controls.Add(ok);
            form.AcceptButton = ok;
            if (form.ShowDialog(FindForm()) == DialogResult.OK && !ReadOnly)
                EditValue = box.Text;
        }

        private void ApplyTheme()
        {
            BackColor = ZeroTheme.Colors.Surface;
            _display.BackColor = ZeroTheme.Colors.Surface;
            _display.ForeColor = ZeroTheme.Colors.TextPrimary;
            _btn.BackColor = ZeroTheme.Colors.HeaderBackground;
            _btn.ForeColor = ZeroTheme.Colors.TextPrimary;
            _btn.FlatAppearance.BorderSize = 0;
        }
    }
}
