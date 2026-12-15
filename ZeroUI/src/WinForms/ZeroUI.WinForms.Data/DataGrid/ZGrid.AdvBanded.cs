using System;
using System.Drawing;
using ZeroUI.Core.Data;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Incremental AdvBanded multi-row record layout for table view.
    /// When <see cref="BandRowCount"/> &gt; 1, each logical record is
    /// <c>RowHeight * BandRowCount</c> tall; columns place content on a
    /// sub-row via <see cref="ZeroColumn.BandRow"/> / <see cref="ZeroColumn.BandRowSpan"/>.
    /// </summary>
    /// <remarks>
    /// Limitations (incremental):
    /// <list type="bullet">
    /// <item>Column X layout remains sequential (no per-band-row horizontal reflow).</item>
    /// <item>Row selection fill still covers the full logical record height.</item>
    /// <item>Header / band chrome is unchanged; CardView and TileView ignore BandRow.</item>
    /// <item>Master-detail and grouping use record height but do not paint per-sub-row chrome.</item>
    /// </list>
    /// </remarks>
    public partial class ZGrid
    {
        /// <summary>
        /// Logical record height in table view: <c>RowHeight * BandRowCount</c>.
        /// </summary>
        public int GetRecordHeight()
        {
            int bands = _bandRowCount < 1 ? 1 : _bandRowCount;
            return _rowHeight * bands;
        }

        /// <summary>
        /// Maps a Y offset within a logical record (0 .. GetRecordHeight()-1) to a 0-based band sub-row.
        /// </summary>
        public int GetBandRowAt(int yWithinRecord)
        {
            int bands = _bandRowCount < 1 ? 1 : _bandRowCount;
            if (bands <= 1 || _rowHeight <= 0)
                return 0;
            if (yWithinRecord <= 0)
                return 0;

            int band = yWithinRecord / _rowHeight;
            if (band >= bands)
                return bands - 1;
            return band;
        }

        /// <summary>
        /// Resolves vertical placement of a column inside a logical record.
        /// </summary>
        public void GetBandCellVerticalBounds(ZeroColumn column, out int yOffset, out int height)
        {
            int bands = _bandRowCount < 1 ? 1 : _bandRowCount;
            if (bands <= 1 || column == null)
            {
                yOffset = 0;
                height = _rowHeight;
                return;
            }

            int band = column.BandRow;
            if (band < 0) band = 0;
            if (band >= bands) band = bands - 1;

            int span = column.BandRowSpan < 1 ? 1 : column.BandRowSpan;
            if (band + span > bands)
                span = bands - band;

            yOffset = band * _rowHeight;
            height = span * _rowHeight;
        }

        /// <summary>
        /// Client Y of the top of a visual row's logical record (includes header / auto-filter / scroll).
        /// </summary>
        public int GetRecordClientTop(int visualRow)
        {
            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            return topOffset + GetRowY(visualRow) - _scrollY;
        }

        /// <summary>
        /// Band sub-row under a client Y within the given visual row, or -1 if outside the record.
        /// </summary>
        public int GetBandRowAtClientY(int visualRow, int clientY)
        {
            if (visualRow < 0 || visualRow >= VisualRowCount)
                return -1;

            int recordTop = GetRecordClientTop(visualRow);
            int recordH = GetRecordHeight();
            if (clientY < recordTop || clientY >= recordTop + recordH)
                return -1;

            return GetBandRowAt(clientY - recordTop);
        }

        /// <summary>
        /// True when the column's BandRow/BandRowSpan intersects <paramref name="bandRow"/>.
        /// </summary>
        public bool ColumnOccupiesBandRow(ZeroColumn column, int bandRow)
        {
            if (column == null || bandRow < 0)
                return false;

            GetBandCellVerticalBounds(column, out int yOffset, out int height);
            int start = _rowHeight > 0 ? yOffset / _rowHeight : 0;
            int end = start + (_rowHeight > 0 ? Math.Max(1, height / _rowHeight) : 1) - 1;
            return bandRow >= start && bandRow <= end;
        }

        private Rectangle GetBandAwareCellRectangle(int visualRow, int colIndex)
        {
            if (visualRow < 0 || colIndex < 0 || colIndex >= _columns.Count)
                return Rectangle.Empty;

            int cellX = GetColumnX(colIndex);
            int recordTop = GetRecordClientTop(visualRow);
            GetBandCellVerticalBounds(_columns[colIndex], out int yOffset, out int height);
            return new Rectangle(cellX, recordTop + yOffset, _columns[colIndex].Width, height);
        }
    }
}
