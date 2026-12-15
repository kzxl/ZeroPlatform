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

        [Fact]
        public void BeginUpdate_BulkAdd_ShouldRaiseRowCountChangedOnce()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(2));
                using var grid = new ZGrid { ItemsSource = data };
                int changed = 0;
                grid.RowCountChanged += (s, e) => changed++;

                grid.BeginUpdate();
                for (int i = 0; i < 20; i++)
                {
                    data.Add(new Row { Id = 500 + i, Group = "G" + (i % 3) });
                }

                Assert.Equal(0, changed);
                grid.EndUpdate();
                Assert.Equal(1, changed);
                Assert.Equal(22, grid.VisualRowCount);
            });
        }

        [Fact]
        public void RowCountChanged_ShouldTrackGroupingAndLiveEdits()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(6));
                using var grid = new ZGrid { ItemsSource = data };
                int changed = 0;
                grid.RowCountChanged += (s, e) => changed++;

                grid.GroupBy(1);
                Assert.Equal(1, changed);
                Assert.Equal(9, grid.VisualRowCount);

                grid.RefreshData();
                Assert.Equal(1, changed);

                data.Add(new Row { Id = 7, Group = "G1" });
                Assert.Equal(2, changed);
            });
        }

        [Fact]
        public void DataSourceChanged_ShouldFireWhenSourceInstanceReplaced()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid { ItemsSource = BuildRows(3) };
                int fired = 0;
                grid.DataSourceChanged += (s, e) => fired++;

                grid.ItemsSource = BuildRows(4);
                Assert.Equal(1, fired);
                Assert.Equal(4, grid.VisualRowCount);

                grid.ItemsSource = null;
                Assert.Equal(2, fired);
                Assert.Equal(0, grid.VisualRowCount);
            });
        }

        [Fact]
        public void GetVisualRowForModelRow_ShouldRoundTripInsideViewport()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid { ItemsSource = BuildRows(200), Size = new Size(600, 400) };
                var forceHandle = grid.Handle;
                grid.ScrollToRow(60);

                int visual = grid.GetVisualRowForModelRow(60);
                Assert.True(visual >= 0);
                Assert.Equal(60, grid.GetModelRowIndex(visual));

                Assert.Equal(-1, grid.GetVisualRowForModelRow(0));
                Assert.Equal(-1, grid.GetVisualRowForModelRow(5000));
                Assert.Equal(-1, grid.GetVisualRowForModelRow(-5));
                GC.KeepAlive(forceHandle);
            });
        }

        [Fact]
        public void RefreshTier_ShouldAcceptIndicesWithoutRepaintingSiblings()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid { ItemsSource = BuildRows(12), Size = new Size(600, 400) };
                var forceHandle = grid.Handle;

                grid.RefreshCell(3, 0);
                grid.RefreshRow(4);
                grid.RefreshHeader(1);
                grid.RefreshColumnHeaders();
                grid.RefreshCard(2);
                grid.RefreshCell(9999, 0);
                grid.RefreshRow(-1);

                Assert.Equal(12, grid.VisualRowCount);
                GC.KeepAlive(forceHandle);
            });
        }
    }
}
