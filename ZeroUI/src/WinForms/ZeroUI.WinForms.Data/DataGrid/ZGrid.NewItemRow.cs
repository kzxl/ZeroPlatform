using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Common;
using ZeroUI.WinForms.Native;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>Where the new-item insert band is reserved relative to the data viewport.</summary>
    public enum ZGridNewItemRowPosition
    {
        Bottom = 0,
        Top = 1
    }

    /// <summary>Arguments for <see cref="ZGrid.NewItemRowCommitted"/> after the insert band is activated.</summary>
    public sealed class NewItemRowEventArgs : EventArgs
    {
        public NewItemRowEventArgs(ZGridNewItemRowPosition position)
        {
            Position = position;
        }

        public ZGridNewItemRowPosition Position { get; }

        /// <summary>When set by a handler, treated as the committed new-row payload (optional).</summary>
        public object? NewItem { get; set; }

        /// <summary>Set to true to cancel the add after <see cref="ZGrid.NewItemRowAdding"/>.</summary>
        public bool Cancel { get; set; }
    }

    public partial class ZGrid
    {
        private bool _showNewItemRow;
        private ZGridNewItemRowPosition _newItemRowPosition = ZGridNewItemRowPosition.Bottom;
        private string _newItemRowPrompt = "Click here to add a new row";

        /// <summary>
        /// When true, reserves a one-row band at the top or bottom of the data area and paints an insert cue.
        /// Click or Enter raises <see cref="NewItemRowAdding"/> then <see cref="NewItemRowCommitted"/> unless cancelled.
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("Shows a reserved insert row band for adding new records.")]
        public bool ShowNewItemRow
        {
            get => _showNewItemRow;
            set
            {
                if (_showNewItemRow == value) return;
                _showNewItemRow = value;
                UpdateScrollBars();
                Invalidate();
            }
        }

        /// <summary>Placement of the reserved insert band inside the data viewport.</summary>
        [Category("Behavior")]
        [DefaultValue(ZGridNewItemRowPosition.Bottom)]
        [Description("Top or bottom placement for the new-item insert band.")]
        public ZGridNewItemRowPosition NewItemRowPosition
        {
            get => _newItemRowPosition;
            set
            {
                if (_newItemRowPosition == value) return;
                _newItemRowPosition = value;
                Invalidate();
            }
        }

        /// <summary>Prompt text drawn inside the insert band.</summary>
        [Category("Appearance")]
        [DefaultValue("Click here to add a new row")]
        [Description("Caption shown in the new-item insert band.")]
        public string NewItemRowPrompt
        {
            get => _newItemRowPrompt;
            set
            {
                _newItemRowPrompt = value ?? string.Empty;
                if (_showNewItemRow) Invalidate();
            }
        }

        /// <summary>Height reserved for the insert band (matches the current row height).</summary>
        [Browsable(false)]
        public int NewItemRowBandHeight => _showNewItemRow ? _rowHeight : 0;

        /// <summary>Raised before a new item is committed from the insert band. Set <see cref="NewItemRowEventArgs.Cancel"/> to abort.</summary>
        [Category("Action")]
        public event EventHandler<NewItemRowEventArgs>? NewItemRowAdding;

        /// <summary>Raised after the insert band is activated and not cancelled. Hosts create and bind the new record.</summary>
        [Category("Action")]
        public event EventHandler<NewItemRowEventArgs>? NewItemRowCommitted;

        /// <summary>Returns the reserved insert-band height for scroll/client geometry.</summary>
        private int GetNewItemRowBandHeight() => NewItemRowBandHeight;

        /// <summary>Client rectangle of the reserved insert band, or empty when hidden.</summary>
        public Rectangle GetNewItemRowBounds(int width, int height, int topOffset, int footerH)
        {
            int bandH = GetNewItemRowBandHeight();
            if (bandH <= 0 || width <= 0) return Rectangle.Empty;

            if (_newItemRowPosition == ZGridNewItemRowPosition.Top)
                return new Rectangle(0, topOffset, width, bandH);

            int y = height - footerH - bandH;
            if (y < topOffset) y = topOffset;
            return new Rectangle(0, y, width, bandH);
        }

        /// <summary>Activates the new-item flow (Adding then Committed unless cancelled).</summary>
        public void ActivateNewItemRow()
        {
            if (!_showNewItemRow) return;

            var args = new NewItemRowEventArgs(_newItemRowPosition);
            NewItemRowAdding?.Invoke(this, args);
            if (args.Cancel) return;

            NewItemRowCommitted?.Invoke(this, args);
        }

        private bool TryActivateNewItemRowAt(Point clientLocation)
        {
            if (!_showNewItemRow) return false;

            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            int footerH = ShowFooter ? _footerHeight : 0;
            Rectangle bounds = GetNewItemRowBounds(ClientSize.Width, ClientSize.Height, topOffset, footerH);
            if (bounds.IsEmpty || !bounds.Contains(clientLocation)) return false;

            ActivateNewItemRow();
            return true;
        }

        private bool TryActivateNewItemRowKey(KeyEventArgs e)
        {
            if (!_showNewItemRow || _isEditing) return false;

            // Insert always adds; Enter adds when no data row is focused or Ctrl is held (avoids clashing with in-place edit).
            bool insertKey = e.KeyCode == Keys.Insert;
            bool enterNew = e.KeyCode == Keys.Enter
                && (e.Control || _selectedVisualRow < 0 || _selectedVisualRow >= VisualRowCount);
            if (!insertKey && !enterNew) return false;

            ActivateNewItemRow();
            return true;
        }

        partial void PaintNewItemRowIfEnabled(int width, int height, int topOffset, int footerH, int textHeight)
        {
            if (!_showNewItemRow) return;

            Rectangle bounds = GetNewItemRowBounds(width, height, topOffset, footerH);
            if (bounds.IsEmpty) return;

            uint bg = ToBgr(ZeroTheme.Colors.HeaderBackground);
            uint fg = ToBgr(ZeroTheme.Colors.TextSecondary);
            uint accent = ToBgr(ZeroTheme.Colors.Primary);

            _dibSection.FillRectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height, bg);
            _dibSection.FillRectangle(bounds.X, bounds.Y, bounds.Width, 1, accent);
            if (_newItemRowPosition == ZGridNewItemRowPosition.Bottom)
                _dibSection.FillRectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1, _gridLineColor);
            else
                _dibSection.FillRectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1, accent);

            string prompt = string.IsNullOrEmpty(_newItemRowPrompt) ? "Click here to add a new row" : _newItemRowPrompt;
            string text = "+  " + prompt;
            RECT textRect = new RECT(bounds.X + 10, bounds.Y, bounds.Right - 10, bounds.Bottom);
            _dibSection.SelectFont(_hFont != IntPtr.Zero ? _hFont : _hHeaderFont);
            _dibSection.DrawText(text.AsSpan(), ref textRect, fg, CellAlignment.Left, textHeight > 0 ? textHeight : Font.Height);
        }
    }
}
