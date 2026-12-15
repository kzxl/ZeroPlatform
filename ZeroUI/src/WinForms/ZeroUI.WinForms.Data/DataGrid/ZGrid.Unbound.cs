using System;
using System.Collections.Generic;
using System.Text;
using ZeroUI.Core.Data;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>Arguments for supplying or committing unbound column values.</summary>
    public sealed class CustomUnboundColumnDataEventArgs : EventArgs
    {
        public int ModelRowIndex { get; }
        public int ColumnIndex { get; }
        public ZeroColumn Column { get; }
        public bool IsGet { get; }
        public object? Value { get; set; }

        public CustomUnboundColumnDataEventArgs(int modelRowIndex, int columnIndex, ZeroColumn column, bool isGet, object? value)
        {
            ModelRowIndex = modelRowIndex;
            ColumnIndex = columnIndex;
            Column = column;
            IsGet = isGet;
            Value = value;
        }
    }

    public partial class ZGrid
    {
        private readonly Dictionary<(int Row, int Col), object?> _unboundValues = new Dictionary<(int, int), object?>();

        /// <summary>
        /// Raised when an unbound column needs a value (IsGet=true) or when an edited value is committed (IsGet=false).
        /// </summary>
        public event EventHandler<CustomUnboundColumnDataEventArgs>? CustomUnboundColumnData;

        /// <summary>Returns display text for a model row/column, including unbound resolution.</summary>
        public string GetModelCellDisplayText(int modelRow, int columnIndex)
        {
            CellValueBuffer buffer = new CellValueBuffer();
            GetCellValueResolved(modelRow, columnIndex, ref buffer);
            return buffer.Text.ToString();
        }

        private void GetCellValueResolved(int modelRow, int columnIndex, ref CellValueBuffer buffer)
        {
            if (_dataSource == null || columnIndex < 0 || columnIndex >= _columns.Count)
            {
                buffer.Reset();
                return;
            }

            ZeroColumn column = _columns[columnIndex];
            if (!column.IsUnbound)
            {
                _dataSource.GetCellValue(modelRow, columnIndex, ref buffer);
                return;
            }

            object? value = null;
            if (_unboundValues.TryGetValue((modelRow, columnIndex), out object? stored))
                value = stored;

            var args = new CustomUnboundColumnDataEventArgs(modelRow, columnIndex, column, isGet: true, value);
            CustomUnboundColumnData?.Invoke(this, args);
            value = args.Value;

            if (value == null && !string.IsNullOrEmpty(column.UnboundExpression))
                value = EvaluateUnboundExpression(modelRow, column.UnboundExpression!);

            string text = value?.ToString() ?? string.Empty;
            buffer.Text = text.AsSpan();
        }

        private void SetUnboundCellValue(int modelRow, int columnIndex, object? value)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count)
                return;

            ZeroColumn column = _columns[columnIndex];
            if (!column.IsUnbound)
                return;

            _unboundValues[(modelRow, columnIndex)] = value;
            var args = new CustomUnboundColumnDataEventArgs(modelRow, columnIndex, column, isGet: false, value);
            CustomUnboundColumnData?.Invoke(this, args);
        }

        private string EvaluateUnboundExpression(int modelRow, string expression)
        {
            if (_dataSource == null || expression.IndexOf('{') < 0)
                return expression;

            var sb = new StringBuilder(expression.Length + 16);
            int i = 0;
            while (i < expression.Length)
            {
                char ch = expression[i];
                if (ch == '{')
                {
                    int end = expression.IndexOf('}', i + 1);
                    if (end < 0)
                    {
                        sb.Append(expression, i, expression.Length - i);
                        break;
                    }

                    string field = expression.Substring(i + 1, end - i - 1);
                    int col = FindColumnIndexByFieldName(field);
                    if (col >= 0)
                    {
                        CellValueBuffer buf = new CellValueBuffer();
                        _dataSource.GetCellValue(modelRow, col, ref buf);
                        sb.Append(buf.Text.ToString());
                    }
                    i = end + 1;
                    continue;
                }

                sb.Append(ch);
                i++;
            }

            return sb.ToString();
        }

        private int FindColumnIndexByFieldName(string fieldName)
        {
            for (int c = 0; c < _columns.Count; c++)
            {
                if (string.Equals(_columns[c].FieldName, fieldName, StringComparison.OrdinalIgnoreCase))
                    return c;
            }
            return -1;
        }
    }
}
