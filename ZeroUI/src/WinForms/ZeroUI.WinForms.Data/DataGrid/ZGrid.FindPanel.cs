using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Overlay find panel for <see cref="ZGrid"/>: Ctrl+F shows a search bar; FindNext/FindPrevious walk
    /// visible cell text via <see cref="GetCellDisplayText"/> (backed by the data source's GetCellValue).
    /// </summary>
    public partial class ZGrid
    {
        private Panel? _findPanel;
        private TextBox? _findTextBox;
        private Label? _findMatchLabel;
        private Button? _findNextButton;
        private Button? _findPrevButton;
        private Button? _findCloseButton;
        private string _findQuery = string.Empty;
        private int _findMatchVisualRow = -1;
        private int _findMatchColumn = -1;
        private bool _findPanelVisible;

        /// <summary>
        /// Gets a value indicating whether the overlay find panel is currently shown.
        /// </summary>
        [Browsable(false)]
        public bool IsFindPanelVisible => _findPanelVisible;

        /// <summary>
        /// Gets or sets the current find query text. Setting the value updates the overlay text box when visible.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string FindQuery
        {
            get => _findQuery;
            set
            {
                _findQuery = value ?? string.Empty;
                if (_findTextBox != null && !string.Equals(_findTextBox.Text, _findQuery, StringComparison.Ordinal))
                {
                    _findTextBox.Text = _findQuery;
                }
            }
        }

        /// <summary>
        /// Shows the overlay find panel and focuses the search box.
        /// </summary>
        public void ShowFindPanel()
        {
            EnsureFindPanelCreated();
            if (_findPanel == null) return;

            _findPanel.Visible = true;
            _findPanel.BringToFront();
            _findPanelVisible = true;
            LayoutFindPanel();
            _findTextBox?.Focus();
            _findTextBox?.SelectAll();
            Invalidate();
        }

        /// <summary>
        /// Hides the overlay find panel without clearing the last query.
        /// </summary>
        public void HideFindPanel()
        {
            if (_findPanel != null)
            {
                _findPanel.Visible = false;
            }
            _findPanelVisible = false;
            Invalidate();
        }

        /// <summary>
        /// Finds the next visible cell whose display text contains the current query (case-insensitive).
        /// Starts after the current match (or selection when no match yet). Returns true when a match is selected.
        /// </summary>
        public bool FindNext()
        {
            SyncFindQueryFromTextBox();
            return FindMatch(forward: true);
        }

        /// <summary>
        /// Finds the previous visible cell whose display text contains the current query (case-insensitive).
        /// </summary>
        public bool FindPrevious()
        {
            SyncFindQueryFromTextBox();
            return FindMatch(forward: false);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.F))
            {
                ShowFindPanel();
                return true;
            }

            if (_findPanelVisible && keyData == Keys.Escape)
            {
                HideFindPanel();
                Focus();
                return true;
            }

            if (_findPanelVisible && keyData == Keys.F3)
            {
                FindNext();
                return true;
            }

            if (_findPanelVisible && keyData == (Keys.Shift | Keys.F3))
            {
                FindPrevious();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void EnsureFindPanelCreated()
        {
            if (_findPanel != null) return;

            _findPanel = new Panel
            {
                Height = 36,
                Dock = DockStyle.Top,
                Visible = false,
                Padding = new Padding(8, 4, 8, 4),
                BackColor = ZeroTheme.Colors.Surface
            };

            _findTextBox = new TextBox
            {
                Width = 220,
                Height = 24,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Font,
                BackColor = ZeroTheme.Colors.BgInput,
                ForeColor = ZeroTheme.Colors.TextPrimary
            };
            _findTextBox.KeyDown += FindTextBox_KeyDown;
            _findTextBox.TextChanged += (s, e) =>
            {
                _findQuery = _findTextBox.Text ?? string.Empty;
                UpdateFindMatchLabel(matched: null);
            };

            _findPrevButton = CreateFindButton("▲");
            _findPrevButton.Click += (s, e) => FindPrevious();

            _findNextButton = CreateFindButton("▼");
            _findNextButton.Click += (s, e) => FindNext();

            _findCloseButton = CreateFindButton("✕");
            _findCloseButton.Click += (s, e) =>
            {
                HideFindPanel();
                Focus();
            };

            _findMatchLabel = new Label
            {
                AutoSize = false,
                Width = 120,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = ZeroTheme.Colors.TextSecondary,
                Text = string.Empty
            };

            _findPanel.Controls.Add(_findTextBox);
            _findPanel.Controls.Add(_findPrevButton);
            _findPanel.Controls.Add(_findNextButton);
            _findPanel.Controls.Add(_findCloseButton);
            _findPanel.Controls.Add(_findMatchLabel);
            _findPanel.Resize += (s, e) => LayoutFindPanel();

            Controls.Add(_findPanel);
            LayoutFindPanel();
        }

        private static Button CreateFindButton(string text)
        {
            var btn = new Button
            {
                Text = text,
                Width = 28,
                Height = 24,
                FlatStyle = FlatStyle.Flat,
                TabStop = false,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void LayoutFindPanel()
        {
            if (_findPanel == null || _findTextBox == null || _findPrevButton == null ||
                _findNextButton == null || _findCloseButton == null || _findMatchLabel == null)
            {
                return;
            }

            int y = Math.Max(4, (_findPanel.ClientSize.Height - 24) / 2);
            int x = 8;
            _findTextBox.Location = new Point(x, y);
            x += _findTextBox.Width + 6;
            _findPrevButton.Location = new Point(x, y);
            x += _findPrevButton.Width + 2;
            _findNextButton.Location = new Point(x, y);
            x += _findNextButton.Width + 8;
            _findMatchLabel.Location = new Point(x, y);
            _findMatchLabel.Width = Math.Max(60, _findPanel.ClientSize.Width - x - _findCloseButton.Width - 16);
            _findCloseButton.Location = new Point(_findPanel.ClientSize.Width - _findCloseButton.Width - 8, y);
        }

        private void FindTextBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (e.Shift) FindPrevious();
                else FindNext();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                HideFindPanel();
                Focus();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void SyncFindQueryFromTextBox()
        {
            if (_findTextBox != null)
            {
                _findQuery = _findTextBox.Text ?? string.Empty;
            }
        }

        private bool FindMatch(bool forward)
        {
            if (string.IsNullOrWhiteSpace(_findQuery) || VisualRowCount <= 0 || _columns.Count == 0)
            {
                UpdateFindMatchLabel(matched: false);
                return false;
            }

            string query = _findQuery.Trim();
            int startRow = _findMatchVisualRow >= 0 ? _findMatchVisualRow : Math.Max(0, _selectedVisualRow);
            int startCol = _findMatchColumn >= 0 ? _findMatchColumn : -1;

            int rowCount = VisualRowCount;
            int colCount = _columns.Count;

            int row = startRow;
            int col = startCol;
            if (forward)
            {
                col++;
                if (col >= colCount)
                {
                    col = 0;
                    row++;
                    if (row >= rowCount) row = 0;
                }
            }
            else
            {
                col--;
                if (col < 0)
                {
                    col = colCount - 1;
                    row--;
                    if (row < 0) row = rowCount - 1;
                }
            }

            int guard = rowCount * Math.Max(1, colCount);
            for (int i = 0; i < guard; i++)
            {
                if (col >= 0 && col < colCount && _columns[col].IsVisible)
                {
                    string cellText = GetFindCellText(row, col);
                    if (!string.IsNullOrEmpty(cellText) &&
                        cellText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _findMatchVisualRow = row;
                        _findMatchColumn = col;
                        SelectedVisualRow = row;
                        EnsureRowVisible(row);
                        UpdateFindMatchLabel(matched: true);
                        Invalidate();
                        return true;
                    }
                }

                if (forward)
                {
                    col++;
                    if (col >= colCount)
                    {
                        col = 0;
                        row++;
                        if (row >= rowCount) row = 0;
                    }
                }
                else
                {
                    col--;
                    if (col < 0)
                    {
                        col = colCount - 1;
                        row--;
                        if (row < 0) row = rowCount - 1;
                    }
                }
            }

            UpdateFindMatchLabel(matched: false);
            return false;
        }

        /// <summary>
        /// Resolves visible cell text for find. Prefer <see cref="GetCellDisplayText"/>; fall back to the
        /// data source when needed.
        /// </summary>
        private string GetFindCellText(int visualRow, int colIndex)
        {
            string display = GetCellDisplayText(visualRow, colIndex);
            if (!string.IsNullOrEmpty(display) || _dataSource == null)
            {
                return display;
            }

            int modelRow = GetModelRowIndex(visualRow);
            if (modelRow < 0) return string.Empty;

            var buf = new CellValueBuffer();
            _dataSource.GetCellValue(modelRow, colIndex, ref buf);
            return buf.Text.ToString();
        }

        private void UpdateFindMatchLabel(bool? matched)
        {
            if (_findMatchLabel == null) return;
            if (string.IsNullOrWhiteSpace(_findQuery))
            {
                _findMatchLabel.Text = string.Empty;
                return;
            }

            if (matched == true)
            {
                _findMatchLabel.Text = "Match found";
            }
            else if (matched == false)
            {
                _findMatchLabel.Text = "No matches";
            }
            else
            {
                _findMatchLabel.Text = string.Empty;
            }
        }
    }
}
