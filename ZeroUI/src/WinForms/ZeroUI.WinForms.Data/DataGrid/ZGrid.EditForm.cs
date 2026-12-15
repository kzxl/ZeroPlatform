using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.Layout;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Values committed from <see cref="ZGrid.ShowEditForm"/> when the bound source does not
    /// implement <see cref="IZeroEditableSource"/>.
    /// </summary>
    public sealed class EditFormCommittedEventArgs : EventArgs
    {
        public EditFormCommittedEventArgs(int modelRowIndex, IReadOnlyDictionary<int, string> values)
        {
            ModelRowIndex = modelRowIndex;
            Values = values ?? throw new ArgumentNullException(nameof(values));
        }

        /// <summary>Model row index that was edited.</summary>
        public int ModelRowIndex { get; }

        /// <summary>Map of column index to the text entered for that column.</summary>
        public IReadOnlyDictionary<int, string> Values { get; }
    }

    public partial class ZGrid
    {
        /// <summary>
        /// Raised when the user confirms the edit form and the data source does not expose
        /// <see cref="IZeroEditableSource.SetCellValue"/>.
        /// </summary>
        [Category("Action")]
        [Description("Raised when ShowEditForm commits and the data source is not IZeroEditableSource.")]
        public event EventHandler<EditFormCommittedEventArgs>? EditFormCommitted;

        /// <summary>
        /// Builds a modal edit form hosting a text editor for each visible column of
        /// <paramref name="modelRow"/>. Returns null when the row is out of range or there is no data.
        /// </summary>
        public Form? CreateEditForm(int modelRow)
        {
            if (_dataSource == null || modelRow < 0 || modelRow >= _dataSource.TotalRowCount)
                return null;

            var visible = new List<(int Index, ZeroColumn Column)>();
            for (int c = 0; c < _columns.Count; c++)
            {
                if (_columns[c].IsVisible)
                    visible.Add((c, _columns[c]));
            }

            if (visible.Count == 0)
                return null;

            var form = new Form
            {
                Text = "Edit Row",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                AutoScaleMode = AutoScaleMode.Dpi,
                ClientSize = new Size(480, Math.Min(560, 120 + visible.Count * 40)),
                BackColor = ZeroTheme.Colors.Surface,
                ForeColor = ZeroTheme.Colors.TextPrimary,
                Font = Font ?? SystemFonts.DefaultFont
            };

            var layout = new ZLayoutControl
            {
                Dock = DockStyle.Fill,
                DefaultLabelWidth = 120,
                ItemHeight = 28,
                RowSpacing = 6
            };

            var group = layout.AddGroup("Fields", columnsCount: 1, isCollapsible: false);
            group.IsExpanded = true;

            var editors = new Dictionary<int, TextBox>(visible.Count);
            CellValueBuffer buf = new CellValueBuffer();

            for (int i = 0; i < visible.Count; i++)
            {
                int colIndex = visible[i].Index;
                ZeroColumn col = visible[i].Column;
                string label = !string.IsNullOrEmpty(col.HeaderText) ? col.HeaderText : col.FieldName;
                if (string.IsNullOrEmpty(label)) label = $"Column {colIndex}";

                buf.Reset();
                _dataSource.GetCellValue(modelRow, colIndex, ref buf);

                var tb = new TextBox
                {
                    Text = buf.Text.ToString(),
                    ReadOnly = col.ReadOnly,
                    Dock = DockStyle.Fill,
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = ZeroTheme.Colors.Surface,
                    ForeColor = ZeroTheme.Colors.TextPrimary
                };
                editors[colIndex] = tb;
                group.AddItem(label, tb, isRequired: false, columnSpan: 1);
            }

            var buttonBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8, 8, 8, 8),
                WrapContents = false,
                BackColor = ZeroTheme.Colors.Surface
            };

            var btnCancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                AutoSize = true,
                Margin = new Padding(8, 0, 0, 0)
            };
            var btnOk = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                AutoSize = true,
                Margin = new Padding(8, 0, 0, 0)
            };

            buttonBar.Controls.Add(btnCancel);
            buttonBar.Controls.Add(btnOk);

            form.Controls.Add(layout);
            form.Controls.Add(buttonBar);
            form.AcceptButton = btnOk;
            form.CancelButton = btnCancel;

            // Stash editors on Tag so ShowEditForm can read them after ShowDialog.
            form.Tag = editors;
            return form;
        }

        /// <summary>
        /// Opens a modal form with simple editors for each visible column of <paramref name="modelRow"/>.
        /// On OK, writes values through <see cref="IZeroEditableSource.SetCellValue"/> when available;
        /// otherwise raises <see cref="EditFormCommitted"/>.
        /// </summary>
        /// <returns>True when a form was shown; false when the row could not be edited.</returns>
        public bool ShowEditForm(int modelRow)
        {
            Form? form = CreateEditForm(modelRow);
            if (form == null)
                return false;

            using (form)
            {
                IWin32Window? owner = FindForm();
                DialogResult result = owner != null ? form.ShowDialog(owner) : form.ShowDialog();
                if (result != DialogResult.OK)
                    return true;

                if (form.Tag is not Dictionary<int, TextBox> editors)
                    return true;

                var values = new Dictionary<int, string>(editors.Count);
                foreach (var kvp in editors)
                    values[kvp.Key] = kvp.Value.Text ?? string.Empty;

                CommitEditFormValues(modelRow, values);
            }

            return true;
        }

        /// <summary>
        /// Applies values collected by the edit form. Prefer <see cref="ShowEditForm"/>; this entry point
        /// exists so hosts and tests can commit without showing the modal.
        /// </summary>
        public void CommitEditFormValues(int modelRow, IReadOnlyDictionary<int, string> values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));

            if (_dataSource is IZeroEditableSource editable)
            {
                foreach (var kvp in values)
                {
                    int colIndex = kvp.Key;
                    if (colIndex < 0 || colIndex >= _columns.Count) continue;
                    if (_columns[colIndex].ReadOnly) continue;
                    if (!editable.IsCellEditable(modelRow, colIndex)) continue;
                    editable.SetCellValue(modelRow, colIndex, kvp.Value);
                }

                Invalidate();
                return;
            }

            EditFormCommitted?.Invoke(this, new EditFormCommittedEventArgs(modelRow, values));
            Invalidate();
        }
    }
}
