using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridCustomDrawTests
    {
        private class Row
        {
            public int Id { get; set; }
            public string Label { get; set; } = string.Empty;
            public double Amount { get; set; }
        }

        private static List<Row> BuildRows(int count)
        {
            return Enumerable.Range(1, count)
                .Select(i => new Row { Id = i, Label = "R" + i, Amount = (i % 3) * 10.0 })
                .ToList();
        }

        private static ZGrid CreateGrid(int count)
        {
            var grid = new ZGrid { ItemsSource = BuildRows(count), Size = new Size(420, 220) };
            var forceHandle = grid.Handle;
            GC.KeepAlive(forceHandle);
            return grid;
        }

        private static Bitmap Render(ZGrid grid)
        {
            var bitmap = new Bitmap(grid.Width, grid.Height);
            grid.DrawToBitmap(bitmap, new Rectangle(0, 0, grid.Width, grid.Height));
            return bitmap;
        }

        private static int CountPixels(Bitmap bitmap, Rectangle area, Color expected)
        {
            int left = Math.Max(0, area.Left);
            int top = Math.Max(0, area.Top);
            int right = Math.Min(bitmap.Width, area.Right);
            int bottom = Math.Min(bitmap.Height, area.Bottom);
            int hits = 0;

            for (int y = top; y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    if (pixel.R == expected.R && pixel.G == expected.G && pixel.B == expected.B) hits++;
                }
            }

            return hits;
        }

        private static int CountColor(Bitmap bitmap, Color expected)
        {
            return CountPixels(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height), expected);
        }

        [Fact]
        public void RowStyle_ShouldColorTheRowItTargets()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(6);

                var lime = Color.FromArgb(0, 255, 0);
                using (Bitmap plain = Render(grid))
                {
                    Assert.Equal(0, CountColor(plain, lime));
                }

                grid.RowStyle += (s, e) =>
                {
                    if (e.RowHandle == 1) e.BackColor = lime;
                };

                using (Bitmap styled = Render(grid))
                {
                    Assert.True(CountColor(styled, lime) > 0, "row 1 background was not painted with the style color");
                }
            });
        }

        [Fact]
        public void RowStyle_ShouldReportRowScopeAndSelection()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(4);
                grid.SelectedVisualRow = 1;
                var scopes = new List<int>();
                var selections = new List<bool>();

                grid.RowStyle += (s, e) =>
                {
                    scopes.Add(e.ColumnIndex);
                    selections.Add(e.IsSelected);
                };

                using var bitmap = Render(grid);

                Assert.NotEmpty(scopes);
                Assert.All(scopes, column => Assert.Equal(-1, column));
                Assert.Contains(true, selections);
                Assert.Contains(false, selections);
            });
        }

        [Fact]
        public void CellStyle_ShouldOverrideSingleCellBackground()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(5);
                var yellow = Color.FromArgb(255, 255, 0);

                grid.RowStyle += (s, e) => e.BackColor = Color.Magenta;
                grid.CellStyle += (s, e) =>
                {
                    if (e.RowHandle == 0 && e.ColumnIndex == 0) e.BackColor = yellow;
                };

                using var bitmap = Render(grid);

                Assert.True(CountColor(bitmap, yellow) > 0, "the cell override never reached the canvas");
                Assert.True(CountColor(bitmap, Color.Magenta) > 0, "the row style stopped applying");
            });
        }

        [Fact]
        public void CustomDrawCell_ShouldReportCellIdentityAndBounds()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(8);
                var seen = new List<(int Row, int Column, string? Text, Rectangle Bounds)>();

                grid.CustomDrawCell += (s, e) => seen.Add((e.RowHandle, e.ColumnIndex, e.Text, e.Bounds));

                using var bitmap = Render(grid);

                Assert.NotEmpty(seen);
                Assert.All(seen, entry => Assert.True(entry.Bounds.Height > 0 && entry.Bounds.Width > 0));

                var idCells = seen.Where(entry => entry.Column == 0).ToList();
                Assert.NotEmpty(idCells);
                Assert.Contains(idCells, entry => entry.Text == "1");
                Assert.Contains(idCells, entry => entry.Text == "2");
            });
        }

        [Fact]
        public void CustomDrawCell_Handled_ShouldSuppressDefaultCellContent()
        {
            StaTestRunner.Run(() =>
            {
                var yellow = Color.FromArgb(255, 255, 0);

                using (var grid = CreateGrid(5))
                {
                    Rectangle firstCell = Rectangle.Empty;
                    grid.CellStyle += (s, e) =>
                    {
                        if (e.RowHandle == 0 && e.ColumnIndex == 0) e.BackColor = yellow;
                    };
                    grid.CustomDrawCell += (s, e) =>
                    {
                        if (e.RowHandle == 0 && e.ColumnIndex == 0) firstCell = e.Bounds;
                    };

                    using (Bitmap rendered = Render(grid))
                    {
                        Assert.False(firstCell.IsEmpty);
                        Assert.True(CountPixels(rendered, firstCell, yellow) > 0);
                    }

                    grid.CustomDrawCell += (s, e) =>
                    {
                        if (e.RowHandle == 0 && e.ColumnIndex == 0) e.Handled = true;
                    };

                    using (Bitmap owned = Render(grid))
                    {
                        Assert.Equal(0, CountPixels(owned, firstCell, yellow));
                    }
                }
            });
        }

        [Fact]
        public void CustomDrawCell_ShouldPaintThroughTheTarget()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(5);
                var blue = Color.FromArgb(0, 0, 255);
                Rectangle painted = Rectangle.Empty;

                grid.CustomDrawCell += (s, e) =>
                {
                    if (e.RowHandle != 0 || e.ColumnIndex != 0) return;
                    e.Target.FillRectangle(e.Bounds, blue);
                    e.Target.DrawText("owned", e.Bounds, Color.White, CellAlignment.Left);
                    painted = e.Bounds;
                    e.Handled = true;
                };

                using var bitmap = Render(grid);

                Assert.False(painted.IsEmpty);
                Assert.True(CountPixels(bitmap, painted, blue) > 0, "the draw target wrote nothing to the grid canvas");
            });
        }

        [Fact]
        public void CustomDrawColumnHeader_ShouldReportHeaderText()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(4);
                grid.Columns[0].HeaderText = "Identifier";
                var headers = new List<(string? Text, int Column, Rectangle Bounds)>();

                grid.CustomDrawColumnHeader += (s, e) =>
                {
                    Assert.Equal(ZGridDrawRegion.ColumnHeader, e.Region);
                    headers.Add((e.Text, e.ColumnIndex, e.Bounds));
                };

                using var bitmap = Render(grid);

                Assert.Contains(headers, entry => entry.Text != null && entry.Text!.StartsWith("Identifier"));
                Assert.All(headers, entry => Assert.True(entry.Bounds.Height > 0));
            });
        }

        [Fact]
        public void CustomDrawGroupRow_ShouldReportGroupSummary()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(6);
                grid.GroupBy(2);
                var groups = new List<string?>();

                grid.CustomDrawGroupRow += (s, e) =>
                {
                    Assert.Equal(ZGridDrawRegion.GroupRow, e.Region);
                    Assert.Equal(-1, e.ModelRowIndex);
                    groups.Add(e.Text);
                };

                using var bitmap = Render(grid);

                Assert.NotEmpty(groups);
                Assert.All(groups, text => Assert.Contains("items", text ?? string.Empty));
            });
        }

        [Fact]
        public void CustomDrawFooterCell_ShouldReportSummaryText()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(6);
                grid.ShowFooter = true;
                grid.Columns[2].Summary = SummaryType.Sum;
                var footers = new List<string?>();

                grid.CustomDrawFooterCell += (s, e) =>
                {
                    Assert.Equal(ZGridDrawRegion.FooterCell, e.Region);
                    footers.Add(e.Text);
                };

                using var bitmap = Render(grid);

                Assert.NotEmpty(footers);
                Assert.Contains(footers, text => !string.IsNullOrEmpty(text));
            });
        }

        [Fact]
        public void CustomDrawEmptySpace_ShouldReportAreaWithoutRows()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(2);
                var regions = new List<(Rectangle Bounds, string? Text)>();

                grid.CustomDrawEmptySpace += (s, e) => regions.Add((e.Bounds, e.Text));

                using (Bitmap rendered = Render(grid))
                {
                    Assert.NotEmpty(regions);
                    Assert.All(regions, entry => Assert.True(entry.Bounds.Width > 0 && entry.Bounds.Height > 0));
                }

                using var empty = CreateGrid(0);
                var emptyRegion = new List<Rectangle>();
                empty.CustomDrawEmptySpace += (s, e) => emptyRegion.Add(e.Bounds);

                using var emptyBitmap = Render(empty);

                Assert.Single(emptyRegion);
                Assert.True(emptyRegion[0].Height > 0);
            });
        }

        [Fact]
        public void CustomDrawCard_ShouldFireInCardView()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(4);
                grid.ViewType = GridViewType.CardView;
                var cards = new List<(int Row, int ModelRow, Rectangle Bounds)>();
                Color lime = Color.FromArgb(0, 255, 0);

                grid.RowStyle += (s, e) => e.BackColor = lime;
                grid.CustomDrawCard += (s, e) =>
                {
                    Assert.Equal(ZGridDrawRegion.Card, e.Region);
                    cards.Add((e.RowHandle, e.ModelRowIndex, e.Bounds));
                };

                using var bitmap = Render(grid);

                Assert.NotEmpty(cards);
                Assert.All(cards, entry => Assert.True(entry.Bounds.Width > 0 && entry.Bounds.Height > 0));
                Assert.Contains(cards, entry => entry.ModelRow >= 0);
            });
        }

        [Fact]
        public void IsOwnerDrawActive_ShouldTrackHandlerSubscription()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(3);
                Assert.False(grid.IsOwnerDrawActive);

                EventHandler<ZGridCustomDrawEventArgs> handler = (s, e) => { };
                grid.CustomDrawCell += handler;
                Assert.True(grid.IsOwnerDrawActive);

                grid.CustomDrawCell -= handler;
                Assert.False(grid.IsOwnerDrawActive);

                EventHandler<ZGridStyleEventArgs> style = (s, e) => { };
                grid.RowStyle += style;
                Assert.True(grid.IsOwnerDrawActive);
            });
        }

        [Fact]
        public void CustomDraw_ShouldNotObserveStaleTargetAfterPaint()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateGrid(3);
                IZGridDrawTarget? captured = null;
                grid.CustomDrawCell += (s, e) => captured = e.Target;

                using var bitmap = Render(grid);
                Assert.NotNull(captured);

                var blue = Color.FromArgb(0, 0, 255);
                int before = CountColor(bitmap, blue);
                captured!.FillRectangle(new Rectangle(0, 0, grid.Width, grid.Height), blue);

                using var after = Render(grid);
                Assert.Equal(before, CountColor(after, blue));
            });
        }
    }
}
