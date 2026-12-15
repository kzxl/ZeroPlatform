using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ZeroUI.WinForms.DataGrid
{
    public partial class ZGrid
    {
        private Panel? _filterPanel;
        private Label? _filterSummaryLabel;
        private bool _showFilterPanel;

        public bool ShowFilterPanel
        {
            get => _showFilterPanel;
            set
            {
                if (_showFilterPanel == value) return;
                _showFilterPanel = value;
                EnsureFilterPanel();
                _filterPanel!.Visible = value;
                RefreshFilterPanelSummary();
                PerformLayout();
                Invalidate();
            }
        }

        public void RefreshFilterPanelSummary()
        {
            if (_filterSummaryLabel == null) return;
            _filterSummaryLabel.Text = BuildFilterSummaryText();
        }

        public void ClearAllColumnFilters()
        {
            // Clear auto-filter row text buffers when present via existing API surface.
            try
            {
                var clear = GetType().GetMethod("ClearAutoFilter", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                clear?.Invoke(this, null);
            }
            catch
            {
                // ignore
            }

            RefreshFilterPanelSummary();
            Invalidate();
        }

        private string BuildFilterSummaryText()
        {
            var sb = new StringBuilder();
            sb.Append("Filters: ");
            int active = 0;
            if (ShowAutoFilterRow)
            {
                sb.Append("AutoFilterRow on");
                active++;
            }

            if (active == 0)
                sb.Append("(none)");
            return sb.ToString();
        }

        private void EnsureFilterPanel()
        {
            if (_filterPanel != null) return;
            _filterPanel = new Panel
            {
                Height = 28,
                Dock = DockStyle.Bottom,
                Visible = false,
                BackColor = Color.FromArgb(245, 245, 247)
            };
            _filterSummaryLabel = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                Text = BuildFilterSummaryText()
            };
            var clear = new Button
            {
                Text = "Clear",
                Dock = DockStyle.Right,
                Width = 64
            };
            clear.Click += (_, __) => ClearAllColumnFilters();
            _filterPanel.Controls.Add(_filterSummaryLabel);
            _filterPanel.Controls.Add(clear);
            Controls.Add(_filterPanel);
        }
    }
}
