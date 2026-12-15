using System.Collections.Generic;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridRowPreviewTests
    {
        private sealed class Row
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Summary { get; set; } = string.Empty;
        }

        [Fact]
        public void RowPreview_DisabledByDefault()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                Assert.Null(grid.PreviewFieldName);
                Assert.Equal(36, grid.PreviewRowExtraHeight);
                Assert.False(grid.IsRowPreviewEnabled);
            });
        }

        [Fact]
        public void PreviewFieldName_EnablesPreview()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.PreviewFieldName = "Summary";
                Assert.True(grid.IsRowPreviewEnabled);

                grid.PreviewFieldName = null;
                Assert.False(grid.IsRowPreviewEnabled);
            });
        }

        [Fact]
        public void GetRowPreviewText_UsesFieldNameAndPreviewRowContentEvent()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Id", "ID", 40));
                grid.Columns.Add(new ZeroColumn("Name", "Name", 80));
                grid.Columns.Add(new ZeroColumn("Summary", "Summary", 120));

                var data = new List<Row>
                {
                    new Row { Id = 1, Name = "A", Summary = "from-field" }
                };
                grid.DataSource = new ZeroListSource<Row>(data, grid.Columns);
                grid.SelectedVisualRow = 0;
                grid.PreviewFieldName = "Summary";

                Assert.Equal("from-field", grid.GetRowPreviewText(0));

                grid.PreviewRowContent += (_, e) => e.PreviewText = "override:" + e.PreviewText;
                Assert.True(grid.IsRowPreviewEnabled);
                Assert.Equal("override:from-field", grid.GetRowPreviewText(0));
            });
        }

        [Fact]
        public void PreviewRowExtraHeight_ClampsNegativeToZero()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.PreviewRowExtraHeight = -10;
                Assert.Equal(0, grid.PreviewRowExtraHeight);
                grid.PreviewFieldName = "Summary";
                Assert.False(grid.IsRowPreviewEnabled);
            });
        }
    }
}
