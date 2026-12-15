using System.Text;

namespace ZeroUI.WinForms.Layout
{
    public partial class ZLayoutControl
    {
        /// <summary>
        /// Exports group titles, column counts, and expanded state as JSON.
        /// </summary>
        public string ExportLayoutJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"groups\":[");
            for (int i = 0; i < _groups.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var g = _groups[i];
                sb.Append("{\"title\":\"").Append(Escape(g.Title)).Append("\",");
                sb.Append("\"columns\":").Append(g.ColumnsCount).Append(',');
                sb.Append("\"expanded\":").Append(g.IsExpanded ? "true" : "false").Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        /// <summary>
        /// Restores expanded flags for groups matched by title from <see cref="ExportLayoutJson"/>.
        /// </summary>
        public void ImportLayoutJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;

            foreach (var group in _groups)
            {
                string token = "\"title\":\"" + Escape(group.Title) + "\"";
                int idx = json.IndexOf(token, System.StringComparison.Ordinal);
                if (idx < 0) continue;
                int exp = json.IndexOf("\"expanded\":", idx, System.StringComparison.Ordinal);
                if (exp < 0) continue;
                bool expanded = json.IndexOf("true", exp, System.Math.Min(12, json.Length - exp), System.StringComparison.Ordinal) >= 0;
                group.IsExpanded = expanded;
            }

            PerformSmartLayout();
        }

        private static string Escape(string value)
            => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
