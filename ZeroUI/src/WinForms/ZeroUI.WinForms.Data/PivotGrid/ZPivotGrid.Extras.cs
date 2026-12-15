using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ZeroUI.Core.Pivot;

namespace ZeroUI.WinForms.PivotGrid
{
    public partial class ZPivotGrid
    {
        private int _updateSuspendCount;
        private bool _pendingRefresh;

        public bool IsUpdating => _updateSuspendCount > 0;

        public void BeginUpdate() => _updateSuspendCount++;

        public void EndUpdate()
        {
            if (_updateSuspendCount > 0)
                _updateSuspendCount--;
            if (_updateSuspendCount == 0 && _pendingRefresh)
            {
                _pendingRefresh = false;
                RefreshData();
            }
        }

        /// <summary>
        /// Exports the current pivot matrix to CSV (row headers + data cells).
        /// </summary>
        public void ExportToCsv(string filePath)
        {
            if (_model == null)
            {
                File.WriteAllText(filePath, string.Empty, Encoding.UTF8);
                return;
            }

            var sb = new StringBuilder();
            int rowCount = _model.RowCount;
            int colCount = _model.ColumnCount;

            sb.Append("Row");
            for (int c = 0; c < colCount; c++)
            {
                sb.Append(',');
                sb.Append(CsvEscape(_model.ColumnKeys[c].ToString()));
            }
            sb.AppendLine();

            for (int r = 0; r < rowCount; r++)
            {
                sb.Append(CsvEscape(_model.RowKeys[r].ToString()));
                for (int c = 0; c < colCount; c++)
                {
                    sb.Append(',');
                    object? val = _model.GetCellValue(r, c);
                    sb.Append(CsvEscape(val?.ToString() ?? string.Empty));
                }
                sb.AppendLine();
            }

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        /// <summary>
        /// Saves field area assignments as a compact JSON document.
        /// </summary>
        public string SaveLayoutToJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"fields\":[");
            for (int i = 0; i < _engine.Fields.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var f = _engine.Fields[i];
                sb.Append("{\"name\":\"").Append(JsonEscape(f.FieldName)).Append("\",");
                sb.Append("\"area\":\"").Append(f.Area).Append("\",");
                sb.Append("\"caption\":\"").Append(JsonEscape(f.Caption ?? f.FieldName)).Append("\"}");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        /// <summary>
        /// Queues <see cref="RefreshData"/> when inside a BeginUpdate block.
        /// </summary>
        public void RequestRefreshData()
        {
            if (_updateSuspendCount > 0)
            {
                _pendingRefresh = true;
                return;
            }

            RefreshData();
        }

        private static string CsvEscape(string value)
        {
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        private static string JsonEscape(string value)
            => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
