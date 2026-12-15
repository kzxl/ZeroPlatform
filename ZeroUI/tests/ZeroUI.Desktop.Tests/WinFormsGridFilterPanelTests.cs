using System.Collections.Generic;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridFilterPanelTests
    {
        private sealed class Row
        {
            public int Id { get; set; }
            public string Category { get; set; } = string.Empty;
        }

        [Fact]
        public void FilterPanel_ShowAndClearFilters_ShouldReflectAutoFilterCriteria()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Id", "ID", 60));
                grid.Columns.Add(new ZeroColumn("Category", "Category", 120));

                var data = new List<Row>
                {
                    new Row { Id = 1, Category = "Optical" },
                    new Row { Id = 2, Category = "Electrical" },
                    new Row { Id = 3, Category = "Optical" }
                };
                grid.DataSource = new ZeroListSource<Row>(data, grid.Columns);
                grid.ShowAutoFilterRow = true;
                grid.ShowFilterPanel = true;

                Assert.True(grid.ShowFilterPanel);
                Assert.Equal(3, grid.VisualRowCount);

                grid.SetColumnFilter(1, "Optical");
                Assert.Equal(2, grid.VisualRowCount);
                Assert.True(grid.ColumnFilters.ContainsKey(1));

                grid.ClearFilters();
                Assert.Equal(3, grid.VisualRowCount);
                Assert.Empty(grid.ColumnFilters);
            });
        }

        [Fact]
        public void FilterPanel_ShowFilterPanel_DefaultFalse()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                Assert.False(grid.ShowFilterPanel);
            });
        }
    }
}
