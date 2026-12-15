using System.Collections.Generic;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridAdvBandedTests
    {
        private sealed class SampleRow
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Notes { get; set; } = string.Empty;
        }

        [Fact]
        public void BandRowCount_Multiplies_GetRecordHeight()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new GridControl();
                grid.RowHeight = 26;
                Assert.Equal(1, grid.BandRowCount);
                Assert.Equal(26, grid.GetRecordHeight());

                grid.BandRowCount = 3;
                Assert.Equal(3, grid.BandRowCount);
                Assert.Equal(78, grid.GetRecordHeight());

                grid.BandRowCount = 0; // clamped to 1
                Assert.Equal(1, grid.BandRowCount);
                Assert.Equal(26, grid.GetRecordHeight());
            });
        }

        [Fact]
        public void GetBandRowAt_MapsYWithinRecord()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new GridControl();
                grid.RowHeight = 20;
                grid.BandRowCount = 3;

                Assert.Equal(0, grid.GetBandRowAt(0));
                Assert.Equal(0, grid.GetBandRowAt(19));
                Assert.Equal(1, grid.GetBandRowAt(20));
                Assert.Equal(1, grid.GetBandRowAt(39));
                Assert.Equal(2, grid.GetBandRowAt(40));
                Assert.Equal(2, grid.GetBandRowAt(59));
                Assert.Equal(2, grid.GetBandRowAt(999));
                Assert.Equal(0, grid.GetBandRowAt(-5));
            });
        }

        [Fact]
        public void GetBandCellVerticalBounds_HonorsBandRowAndSpan()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new GridControl();
                grid.RowHeight = 24;
                grid.BandRowCount = 3;

                var col = new ZeroColumn("Notes", "Notes", 120) { BandRow = 1, BandRowSpan = 2 };
                grid.GetBandCellVerticalBounds(col, out int yOffset, out int height);
                Assert.Equal(24, yOffset);
                Assert.Equal(48, height);

                Assert.True(grid.ColumnOccupiesBandRow(col, 1));
                Assert.True(grid.ColumnOccupiesBandRow(col, 2));
                Assert.False(grid.ColumnOccupiesBandRow(col, 0));
            });
        }

        [Fact]
        public void GetRowY_And_ContentHeight_UseRecordHeight()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new GridControl();
                grid.RowHeight = 26;
                grid.BandRowCount = 2;
                grid.Columns.Add(new ZeroColumn("Code", "Code", 80));
                grid.Columns.Add(new ZeroColumn("Name", "Name", 120) { BandRow = 1 });

                var data = new List<SampleRow>
                {
                    new SampleRow { Code = "A1", Name = "Alpha" },
                    new SampleRow { Code = "B2", Name = "Beta" },
                    new SampleRow { Code = "C3", Name = "Gamma" }
                };
                grid.DataSource = new ZeroListSource<SampleRow>(data, grid.Columns);

                Assert.Equal(3, grid.VisualRowCount);
                Assert.Equal(0, grid.GetRowY(0));
                Assert.Equal(52, grid.GetRowY(1));
                Assert.Equal(104, grid.GetRowY(2));
                Assert.Equal(156, grid.CalculateTotalContentHeight());
            });
        }
    }
}
