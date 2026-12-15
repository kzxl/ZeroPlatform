using System;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridUnboundTests
    {
        private sealed class TinySource : IZeroVirtualSource
        {
            public int TotalRowCount => 2;
            public int TotalColumnCount => 2;
            public void GetCellValue(int rowIndex, int columnIndex, ref CellValueBuffer buffer)
            {
                buffer.Reset();
                buffer.Text = (columnIndex == 0 ? "A" + rowIndex : "B" + rowIndex).AsSpan();
            }
        }

        [Fact]
        public void UnboundExpression_ResolvesFieldPlaceholders()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("First", "First") { FieldName = "First" });
                grid.Columns.Add(new ZeroColumn("Second", "Second") { FieldName = "Second" });
                grid.Columns.Add(new ZeroColumn("Full", "Full")
                {
                    FieldName = "Full",
                    IsUnbound = true,
                    UnboundExpression = "{First}-{Second}"
                });
                grid.DataSource = new TinySource();

                Assert.Equal("A0-B0", grid.GetModelCellDisplayText(0, 2));
            });
        }

        [Fact]
        public void CustomUnboundColumnData_SuppliesValue()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("First", "First") { FieldName = "First" });
                grid.Columns.Add(new ZeroColumn("Calc", "Calc") { FieldName = "Calc", IsUnbound = true });
                grid.DataSource = new TinySource();
                grid.CustomUnboundColumnData += (_, e) =>
                {
                    if (e.IsGet && e.Column.IsUnbound)
                        e.Value = "X" + e.ModelRowIndex;
                };

                Assert.Equal("X1", grid.GetModelCellDisplayText(1, 1));
            });
        }
    }
}
