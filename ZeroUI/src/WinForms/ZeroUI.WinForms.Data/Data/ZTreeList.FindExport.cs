using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ZeroUI.WinForms.Data
{
    public partial class ZTreeList
    {
        /// <summary>
        /// Finds the first visible node whose text or subtext contains <paramref name="query"/>.
        /// Expands ancestors and selects the match when found.
        /// </summary>
        public ZTreeNode? FindNode(string query, bool selectMatch = true)
        {
            if (string.IsNullOrWhiteSpace(query))
                return null;

            string q = query.Trim();
            foreach (var node in EnumerateAllNodes(_nodes))
            {
                if (node.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    node.SubText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ExpandAncestors(node);
                    UpdateVisibleNodes();
                    if (selectMatch)
                        SelectedNode = node;
                    EnsureNodeVisible(node);
                    Invalidate();
                    return node;
                }
            }

            return null;
        }

        /// <summary>
        /// Copies the selected node (or all visible nodes) to the clipboard as TSV.
        /// </summary>
        public void CopySelectionToClipboard()
        {
            var sb = new StringBuilder();
            if (_columns.Count > 0)
            {
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (i > 0) sb.Append('\t');
                    sb.Append(_columns[i].Caption);
                }
                sb.AppendLine();
            }

            IEnumerable<ZTreeNode> rows = _selectedNodes.Count > 0
                ? (IEnumerable<ZTreeNode>)_selectedNodes
                : (_selectedNode != null ? new[] { _selectedNode } : _visibleNodes);

            foreach (var node in rows)
            {
                if (_columns.Count == 0)
                {
                    sb.Append(node.Text);
                    if (!string.IsNullOrEmpty(node.SubText))
                    {
                        sb.Append('\t');
                        sb.Append(node.SubText);
                    }
                    sb.AppendLine();
                    continue;
                }

                for (int i = 0; i < _columns.Count; i++)
                {
                    if (i > 0) sb.Append('\t');
                    string field = _columns[i].FieldName ?? string.Empty;
                    object? val = string.IsNullOrEmpty(field) ? null : node.GetValue(field);
                    if (val == null && i == 0)
                        val = node.Text;
                    sb.Append(val?.ToString() ?? string.Empty);
                }
                sb.AppendLine();
            }

            if (sb.Length > 0)
                Clipboard.SetText(sb.ToString());
        }

        /// <summary>
        /// Exports visible rows to a UTF-8 CSV file.
        /// </summary>
        public void ExportToCsv(string filePath)
        {
            var sb = new StringBuilder();
            if (_columns.Count > 0)
            {
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(CsvEscape(_columns[i].Caption));
                }
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine("Text,SubText");
            }

            foreach (var node in _visibleNodes)
            {
                if (_columns.Count == 0)
                {
                    sb.Append(CsvEscape(node.Text));
                    sb.Append(',');
                    sb.Append(CsvEscape(node.SubText));
                    sb.AppendLine();
                    continue;
                }

                for (int i = 0; i < _columns.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    string field = _columns[i].FieldName ?? string.Empty;
                    object? val = string.IsNullOrEmpty(field) ? null : node.GetValue(field);
                    if (val == null && i == 0)
                        val = node.Text;
                    sb.Append(CsvEscape(val?.ToString() ?? string.Empty));
                }
                sb.AppendLine();
            }

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        /// <summary>
        /// Shows a simple print preview of the visible tree rows.
        /// </summary>
        public void ShowPrintPreview()
        {
            var doc = new PrintDocument();
            int rowIndex = 0;
            doc.PrintPage += (s, e) =>
            {
                if (e.Graphics == null)
                    return;

                float y = e.MarginBounds.Top;
                float left = e.MarginBounds.Left;
                float bottom = e.MarginBounds.Bottom;
                using var font = new Font("Segoe UI", 9f);
                using var brush = new SolidBrush(Color.Black);

                while (rowIndex < _visibleNodes.Count && y + font.GetHeight(e.Graphics) < bottom)
                {
                    var node = _visibleNodes[rowIndex];
                    string line = new string(' ', node.Level * 2) + node.Text;
                    if (!string.IsNullOrEmpty(node.SubText))
                        line += " — " + node.SubText;
                    e.Graphics.DrawString(line, font, brush, left, y);
                    y += font.GetHeight(e.Graphics) + 2f;
                    rowIndex++;
                }

                e.HasMorePages = rowIndex < _visibleNodes.Count;
            };

            using var preview = new PrintPreviewDialog
            {
                Document = doc,
                Width = 900,
                Height = 700
            };
            preview.ShowDialog(FindForm());
        }

        /// <summary>
        /// Saves expand/selection/column width state as JSON.
        /// </summary>
        public string SaveLayoutToJson()
        {
            var sb = new StringBuilder();
            sb.Append('{');
            sb.Append("\"filter\":\"").Append(JsonEscape(_filterText)).Append("\",");
            sb.Append("\"selectedId\":\"").Append(JsonEscape(_selectedNode?.Id ?? string.Empty)).Append("\",");
            sb.Append("\"columns\":[");
            for (int i = 0; i < _columns.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append("{\"field\":\"").Append(JsonEscape(_columns[i].FieldName ?? string.Empty)).Append("\",");
                sb.Append("\"width\":").Append(_columns[i].Width).Append('}');
            }
            sb.Append("],\"expanded\":[");
            bool first = true;
            foreach (var node in EnumerateAllNodes(_nodes))
            {
                if (!node.IsExpanded) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append('"').Append(JsonEscape(node.Id)).Append('"');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        /// <summary>
        /// Restores layout previously produced by <see cref="SaveLayoutToJson"/>.
        /// </summary>
        public void RestoreLayoutFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return;

            // Minimal parser for the shape written by SaveLayoutToJson.
            string filter = ExtractJsonString(json, "filter") ?? string.Empty;
            string selectedId = ExtractJsonString(json, "selectedId") ?? string.Empty;

            BeginUpdate();
            try
            {
                FilterText = filter;

                var expanded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int expIdx = json.IndexOf("\"expanded\":[", StringComparison.Ordinal);
                if (expIdx >= 0)
                {
                    int start = expIdx + "\"expanded\":[".Length;
                    int end = json.IndexOf(']', start);
                    if (end > start)
                    {
                        string body = json.Substring(start, end - start);
                        foreach (var part in body.Split(','))
                        {
                            string id = part.Trim().Trim('"');
                            if (id.Length > 0)
                                expanded.Add(id);
                        }
                    }
                }

                foreach (var node in EnumerateAllNodes(_nodes))
                    node.IsExpanded = expanded.Contains(node.Id);

                UpdateVisibleNodes();

                if (!string.IsNullOrEmpty(selectedId))
                {
                    foreach (var node in EnumerateAllNodes(_nodes))
                    {
                        if (string.Equals(node.Id, selectedId, StringComparison.OrdinalIgnoreCase))
                        {
                            SelectedNode = node;
                            break;
                        }
                    }
                }
            }
            finally
            {
                EndUpdate();
            }
        }

        private void ExpandAncestors(ZTreeNode node)
        {
            var p = node.Parent;
            while (p != null)
            {
                p.IsExpanded = true;
                p = p.Parent;
            }
        }

        private void EnsureNodeVisible(ZTreeNode node)
        {
            int index = _visibleNodes.IndexOf(node);
            if (index < 0)
                return;

            int headerOffset = (_showColumnHeaders && _columns.Count > 0) ? _headerHeight : 0;
            int viewRows = Math.Max(1, (Height - headerOffset) / Math.Max(1, _rowHeight));
            if (index < _scrollOffset)
                _scrollOffset = index;
            else if (index >= _scrollOffset + viewRows)
                _scrollOffset = Math.Max(0, index - viewRows + 1);

            if (_vScrollBar.Visible)
                _vScrollBar.Value = Math.Min(_vScrollBar.Maximum, Math.Max(_vScrollBar.Minimum, _scrollOffset));
        }

        private static IEnumerable<ZTreeNode> EnumerateAllNodes(IEnumerable<ZTreeNode> roots)
        {
            foreach (var root in roots)
            {
                yield return root;
                foreach (var child in EnumerateAllNodes(root.Children))
                    yield return child;
            }
        }

        private static string CsvEscape(string value)
        {
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        private static string JsonEscape(string value)
            => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

        private static string? ExtractJsonString(string json, string key)
        {
            string token = "\"" + key + "\":\"";
            int i = json.IndexOf(token, StringComparison.Ordinal);
            if (i < 0) return null;
            int start = i + token.Length;
            var sb = new StringBuilder();
            for (int p = start; p < json.Length; p++)
            {
                char ch = json[p];
                if (ch == '\\' && p + 1 < json.Length)
                {
                    sb.Append(json[p + 1]);
                    p++;
                    continue;
                }
                if (ch == '"')
                    break;
                sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
