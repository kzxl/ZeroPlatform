using System;
using System.ComponentModel;
using System.Drawing;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.Native;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>Arguments for <see cref="ZGrid.PreviewRowContent"/> when resolving preview text for a row.</summary>
    public sealed class PreviewRowContentEventArgs : EventArgs
    {
        internal PreviewRowContentEventArgs() { }

        /// <summary>Visual row handle (selection / focus index).</summary>
        public int VisualRowIndex { get; internal set; }

        /// <summary>Underlying model row, or -1 when unresolved.</summary>
        public int ModelRowIndex { get; internal set; }

        /// <summary>Preview text to draw. Handlers may replace the value derived from <see cref="ZGrid.PreviewFieldName"/>.</summary>
        public string? PreviewText { get; set; }

        internal void Reset(int visualRowIndex, int modelRowIndex, string? previewText)
        {
            VisualRowIndex = visualRowIndex;
            ModelRowIndex = modelRowIndex;
            PreviewText = previewText;
        }
    }

    public partial class ZGrid
    {
        private string? _previewFieldName;
        private int _previewRowExtraHeight = 36;
        private readonly PreviewRowContentEventArgs _previewArgs = new PreviewRowContentEventArgs();

        /// <summary>
        /// When set, the grid reads this field from the focused/selected row and draws it as preview text
        /// under that row. Leave null/empty and subscribe to <see cref="PreviewRowContent"/> for custom text.
        /// </summary>
        [Category("Appearance")]
        [DefaultValue(null)]
        [Description("Column field name whose cell text is drawn as a preview under the focused row.")]
        public string? PreviewFieldName
        {
            get => _previewFieldName;
            set
            {
                if (string.Equals(_previewFieldName, value, StringComparison.Ordinal)) return;
                _previewFieldName = value;
                Invalidate();
            }
        }

        /// <summary>Extra vertical space reserved under the focused/selected row for preview text (overlay band).</summary>
        [Category("Appearance")]
        [DefaultValue(36)]
        [Description("Height of the preview text band drawn under the focused or selected row.")]
        public int PreviewRowExtraHeight
        {
            get => _previewRowExtraHeight;
            set
            {
                int clamped = Math.Max(0, value);
                if (_previewRowExtraHeight == clamped) return;
                _previewRowExtraHeight = clamped;
                Invalidate();
            }
        }

        /// <summary>
        /// Raised when a preview band is about to paint. Set <see cref="PreviewRowContentEventArgs.PreviewText"/>
        /// to supply or override content. Combined with <see cref="PreviewFieldName"/> when both are used.
        /// </summary>
        [Category("Appearance")]
        public event EventHandler<PreviewRowContentEventArgs>? PreviewRowContent;

        /// <summary>True when preview rendering is active (field name or event subscription).</summary>
        [Browsable(false)]
        public bool IsRowPreviewEnabled =>
            _previewRowExtraHeight > 0
            && (!string.IsNullOrEmpty(_previewFieldName) || PreviewRowContent != null);

        /// <summary>Resolves preview text for a visual row (field name and/or <see cref="PreviewRowContent"/>).</summary>
        public string? GetRowPreviewText(int visualRow)
        {
            if (visualRow < 0 || visualRow >= VisualRowCount) return null;
            return ResolvePreviewText(visualRow, GetModelRowIndex(visualRow));
        }

        private string? ResolvePreviewText(int visualRow, int modelRow)
        {
            string? text = null;

            if (!string.IsNullOrEmpty(_previewFieldName) && _dataSource != null && modelRow >= 0)
            {
                int colIndex = -1;
                for (int c = 0; c < _columns.Count; c++)
                {
                    if (string.Equals(_columns[c].FieldName, _previewFieldName, StringComparison.OrdinalIgnoreCase))
                    {
                        colIndex = c;
                        break;
                    }
                }

                if (colIndex >= 0)
                {
                    CellValueBuffer buf = new CellValueBuffer();
                    _dataSource.GetCellValue(modelRow, colIndex, ref buf);
                    text = buf.Text.ToString();
                }
            }

            if (PreviewRowContent != null)
            {
                _previewArgs.Reset(visualRow, modelRow, text);
                PreviewRowContent.Invoke(this, _previewArgs);
                text = _previewArgs.PreviewText;
            }

            return text;
        }

        partial void PaintRowPreviewIfEnabled(int width, int height, int topOffset, int footerH, int textHeight)
        {
            if (!IsRowPreviewEnabled || width <= 0) return;

            int visualRow = _selectedVisualRow;
            if (visualRow < 0 || visualRow >= VisualRowCount) return;

            int modelRow = GetModelRowIndex(visualRow);
            string? preview = ResolvePreviewText(visualRow, modelRow);
            if (string.IsNullOrEmpty(preview)) return;

            int rowY = topOffset + GetRowY(visualRow) - _scrollY;
            int previewTop = rowY + _rowHeight;
            int previewH = _previewRowExtraHeight;
            if (previewTop >= height - footerH || previewTop + previewH <= topOffset) return;

            int clipBottom = Math.Min(previewTop + previewH, height - footerH);
            int clipTop = Math.Max(previewTop, topOffset);
            int drawH = clipBottom - clipTop;
            if (drawH <= 0) return;

            // Solid band against the DIB path (no alpha blit)
            uint solidBg = ToBgr(ZeroTheme.Colors.HeaderBackground);
            uint fg = ToBgr(ZeroTheme.Colors.TextSecondary);

            _dibSection.FillRectangle(0, clipTop, width, drawH, solidBg);
            _dibSection.FillRectangle(0, clipTop, 3, drawH, ToBgr(ZeroTheme.Colors.Primary));

            RECT textRect = new RECT(12, clipTop, width - 12, clipBottom);
            _dibSection.SelectFont(_hFont != IntPtr.Zero ? _hFont : _hHeaderFont);
            _dibSection.DrawText(preview.AsSpan(), ref textRect, fg, CellAlignment.Left, textHeight > 0 ? textHeight : Font.Height);
        }
    }
}
