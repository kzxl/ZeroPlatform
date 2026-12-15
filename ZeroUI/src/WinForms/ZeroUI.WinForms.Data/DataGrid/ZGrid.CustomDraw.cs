using System;
using System.ComponentModel;
using System.Drawing;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.Native;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>Identifies which part of the grid an owner-draw callback is being asked to paint.</summary>
    public enum ZGridDrawRegion
    {
        Cell,
        ColumnHeader,
        GroupRow,
        FooterCell,
        Card,
        EmptySpace
    }

    /// <summary>
    /// Painting surface handed to owner-draw handlers. It writes into the same offscreen buffer the grid renders
    /// from, so handler output is composited with the rest of the frame instead of being flickered on the control.
    /// Valid only for the duration of the callback. Text is drawn with the font that is active at that moment:
    /// the regular grid font in data cells and the header font in header, group and footer regions.
    /// </summary>
    public interface IZGridDrawTarget
    {
        void FillRectangle(Rectangle bounds, Color color);
        void FillRectangle(int x, int y, int width, int height, Color color);
        void DrawText(string? text, Rectangle bounds, Color color, CellAlignment alignment);
        void DrawText(ReadOnlySpan<char> text, Rectangle bounds, Color color, CellAlignment alignment);
    }

    /// <summary>
    /// Colour overrides offered to <see cref="ZGrid.RowStyle"/> and <see cref="ZGrid.CellStyle"/>. Leaving a
    /// property null keeps the value the grid derived from the theme, selection state and data source.
    /// The instance is recycled between paints and must not be retained.
    /// </summary>
    public sealed class ZGridStyleEventArgs : EventArgs
    {
        internal ZGridStyleEventArgs() { }

        /// <summary>Row index in the grid's visual order, including group rows.</summary>
        public int RowHandle { get; internal set; }

        /// <summary>Index in the underlying data source, or -1 when the row has no record.</summary>
        public int ModelRowIndex { get; internal set; }

        /// <summary>Column index, or -1 when the style applies to the whole row.</summary>
        public int ColumnIndex { get; internal set; }

        public ZeroColumn? Column { get; internal set; }

        public bool IsSelected { get; internal set; }

        public bool IsGroupRow { get; internal set; }

        public Color? BackColor { get; set; }

        public Color? TextColor { get; set; }

        internal void Reset(int rowHandle, int modelRowIndex, int columnIndex, ZeroColumn? column, bool isSelected, bool isGroupRow)
        {
            RowHandle = rowHandle;
            ModelRowIndex = modelRowIndex;
            ColumnIndex = columnIndex;
            Column = column;
            IsSelected = isSelected;
            IsGroupRow = isGroupRow;
            BackColor = null;
            TextColor = null;
        }
    }

    /// <summary>
    /// Arguments for the CustomDraw* events. <see cref="Bounds"/> is in client coordinates. Set
    /// <see cref="Handled"/> after painting to keep the grid from drawing its own content for that region.
    /// The instance is recycled between paints and must not be retained past the callback.
    /// </summary>
    public sealed class ZGridCustomDrawEventArgs : EventArgs
    {
        internal ZGridCustomDrawEventArgs(IZGridDrawTarget target)
        {
            Target = target;
        }

        public ZGridDrawRegion Region { get; internal set; }

        /// <summary>Row index in the grid's visual order, or -1 for regions without a row.</summary>
        public int RowHandle { get; internal set; }

        /// <summary>Index in the underlying data source, or -1 when the region has no record.</summary>
        public int ModelRowIndex { get; internal set; }

        /// <summary>Column index, or -1 for regions that span all columns.</summary>
        public int ColumnIndex { get; internal set; }

        public ZeroColumn? Column { get; internal set; }

        public bool IsSelected { get; internal set; }

        public Rectangle Bounds { get; internal set; }

        /// <summary>The text the grid would have drawn for this region.</summary>
        public string? Text { get; internal set; }

        public IZGridDrawTarget Target { get; }

        public bool Handled { get; set; }

        internal void Reset(ZGridDrawRegion region, int rowHandle, int modelRowIndex, int columnIndex, ZeroColumn? column, Rectangle bounds, bool isSelected, string? text)
        {
            Region = region;
            RowHandle = rowHandle;
            ModelRowIndex = modelRowIndex;
            ColumnIndex = columnIndex;
            Column = column;
            Bounds = bounds;
            IsSelected = isSelected;
            Text = text;
            Handled = false;
        }
    }

    /// <summary>
    /// Two-level owner draw. The style events (<see cref="RowStyle"/>, <see cref="CellStyle"/>) only recolour a
    /// region and let the grid keep painting it; the custom-draw events hand the pixels over for one region and
    /// suppress the default content when the handler reports <c>Handled</c>. Borders and gridlines stay with the
    /// grid in both cases, so a handler never has to redraw the chrome.
    /// </summary>
    public partial class ZGrid
    {
        /// <summary>Raised once per painted row before its background is drawn. ColumnIndex is -1.</summary>
        [Category("Behavior")]
        [Description("Lets a handler recolour a row before the grid paints it.")]
        public event EventHandler<ZGridStyleEventArgs>? RowStyle;

        /// <summary>Raised per painted cell after the data source supplied its value.</summary>
        [Category("Behavior")]
        [Description("Lets a handler recolour a cell before the grid paints it.")]
        public event EventHandler<ZGridStyleEventArgs>? CellStyle;

        [Category("Behavior")]
        [Description("Takes over the content of a data cell.")]
        public event EventHandler<ZGridCustomDrawEventArgs>? CustomDrawCell;

        [Category("Behavior")]
        [Description("Takes over the content of a column header.")]
        public event EventHandler<ZGridCustomDrawEventArgs>? CustomDrawColumnHeader;

        [Category("Behavior")]
        [Description("Takes over the content of a group row.")]
        public event EventHandler<ZGridCustomDrawEventArgs>? CustomDrawGroupRow;

        [Category("Behavior")]
        [Description("Takes over the content of a footer summary cell.")]
        public event EventHandler<ZGridCustomDrawEventArgs>? CustomDrawFooterCell;

        [Category("Behavior")]
        [Description("Takes over the content of a card in CardView or TileView.")]
        public event EventHandler<ZGridCustomDrawEventArgs>? CustomDrawCard;

        [Category("Behavior")]
        [Description("Paints the client area that holds no rows.")]
        public event EventHandler<ZGridCustomDrawEventArgs>? CustomDrawEmptySpace;

        private ZGridStyleEventArgs? _rowStyleArgs;
        private ZGridStyleEventArgs? _cellStyleArgs;
        private ZGridCustomDrawEventArgs? _customDrawArgs;
        private GridDrawTarget? _drawTarget;

        /// <summary>True while any owner-draw handler is attached; lets callers skip work the grid will not use.</summary>
        public bool IsOwnerDrawActive =>
            RowStyle != null || CellStyle != null ||
            CustomDrawCell != null || CustomDrawColumnHeader != null || CustomDrawGroupRow != null ||
            CustomDrawFooterCell != null || CustomDrawCard != null || CustomDrawEmptySpace != null;

        private ZGridStyleEventArgs? RaiseRowStyle(int visualRow, int modelRow, bool isSelected, bool isGroupRow)
        {
            EventHandler<ZGridStyleEventArgs>? handler = RowStyle;
            if (handler == null) return null;

            ZGridStyleEventArgs args = _rowStyleArgs ??= new ZGridStyleEventArgs();
            args.Reset(visualRow, modelRow, -1, null, isSelected, isGroupRow);
            handler(this, args);
            return args;
        }

        private ZGridStyleEventArgs? RaiseCellStyle(int visualRow, int modelRow, int columnIndex, bool isSelected)
        {
            EventHandler<ZGridStyleEventArgs>? handler = CellStyle;
            if (handler == null) return null;

            ZeroColumn column = _columns[columnIndex];
            ZGridStyleEventArgs args = _cellStyleArgs ??= new ZGridStyleEventArgs();
            args.Reset(visualRow, modelRow, columnIndex, column, isSelected, false);
            handler(this, args);
            return args;
        }

        private bool RaiseCustomDraw(EventHandler<ZGridCustomDrawEventArgs>? handler, ZGridDrawRegion region, int visualRow, int modelRow, int columnIndex, Rectangle bounds, bool isSelected, string? text, int textHeight)
        {
            if (handler == null || bounds.Width <= 0 || bounds.Height <= 0) return false;

            _drawTarget ??= new GridDrawTarget(this);
            ZGridCustomDrawEventArgs args = _customDrawArgs ??= new ZGridCustomDrawEventArgs(_drawTarget);
            args.Reset(region, visualRow, modelRow, columnIndex,
                columnIndex >= 0 && columnIndex < _columns.Count ? _columns[columnIndex] : null,
                bounds, isSelected, text);

            _drawTarget.Begin(textHeight);
            try
            {
                handler(this, args);
            }
            finally
            {
                _drawTarget.End();
            }

            return args.Handled;
        }

        /// <summary>Cell-level colours applied on top of the value the data source reported.</summary>
        private void ApplyCellStyle(int visualRow, int modelRow, int columnIndex, bool isSelected, ref CellValueBuffer buffer)
        {
            var args = RaiseCellStyle(visualRow, modelRow, columnIndex, isSelected);
            if (args == null) return;

            if (args.BackColor is Color back)
            {
                buffer.BackColor = ToBgr(back);
                buffer.HasCustomBackground = true;
            }
            if (args.TextColor is Color fore) buffer.TextColor = ToBgr(fore);
        }

        private static Rectangle ToClientRect(RECT rect)
        {
            return new Rectangle(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
        }

        private sealed class GridDrawTarget : IZGridDrawTarget
        {
            private readonly ZGrid _grid;
            private int _textHeight;
            private bool _active;

            public GridDrawTarget(ZGrid grid)
            {
                _grid = grid;
            }

            internal void Begin(int textHeight)
            {
                _textHeight = textHeight;
                _active = true;
            }

            internal void End() => _active = false;

            public void FillRectangle(Rectangle bounds, Color color)
            {
                FillRectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height, color);
            }

            public void FillRectangle(int x, int y, int width, int height, Color color)
            {
                if (!_active || width <= 0 || height <= 0) return;
                _grid._dibSection.FillRectangle(x, y, width, height, ToBgr(color));
            }

            public void DrawText(string? text, Rectangle bounds, Color color, CellAlignment alignment)
            {
                if (string.IsNullOrEmpty(text)) return;
                DrawText(text.AsSpan(), bounds, color, alignment);
            }

            public void DrawText(ReadOnlySpan<char> text, Rectangle bounds, Color color, CellAlignment alignment)
            {
                if (!_active || text.IsEmpty) return;
                RECT rect = new RECT(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
                _grid._dibSection.DrawText(text, ref rect, ToBgr(color), alignment, _textHeight);
            }

        }
    }
}
