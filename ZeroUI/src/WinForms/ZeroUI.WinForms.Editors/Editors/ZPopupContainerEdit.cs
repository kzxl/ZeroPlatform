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
    /// Editor that hosts an arbitrary popup control for custom pickers.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Popup container editor hosting a custom drop-down control")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroButtonEdit.bmp")]
    public class ZPopupContainerEdit : ControlBase, IZeroEditor
    {
        private readonly TextBox _text = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None };
        private readonly Button _btn = new Button { Dock = DockStyle.Right, Width = 28, Text = "▾", FlatStyle = FlatStyle.Flat };
        private Form? _popup;
        private Control? _popupContent;
        private object? _editValue;

        public event EventHandler? EditValueChanged;
        public event EventHandler? PopupOpening;
        public event EventHandler? PopupClosed;

        public ZPopupContainerEdit()
        {
            Height = 28;
            Padding = new Padding(4, 4, 0, 4);
            _btn.Click += (s, e) => TogglePopup();
            _text.ReadOnly = true;
            Controls.Add(_text);
            Controls.Add(_btn);
            ZeroTheme.ThemeChanged += (s, e) => ApplyTheme();
            ApplyTheme();
        }

        [Browsable(false)]
        public Control? PopupControl
        {
            get => _popupContent;
            set => _popupContent = value;
        }

        [Browsable(false)]
        public object? EditValue
        {
            get => _editValue;
            set
            {
                _editValue = value;
                _text.Text = value?.ToString() ?? string.Empty;
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool IsModified { get; set; }
        public bool ReadOnly
        {
            get => !_btn.Enabled;
            set { _btn.Enabled = !value; _text.ReadOnly = true; }
        }

        public void Reset() { EditValue = null; IsModified = false; }
        public void Clear() => Reset();

        public void ClosePopup()
        {
            if (_popup == null) return;
            _popup.Close();
            _popup.Dispose();
            _popup = null;
            PopupClosed?.Invoke(this, EventArgs.Empty);
        }

        private void TogglePopup()
        {
            if (_popup != null)
            {
                ClosePopup();
                return;
            }

            if (_popupContent == null) return;
            PopupOpening?.Invoke(this, EventArgs.Empty);

            _popup = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                TopMost = true,
                Size = new Size(Math.Max(Width, 220), Math.Max(_popupContent.Height, 160))
            };
            var screen = PointToScreen(new Point(0, Height));
            _popup.Location = screen;
            _popupContent.Dock = DockStyle.Fill;
            _popup.Controls.Add(_popupContent);
            _popup.Deactivate += (s, e) => ClosePopup();
            _popup.Show(FindForm());
        }

        private void ApplyTheme()
        {
            BackColor = ZeroTheme.Colors.Surface;
            _text.BackColor = ZeroTheme.Colors.Surface;
            _text.ForeColor = ZeroTheme.Colors.TextPrimary;
            _btn.BackColor = ZeroTheme.Colors.HeaderBackground;
            _btn.ForeColor = ZeroTheme.Colors.TextPrimary;
            _btn.FlatAppearance.BorderSize = 0;
        }
    }
}
