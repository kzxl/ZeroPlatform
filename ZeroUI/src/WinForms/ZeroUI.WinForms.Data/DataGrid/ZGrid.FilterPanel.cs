using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Lean filter summary bar for <see cref="ZGrid"/>: lists active auto-filter / column-value filter
    /// criteria as chips and offers a one-click clear.
    /// </summary>
    public partial class ZGrid
    {
        private Panel? _filterPanel;
        private FlowLayoutPanel? _filterChipHost;
        private Button? _clearFiltersButton;
        private Label? _filterEmptyLabel;
        private bool _showFilterPanel;

        /// <summary>
        /// Gets or sets whether the filter summary bar is visible. When shown, it reflects active
        /// <see cref="ColumnFilters"/> and column value filters from the auto-filter row / popup.
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("Shows a summary bar of active auto-filter and column filter criteria.")]
        public bool ShowFilterPanel
        {
            get => _showFilterPanel;
            set
            {
                if (_showFilterPanel == value) return;
                _showFilterPanel = value;
                EnsureFilterPanelCreated();
                if (_filterPanel != null)
                {
                    _filterPanel.Visible = value;
                    if (value)
                    {
                        _filterPanel.BringToFront();
                        RefreshFilterPanelSummary();
                    }
                }
                Invalidate();
            }
        }

        /// <summary>
        /// Clears auto-filter text criteria and column value filters, then refreshes the summary bar.
        /// </summary>
        public void ClearFilters()
        {
            bool hadTextFilters = _columnFilters.Count > 0;
            bool hadValueFilters = _columnValueFilters.Count > 0;

            if (hadTextFilters)
            {
                _columnFilters.Clear();
            }

            if (hadValueFilters)
            {
                _columnValueFilters.Clear();
            }

            if (hadTextFilters)
            {
                ApplyColumnFilters();
            }
            else if (hadValueFilters)
            {
                ApplyAllColumnFilters();
            }
            else
            {
                ApplyFilter(null);
            }

            if (_autoFilterEditor != null && _autoFilterEditor.Visible)
            {
                _autoFilterEditor.Text = string.Empty;
            }

            RefreshFilterPanelSummary();
        }

        /// <summary>
        /// Rebuilds the chip/summary contents from the current filter dictionaries.
        /// Safe to call when the panel is hidden.
        /// </summary>
        public void RefreshFilterPanelSummary()
        {
            if (_filterPanel == null || !_showFilterPanel) return;
            EnsureFilterPanelCreated();
            if (_filterChipHost == null || _filterEmptyLabel == null || _clearFiltersButton == null) return;

            _filterChipHost.SuspendLayout();
            _filterChipHost.Controls.Clear();

            var chips = BuildFilterChipTexts();
            if (chips.Count == 0)
            {
                _filterEmptyLabel.Text = "No active filters";
                _filterEmptyLabel.Visible = true;
                _clearFiltersButton.Enabled = false;
            }
            else
            {
                _filterEmptyLabel.Visible = false;
                _clearFiltersButton.Enabled = true;
                foreach (string text in chips)
                {
                    _filterChipHost.Controls.Add(CreateFilterChip(text));
                }
            }

            _filterChipHost.ResumeLayout();
            LayoutFilterPanel();
        }

        /// <summary>
        /// Called from filter mutation paths in the main grid partial.
        /// </summary>
        private void NotifyFilterPanelChanged()
        {
            if (_showFilterPanel)
            {
                RefreshFilterPanelSummary();
            }
        }

        private void EnsureFilterPanelCreated()
        {
            if (_filterPanel != null) return;

            _filterPanel = new Panel
            {
                Height = 34,
                Dock = DockStyle.Bottom,
                Visible = _showFilterPanel,
                Padding = new Padding(8, 4, 8, 4),
                BackColor = ZeroTheme.Colors.Surface
            };

            _clearFiltersButton = new Button
            {
                Text = "Clear",
                Width = 64,
                Height = 24,
                FlatStyle = FlatStyle.Flat,
                TabStop = false,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _clearFiltersButton.FlatAppearance.BorderSize = 1;
            _clearFiltersButton.FlatAppearance.BorderColor = ZeroTheme.Colors.BorderDefault;
            _clearFiltersButton.Click += (s, e) => ClearFilters();

            _filterEmptyLabel = new Label
            {
                AutoSize = false,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = ZeroTheme.Colors.TextSecondary,
                Text = "No active filters"
            };

            _filterChipHost = new FlowLayoutPanel
            {
                AutoScroll = true,
                WrapContents = false,
                Height = 26,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            _filterPanel.Controls.Add(_filterChipHost);
            _filterPanel.Controls.Add(_filterEmptyLabel);
            _filterPanel.Controls.Add(_clearFiltersButton);
            _filterPanel.Resize += (s, e) => LayoutFilterPanel();

            Controls.Add(_filterPanel);
            LayoutFilterPanel();
        }

        private void LayoutFilterPanel()
        {
            if (_filterPanel == null || _filterChipHost == null ||
                _filterEmptyLabel == null || _clearFiltersButton == null)
            {
                return;
            }

            int y = Math.Max(4, (_filterPanel.ClientSize.Height - 24) / 2);
            _clearFiltersButton.Location = new Point(
                _filterPanel.ClientSize.Width - _clearFiltersButton.Width - 8, y);

            int contentWidth = Math.Max(40, _clearFiltersButton.Left - 16);
            _filterEmptyLabel.SetBounds(8, y, contentWidth, 24);
            _filterChipHost.SetBounds(8, y, contentWidth, 26);
        }

        private List<string> BuildFilterChipTexts()
        {
            var chips = new List<string>();

            foreach (var kvp in _columnFilters)
            {
                if (string.IsNullOrWhiteSpace(kvp.Value)) continue;
                string caption = GetFilterColumnCaption(kvp.Key);
                chips.Add($"{caption}: {kvp.Value.Trim()}");
            }

            foreach (var kvp in _columnValueFilters)
            {
                if (kvp.Value == null || kvp.Value.Count == 0) continue;
                string caption = GetFilterColumnCaption(kvp.Key);
                var sb = new StringBuilder();
                int n = 0;
                foreach (string v in kvp.Value)
                {
                    if (n > 0) sb.Append(", ");
                    sb.Append(v);
                    n++;
                    if (n >= 3)
                    {
                        int remaining = kvp.Value.Count - n;
                        if (remaining > 0) sb.Append($" +{remaining}");
                        break;
                    }
                }
                chips.Add($"{caption}: {sb}");
            }

            return chips;
        }

        private string GetFilterColumnCaption(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count) return $"Col {columnIndex}";
            var col = _columns[columnIndex];
            if (!string.IsNullOrWhiteSpace(col.HeaderText)) return col.HeaderText;
            if (!string.IsNullOrWhiteSpace(col.FieldName)) return col.FieldName;
            return $"Col {columnIndex}";
        }

        private static Label CreateFilterChip(string text)
        {
            return new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 2, 6, 2),
                Padding = new Padding(8, 2, 8, 2),
                BackColor = ZeroTheme.Colors.BgCard,
                ForeColor = ZeroTheme.Colors.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Text = text,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }
    }
}
