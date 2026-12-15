using System.Collections.Generic;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridFindPanelTests
    {
        private sealed class Row
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
        }

        [Fact]
        public void FindPanel_ShowHideAndFindNext_ShouldSelectMatchingRow()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Id", "ID", 60));
                grid.Columns.Add(new ZeroColumn("Name", "Name", 120));

                var data = new List<Row>
                {
                    new Row { Id = 1, Name = "Alpha" },
                    new Row { Id = 2, Name = "Beta" },
                    new Row { Id = 3, Name = "Gamma" }
                };
                grid.DataSource = new ZeroListSource<Row>(data, grid.Columns);

                Assert.False(grid.IsFindPanelVisible);

                grid.ShowFindPanel();
                Assert.True(grid.IsFindPanelVisible);

                grid.FindQuery = "gam";
                Assert.True(grid.FindNext());
                Assert.Equal(2, grid.SelectedVisualRow);
                Assert.Equal("Gamma", grid.GetCellDisplayText(grid.SelectedVisualRow, 1));

                Assert.True(grid.FindPrevious());
                Assert.Equal(2, grid.SelectedVisualRow);

                grid.HideFindPanel();
                Assert.False(grid.IsFindPanelVisible);
            });
        }

        [Fact]
        public void FindPanel_FindNext_NoMatch_ShouldReturnFalse()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Name", "Name", 120));
                var data = new List<Row> { new Row { Id = 1, Name = "Alpha" } };
                grid.DataSource = new ZeroListSource<Row>(data, grid.Columns);

                grid.FindQuery = "zzz";
                Assert.False(grid.FindNext());
            });
        }
    }
}
