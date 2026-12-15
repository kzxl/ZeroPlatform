using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridEditFormTests
    {
        private sealed class Row
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Notes { get; set; } = string.Empty;
        }

        [Fact]
        public void ShowEditForm_InvalidModelRow_ReturnsFalseWithoutDialog()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                Assert.Null(grid.CreateEditForm(-1));
                Assert.Null(grid.CreateEditForm(0));
                Assert.False(grid.ShowEditForm(-1));
                Assert.False(grid.ShowEditForm(0));
            });
        }

        [Fact]
        public void CreateEditForm_VisibleColumns_BuildsEditorsWithoutShowing()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Id", "ID", 60));
                grid.Columns.Add(new ZeroColumn("Name", "Name", 120));
                grid.Columns.Add(new ZeroColumn("Notes", "Notes", 160) { IsVisible = false });

                var data = new List<Row>
                {
                    new Row { Id = 1, Name = "Alpha", Notes = "hidden" },
                    new Row { Id = 2, Name = "Beta", Notes = "hidden2" }
                };
                grid.DataSource = new ZeroListSource<Row>(data, grid.Columns);

                using Form? form = grid.CreateEditForm(0);
                Assert.NotNull(form);
                Assert.Equal("Edit Row", form!.Text);
                Assert.IsType<Dictionary<int, TextBox>>(form.Tag);

                var editors = (Dictionary<int, TextBox>)form.Tag!;
                Assert.Equal(2, editors.Count);
                Assert.True(editors.ContainsKey(0));
                Assert.True(editors.ContainsKey(1));
                Assert.False(editors.ContainsKey(2));
                Assert.Equal("1", editors[0].Text);
                Assert.Equal("Alpha", editors[1].Text);
            });
        }

        [Fact]
        public void CommitEditFormValues_EditableSource_WritesViaSetCellValue()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Id", "ID", 60));
                grid.Columns.Add(new ZeroColumn("Name", "Name", 120));

                var data = new List<Row>
                {
                    new Row { Id = 10, Name = "Before" }
                };
                grid.DataSource = new ZeroListSource<Row>(data, grid.Columns);

                grid.CommitEditFormValues(0, new Dictionary<int, string> { [0] = "10", [1] = "After" });
                Assert.Equal("After", data[0].Name);
            });
        }

        [Fact]
        public void CommitEditFormValues_NonEditableSource_RaisesEditFormCommitted()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Col0", "Col 0", 80));
                grid.DataSource = new ReadOnlyVirtualSource(3, 1);

                EditFormCommittedEventArgs? raised = null;
                grid.EditFormCommitted += (_, e) => raised = e;

                grid.CommitEditFormValues(1, new Dictionary<int, string> { [0] = "new" });

                Assert.NotNull(raised);
                Assert.Equal(1, raised!.ModelRowIndex);
                Assert.Equal("new", raised.Values[0]);
            });
        }

        private sealed class ReadOnlyVirtualSource : IZeroVirtualSource
        {
            public int TotalRowCount { get; }
            public int TotalColumnCount { get; }

            public ReadOnlyVirtualSource(int rows, int cols)
            {
                TotalRowCount = rows;
                TotalColumnCount = cols;
            }

            public void GetCellValue(int rowIndex, int columnIndex, ref CellValueBuffer buffer)
            {
                buffer.Text = $"R{rowIndex}C{columnIndex}".AsSpan();
            }
        }
    }
}
