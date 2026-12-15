using System;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Data;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Accessibility tree for the table view: the grid reports as a table whose children are the
    /// column header strip followed by one object per visual row, each exposing its visible cells.
    /// Assistive technologies read this through the MSAA tree, which the UIA bridge mirrors.
    /// </summary>
    public partial class ZGrid
    {
        /// <summary>
        /// Turns the grid's accessibility tree off process-wide. When false the control exposes only the default
        /// control accessible object. Set it before any grid handle is created to affect every instance.
        /// </summary>
        public static bool AccessibilityEnabled { get; set; } = true;

        private string GetColumnAccessibleName(int columnIndex)
        {
            var column = _columns[columnIndex];
            return string.IsNullOrEmpty(column.AccessibleName) ? column.HeaderText : column.AccessibleName!;
        }

        public int VisibleColumnCount
        {
            get
            {
                int count = 0;
                for (int c = 0; c < _columns.Count; c++)
                {
                    if (_columns[c].IsVisible) count++;
                }
                return count;
            }
        }

        public bool IsGroupRow(int visualRow)
        {
            return _groupedMap.HasGrouping
                && visualRow >= 0
                && visualRow < _groupedMap.ActiveCount
                && _groupedMap[visualRow].IsGroup;
        }

        public string GetCellText(int visualRow, int columnIndex)
        {
            if (_dataSource == null) return string.Empty;
            int modelRow = GetModelRowIndex(visualRow);
            if (modelRow < 0 || columnIndex < 0 || columnIndex >= _columns.Count) return string.Empty;

            CellValueBuffer buffer = new CellValueBuffer();
            _dataSource.GetCellValue(modelRow, columnIndex, ref buffer);
            return buffer.Text.ToString();
        }

        public string GetRowText(int visualRow)
        {
            if (!IsGroupRow(visualRow))
            {
                int firstColumn = FirstVisibleColumnIndex();
                return firstColumn >= 0 ? GetCellText(visualRow, firstColumn) : string.Empty;
            }

            var entry = _groupedMap[visualRow];
            var info = _groupedMap.GetGroupInfo(entry.GroupId);
            string header = (info != null && info.ColumnIndex >= 0 && info.ColumnIndex < _columns.Count)
                ? GetColumnAccessibleName(info.ColumnIndex)
                : "Group";
            return $"{header}: {info?.GroupKey ?? string.Empty} ({info?.TotalDataRowCount ?? 0} items)";
        }

        private int FirstVisibleColumnIndex()
        {
            for (int c = 0; c < _columns.Count; c++)
            {
                if (_columns[c].IsVisible) return c;
            }
            return -1;
        }

        private int NthVisibleColumnIndex(int index)
        {
            if (index < 0) return -1;
            int seen = 0;
            for (int c = 0; c < _columns.Count; c++)
            {
                if (!_columns[c].IsVisible) continue;
                if (seen == index) return c;
                seen++;
            }
            return -1;
        }

        private int DataTopOffset()
        {
            return EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
        }

        private Rectangle GetColumnClientRect(int columnIndex, int top, int height)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count || !_columns[columnIndex].IsVisible) return Rectangle.Empty;

            int pinnedW = GetPinnedColumnsWidth();
            int[] colWidths = GetVisibleColumnWidths();
            bool pinned = _columns[columnIndex].IsPinned;
            int colX;

            if (pinned)
            {
                colX = (_enableMasterDetail ? _masterDetailColumnWidth : 0)
                    + (_showCheckBoxSelectorColumn ? CheckBoxColWidth : 0);
                for (int c = 0; c < columnIndex; c++)
                {
                    if (_columns[c].IsVisible && _columns[c].IsPinned) colX += colWidths[c];
                }
            }
            else
            {
                colX = pinnedW - _scrollX;
                for (int c = 0; c < columnIndex; c++)
                {
                    if (_columns[c].IsVisible && !_columns[c].IsPinned) colX += colWidths[c];
                }
            }

            int left = Math.Max(pinned ? 0 : pinnedW, colX);
            int right = Math.Min(ClientSize.Width, colX + colWidths[columnIndex]);
            if (right - left <= 0 || height <= 0) return Rectangle.Empty;

            return new Rectangle(left, top, right - left, height);
        }

        private Rectangle GetCellClientRect(int visualRow, int columnIndex)
        {
            if (_dataSource == null || visualRow < 0 || visualRow >= VisualRowCount) return Rectangle.Empty;
            if (IsGroupRow(visualRow)) return Rectangle.Empty;

            int topOffset = DataTopOffset();
            int rowY = topOffset + GetRowY(visualRow) - _scrollY;
            return GetColumnClientRect(columnIndex, rowY, _rowHeight);
        }

        private Rectangle GetRowClientRect(int visualRow)
        {
            if (_dataSource == null || visualRow < 0 || visualRow >= VisualRowCount) return Rectangle.Empty;
            return new Rectangle(0, DataTopOffset() + GetRowY(visualRow) - _scrollY, ClientSize.Width, _rowHeight);
        }

        private Rectangle GetHeaderClientRect(int columnIndex)
        {
            return GetColumnClientRect(columnIndex, 0, EffectiveHeaderHeight);
        }

        private Rectangle ToScreenRect(Rectangle clientRect)
        {
            if (clientRect.IsEmpty || !IsHandleCreated) return Rectangle.Empty;
            return RectangleToScreen(clientRect);
        }

        private int ColumnAt(int clientX)
        {
            int pinnedW = GetPinnedColumnsWidth();
            int[] widths = GetVisibleColumnWidths();
            int x = pinnedW - _scrollX;

            for (int c = 0; c < _columns.Count; c++)
            {
                if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                if (clientX >= x && clientX < x + widths[c]) return c;
                x += widths[c];
            }

            return -1;
        }

        private int RowAt(int clientY)
        {
            int topOffset = DataTopOffset();
            if (clientY < topOffset) return -1;

            for (int r = 0; r < VisualRowCount; r++)
            {
                int y = topOffset + GetRowY(r) - _scrollY;
                if (clientY >= y && clientY < y + _rowHeight) return r;
            }

            return -1;
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return AccessibilityEnabled
                ? new GridAccessibleObject(this)
                : base.CreateAccessibilityInstance();
        }

        private sealed class GridAccessibleObject : Control.ControlAccessibleObject
        {
            private readonly ZGrid _grid;
            private HeaderAccessibleObject? _header;

            public GridAccessibleObject(ZGrid owner) : base(owner)
            {
                _grid = owner;
            }

            public override AccessibleRole Role
                => _grid._viewType == GridViewType.Table ? AccessibleRole.Table : AccessibleRole.List;

            public override string? Value
            {
                get => $"{_grid.VisibleColumnCount} columns, {_grid.VisualRowCount} rows";
                set { }
            }

            private bool IsTableView => _grid._viewType == GridViewType.Table;

            public override int GetChildCount() => IsTableView ? _grid.VisualRowCount + 1 : _grid.VisualRowCount;

            public override AccessibleObject? GetChild(int childIndex)
            {
                if (IsTableView && childIndex == 0)
                {
                    return _header ??= new HeaderAccessibleObject(_grid, this);
                }

                int row = IsTableView ? childIndex - 1 : childIndex;
                if (row < 0 || row >= _grid.VisualRowCount) return null;

                return new RowAccessibleObject(_grid, this, row);
            }

            public override AccessibleObject? HitTest(int xScreen, int yScreen)
            {
                AccessibleObject? hit = base.HitTest(xScreen, yScreen);
                if (hit != this || !_grid.IsHandleCreated || !IsTableView) return hit;

                Point origin = _grid.PointToScreen(Point.Empty);
                int column = _grid.ColumnAt(xScreen - origin.X);
                int row = _grid.RowAt(yScreen - origin.Y);
                if (column < 0 || row < 0) return hit;

                return new CellAccessibleObject(_grid, new RowAccessibleObject(_grid, this, row), row, column);
            }
        }

        private sealed class HeaderAccessibleObject : AccessibleObject
        {
            private readonly ZGrid _grid;
            private readonly AccessibleObject _parent;

            public HeaderAccessibleObject(ZGrid grid, AccessibleObject parent)
            {
                _grid = grid;
                _parent = parent;
            }

            public override AccessibleObject? Parent => _parent;
            public override AccessibleRole Role => AccessibleRole.Column;
            public override string? Name => "Column headers";
            public override Rectangle Bounds => _grid.ToScreenRect(new Rectangle(0, 0, _grid.ClientSize.Width, _grid.EffectiveHeaderHeight));
            public override int GetChildCount() => _grid.VisibleColumnCount;

            public override AccessibleObject? GetChild(int childIndex)
            {
                int column = _grid.NthVisibleColumnIndex(childIndex);
                if (column < 0) return null;
                return new ColumnHeaderAccessibleObject(_grid, this, column);
            }
        }

        private sealed class ColumnHeaderAccessibleObject : AccessibleObject
        {
            private readonly ZGrid _grid;
            private readonly AccessibleObject _parent;
            private readonly int _column;

            public ColumnHeaderAccessibleObject(ZGrid grid, AccessibleObject parent, int column)
            {
                _grid = grid;
                _parent = parent;
                _column = column;
            }

            public override AccessibleObject? Parent => _parent;
            public override AccessibleRole Role => AccessibleRole.ColumnHeader;
            public override string? Name => _grid.GetColumnAccessibleName(_column);
            public override string? Description => _grid._columns[_column].AccessibleDescription;
            public override Rectangle Bounds => _grid.ToScreenRect(_grid.GetHeaderClientRect(_column));
            public override AccessibleStates State => AccessibleStates.Focusable;
        }

        private sealed class RowAccessibleObject : AccessibleObject
        {
            private readonly ZGrid _grid;
            private readonly AccessibleObject _parent;
            private readonly int _row;

            public RowAccessibleObject(ZGrid grid, AccessibleObject parent, int row)
            {
                _grid = grid;
                _parent = parent;
                _row = row;
            }

            public override AccessibleObject? Parent => _parent;
            public override AccessibleRole Role => _grid.IsGroupRow(_row) ? AccessibleRole.Outline : AccessibleRole.Row;
            public override string? Name => _grid.GetRowText(_row);
            public override Rectangle Bounds => _grid.ToScreenRect(_grid.GetRowClientRect(_row));

            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates state = AccessibleStates.Selectable;
                    if (_grid.IsVisualRowSelected(_row)) state |= AccessibleStates.Selected;
                    if (_grid.SelectedVisualRow == _row) state |= AccessibleStates.Focused;
                    return state;
                }
            }

            public override int GetChildCount()
                => _grid.IsGroupRow(_row) || _grid._viewType != GridViewType.Table ? 0 : _grid.VisibleColumnCount;

            public override AccessibleObject? GetChild(int childIndex)
            {
                if (_grid.IsGroupRow(_row) || _grid._viewType != GridViewType.Table) return null;
                int column = _grid.NthVisibleColumnIndex(childIndex);
                if (column < 0) return null;
                return new CellAccessibleObject(_grid, this, _row, column);
            }

            public override void Select(AccessibleSelection flags)
            {
                if ((flags & (AccessibleSelection.TakeSelection | AccessibleSelection.AddSelection)) == 0) return;
                _grid.EnsureRowVisible(_row);
                _grid.SelectedVisualRow = _row;
            }

            public override void DoDefaultAction() => Select(AccessibleSelection.TakeSelection);
        }

        private sealed class CellAccessibleObject : AccessibleObject
        {
            private readonly ZGrid _grid;
            private readonly AccessibleObject _parent;
            private readonly int _row;
            private readonly int _column;

            public CellAccessibleObject(ZGrid grid, AccessibleObject parent, int row, int column)
            {
                _grid = grid;
                _parent = parent;
                _row = row;
                _column = column;
            }

            public override AccessibleObject? Parent => _parent;
            public override AccessibleRole Role => AccessibleRole.Cell;

            public override string? Name
            {
                get
                {
                    string header = _grid.GetColumnAccessibleName(_column);
                    string value = _grid.GetCellText(_row, _column);
                    return string.IsNullOrEmpty(header) ? value : $"{header}: {value}";
                }
            }

            public override string? Value
            {
                get => _grid.GetCellText(_row, _column);
                set
                {
                    int modelRow = _grid.GetModelRowIndex(_row);
                    if (modelRow < 0 || value == null) return;
                    if (_grid._dataSource is IZeroEditableSource editable && editable.SetCellValue(modelRow, _column, value))
                    {
                        _grid.InvalidateCell(_row, _column);
                    }
                }
            }

            public override string? Description => _grid._columns[_column].AccessibleDescription;

            public override Rectangle Bounds => _grid.ToScreenRect(_grid.GetCellClientRect(_row, _column));

            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates state = AccessibleStates.Selectable | AccessibleStates.Focusable;
                    if (_grid.IsVisualRowSelected(_row)) state |= AccessibleStates.Selected;
                    if (_grid._columns[_column].ReadOnly) state |= AccessibleStates.ReadOnly;
                    return state;
                }
            }

            public override void Select(AccessibleSelection flags)
            {
                if ((flags & (AccessibleSelection.TakeSelection | AccessibleSelection.AddSelection)) == 0) return;
                _grid.EnsureRowVisible(_row);
                _grid.SelectedVisualRow = _row;
                _grid.Focus();
            }

            public override void DoDefaultAction() => Select(AccessibleSelection.TakeSelection);
        }
    }
}
