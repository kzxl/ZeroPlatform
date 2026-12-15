using System.Drawing;
using Xunit;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridNewItemRowTests
    {
        [Fact]
        public void ShowNewItemRow_DefaultOff_BandHeightZero()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                Assert.False(grid.ShowNewItemRow);
                Assert.Equal(0, grid.NewItemRowBandHeight);
                Assert.Equal(ZGridNewItemRowPosition.Bottom, grid.NewItemRowPosition);
            });
        }

        [Fact]
        public void ShowNewItemRow_ReservesBandAndReportsBounds()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Size = new Size(400, 300);
                grid.ShowNewItemRow = true;

                Assert.True(grid.ShowNewItemRow);
                Assert.Equal(grid.RowHeight, grid.NewItemRowBandHeight);

                Rectangle bounds = grid.GetNewItemRowBounds(400, 300, topOffset: 28, footerH: 0);
                Assert.False(bounds.IsEmpty);
                Assert.Equal(grid.RowHeight, bounds.Height);
                Assert.Equal(300 - grid.RowHeight, bounds.Y);

                grid.NewItemRowPosition = ZGridNewItemRowPosition.Top;
                bounds = grid.GetNewItemRowBounds(400, 300, topOffset: 28, footerH: 0);
                Assert.Equal(28, bounds.Y);
            });
        }

        [Fact]
        public void ActivateNewItemRow_RaisesAddingThenCommitted()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.ShowNewItemRow = true;

                int adding = 0;
                int committed = 0;
                grid.NewItemRowAdding += (_, e) =>
                {
                    adding++;
                    e.NewItem = "draft";
                };
                grid.NewItemRowCommitted += (_, e) =>
                {
                    committed++;
                    Assert.Equal("draft", e.NewItem);
                };

                grid.ActivateNewItemRow();
                Assert.Equal(1, adding);
                Assert.Equal(1, committed);
            });
        }

        [Fact]
        public void ActivateNewItemRow_CancelOnAdding_SkipsCommitted()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.ShowNewItemRow = true;

                int committed = 0;
                grid.NewItemRowAdding += (_, e) => e.Cancel = true;
                grid.NewItemRowCommitted += (_, _) => committed++;

                grid.ActivateNewItemRow();
                Assert.Equal(0, committed);
            });
        }
    }
}
