using System;
using System.ComponentModel;
using System.Drawing;
using ZeroUI.Core.Data;

namespace ZeroUI.WinForms.DataGrid
{
    public partial class ZGrid
    {
        private int _lastReportedRowCount;

        /// <summary>
        /// Occurs when the number of visual rows changes because of a data refresh, grouping, filtering
        /// or group expand/collapse.
        /// </summary>
        [Category("Behavior")]
        [Description("Raised when the number of visual rows changes.")]
        public event EventHandler? RowCountChanged;

        /// <summary>
        /// Occurs when the grid starts consuming a different data source.
        /// </summary>
        [Category("Behavior")]
        [Description("Raised after the bound data source instance changes.")]
        public event EventHandler? DataSourceChanged;

        /// <summary>
        /// Resolves the visual row that currently renders a data-source row, or -1 when the row is
        /// outside the viewport or hidden by grouping or filtering.
        /// </summary>
        public int GetVisualRowForModelRow(int modelRowIndex)
        {
            if (modelRowIndex < 0 || _dataSource == null) return -1;

            int total = VisualRowCount;
            if (total <= 0) return -1;

            int first = Math.Max(0, Math.Min(total - 1, _scrollY / Math.Max(1, _rowHeight)));
            while (first > 0 && GetRowY(first - 1) + _rowHeight > _scrollY) first--;

            int viewportBottom = ClientSize.Height - (ShowFooter ? _footerHeight : 0);
            int topOffset = DataTopOffset();

            for (int visual = first; visual < total; visual++)
            {
                if (topOffset + GetRowY(visual) - _scrollY >= viewportBottom) break;
                if (GetModelRowIndex(visual) == modelRowIndex) return visual;
            }

            return -1;
        }

        /// <summary>
        /// Redraws the cell that renders a data-source row and column. Values are pulled from the source while
        /// painting, so redrawing is the refresh; the call is a no-op when the row is not visible.
        /// </summary>
        public void RefreshCell(int modelRowIndex, int columnIndex)
        {
            int visual = GetVisualRowForModelRow(modelRowIndex);
            if (visual < 0) return;
            InvalidateCell(visual, columnIndex);
        }

        /// <summary>
        /// Redraws the visual row that renders a data-source row. Prefer this over <see cref="RefreshData"/>
        /// when a single bound object changed.
        /// </summary>
        public void RefreshRow(int modelRowIndex)
        {
            int visual = GetVisualRowForModelRow(modelRowIndex);
            if (visual < 0) return;
            InvalidateRow(visual);
        }

        /// <summary>
        /// Redraws one column header, for example after changing its caption or sort glyph.
        /// </summary>
        public void RefreshHeader(int columnIndex)
        {
            if (_viewType != GridViewType.Table) return;
            if (columnIndex < 0 || columnIndex >= _columns.Count || !_columns[columnIndex].IsVisible) return;

            Rectangle header = GetColumnClientRect(
                columnIndex,
                _showGroupPanel ? _groupPanelHeight : 0,
                EffectiveHeaderHeight);
            if (header.IsEmpty) return;

            DeferOrInvalidate(header);
        }

        /// <summary>
        /// Redraws the whole header strip, including band rows and the auto-filter row.
        /// </summary>
        public void RefreshColumnHeaders()
        {
            if (_viewType != GridViewType.Table) return;

            int top = _showGroupPanel ? _groupPanelHeight : 0;
            int height = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            if (height <= 0) return;

            DeferOrInvalidate(new Rectangle(0, top, ClientSize.Width, height));
        }

        /// <summary>
        /// Redraws one card or tile. In table view this falls back to the row at the same index.
        /// </summary>
        public void RefreshCard(int visualIndex)
        {
            if (_viewType == GridViewType.Table)
            {
                InvalidateRow(visualIndex);
                return;
            }

            if (visualIndex < 0 || visualIndex >= VisualRowCount) return;

            _cardLayout.GetCardBounds(visualIndex, _scrollY, out int x, out int y, out int width, out int height);
            DeferOrInvalidate(new Rectangle(x, y, width, height));
        }

        private void NotifyRowCountIfChanged()
        {
            int current = VisualRowCount;
            if (current == _lastReportedRowCount) return;

            _lastReportedRowCount = current;
            RowCountChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
