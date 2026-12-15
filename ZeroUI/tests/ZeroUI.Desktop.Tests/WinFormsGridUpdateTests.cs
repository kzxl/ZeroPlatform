using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Linq;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridUpdateTests
    {
        private class Row
        {
            public int Id { get; set; }
            public string Group { get; set; } = string.Empty;
        }

        private static List<Row> BuildRows(int count)
        {
            return Enumerable.Range(1, count)
                .Select(i => new Row { Id = i, Group = "G" + (i % 3) })
                .ToList();
        }

        [Fact]
        public void BeginUpdate_ShouldDeferStructureRefreshUntilEndUpdate()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(3));
                using var grid = new ZGrid { ItemsSource = data };
                Assert.Equal(3, grid.VisualRowCount);

                grid.BeginUpdate();
                Assert.True(grid.IsUpdating);

                for (int i = 0; i < 5; i++)
                {
                    data.Add(new Row { Id = 100 + i, Group = "G" + (i % 3) });
                }

                Assert.Equal(3, grid.VisualRowCount);

                grid.EndUpdate();
                Assert.False(grid.IsUpdating);
                Assert.Equal(8, grid.VisualRowCount);
            });
        }

        [Fact]
        public void BeginUpdate_Nested_ShouldOnlyFlushOnOutermostEnd()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(2));
                using var grid = new ZGrid { ItemsSource = data };

                grid.BeginUpdate();
                grid.BeginUpdate();
                data.Add(new Row { Id = 3, Group = "G0" });

                grid.EndUpdate();
                Assert.True(grid.IsUpdating);
                Assert.Equal(2, grid.VisualRowCount);

                grid.EndUpdate();
                Assert.False(grid.IsUpdating);
                Assert.Equal(3, grid.VisualRowCount);
            });
        }

        [Fact]
        public void EndUpdate_Unbalanced_ShouldClampAndKeepWorking()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(1));
                using var grid = new ZGrid { ItemsSource = data };

                grid.EndUpdate();
                grid.EndUpdate();
                Assert.False(grid.IsUpdating);

                data.Add(new Row { Id = 2, Group = "G1" });
                Assert.Equal(2, grid.VisualRowCount);
            });
        }

        [Fact]
        public void BeginUpdate_WithGrouping_ShouldRebuildGroupsOnceAtFlush()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(6));
                using var grid = new ZGrid { ItemsSource = data };
                grid.GroupBy(1);
                int groupedCount = grid.VisualRowCount;
                Assert.True(groupedCount > 6);

                grid.BeginUpdate();
                data.Add(new Row { Id = 99, Group = "GNEW" });
                data.Add(new Row { Id = 100, Group = "GNEW" });
                Assert.Equal(groupedCount, grid.VisualRowCount);
                grid.EndUpdate();

                Assert.Equal(groupedCount + 3, grid.VisualRowCount);
            });
        }

        [Fact]
        public void BeginUpdate_CellInvalidation_ShouldNotThrowAndKeepGeometry()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(20));
                using var grid = new ZGrid { ItemsSource = data, Size = new Size(600, 400) };
                var forceHandle = grid.Handle;
                Assert.True(grid.IsHandleCreated);
                Assert.NotEqual(IntPtr.Zero, forceHandle);
                Assert.True(grid.ClientSize.Height > 100);

                grid.BeginUpdate();
                for (int row = 0; row < grid.VisualRowCount; row++)
                {
                    grid.InvalidateCell(row, 0);
                    grid.InvalidateRow(row);
                }
                grid.InvalidateSummaries();
                data.Add(new Row { Id = 21, Group = "G0" });
                grid.EndUpdate();

                Assert.False(grid.IsUpdating);
                Assert.Equal(21, grid.VisualRowCount);
            });
        }
    }
}
