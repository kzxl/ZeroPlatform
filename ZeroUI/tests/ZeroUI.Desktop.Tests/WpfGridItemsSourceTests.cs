using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Windows.Threading;
using Xunit;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WpfGridItemsSourceTests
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
                .Select(i => new Row { Id = i, Label = "R" + i, Amount = i * 1.5 })
                .ToList();
        }

        private static void PumpDispatcher()
        {
            Dispatcher.CurrentDispatcher.Invoke(new Action(() => { }), DispatcherPriority.SystemIdle);
        }

        [Fact]
        public void ItemsSource_List_ShouldGenerateColumnsAndRows()
        {
            StaTestRunner.Run(() =>
            {
                var grid = new ZGrid { ItemsSource = BuildRows(7) };

                Assert.Equal(3, grid.Columns.Count);
                Assert.Equal(7, grid.VisualRowCount);
                Assert.NotNull(grid.DataSource);
            });
        }

        [Fact]
        public void ItemsSource_ObservableCollection_ShouldTrackAddAndRemove()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(3));
                var grid = new ZGrid { ItemsSource = data };
                Assert.Equal(3, grid.VisualRowCount);

                data.Add(new Row { Id = 4, Label = "R4", Amount = 6.0 });
                Assert.Equal(4, grid.VisualRowCount);

                data.RemoveAt(0);
                Assert.Equal(3, grid.VisualRowCount);

                data.Clear();
                Assert.Equal(0, grid.VisualRowCount);
            });
        }

        [Fact]
        public void ItemsSource_BindingList_ShouldTrackListChanges()
        {
            StaTestRunner.Run(() =>
            {
                var data = new BindingList<Row>(BuildRows(2));
                var grid = new ZGrid { ItemsSource = data };
                Assert.Equal(2, grid.VisualRowCount);

                data.AddNew();
                Assert.Equal(3, grid.VisualRowCount);
            });
        }

        [Fact]
        public void ItemsSource_LazyProjection_ShouldReevaluateOnRefreshData()
        {
            StaTestRunner.Run(() =>
            {
                var backing = BuildRows(5);
                var grid = new ZGrid { ItemsSource = backing.Where(r => r.Amount < 10.0) };
                Assert.Equal(5, grid.VisualRowCount);

                backing.Add(new Row { Id = 6, Label = "R6", Amount = 9.0 });
                Assert.Equal(5, grid.VisualRowCount);

                grid.RefreshData();
                Assert.Equal(6, grid.VisualRowCount);
            });
        }

        [Fact]
        public void ItemsSource_AutoGenerateColumnsDisabled_ShouldKeepExplicitColumns()
        {
            StaTestRunner.Run(() =>
            {
                var grid = new ZGrid { AutoGenerateColumns = false };
                grid.Columns.Add(new ZeroColumn("Id", "ID", 60, CellAlignment.Right));
                grid.ItemsSource = BuildRows(4);

                Assert.Single(grid.Columns);
                Assert.Equal("ID", grid.Columns[0].HeaderText);
                Assert.Equal(4, grid.VisualRowCount);
            });
        }

        [Fact]
        public void ItemsSource_Null_ShouldClearSourceAndRows()
        {
            StaTestRunner.Run(() =>
            {
                var grid = new ZGrid { ItemsSource = BuildRows(6) };
                Assert.Equal(6, grid.VisualRowCount);

                grid.ItemsSource = null;
                Assert.Null(grid.DataSource);
                Assert.Equal(0, grid.VisualRowCount);
            });
        }

        [Fact]
        public void ItemsSource_Replaced_ShouldStopObservingPreviousCollection()
        {
            StaTestRunner.Run(() =>
            {
                var first = new ObservableCollection<Row>(BuildRows(2));
                var second = new ObservableCollection<Row>(BuildRows(5));
                var grid = new ZGrid { ItemsSource = first };

                grid.ItemsSource = second;
                first.Add(new Row { Id = 99, Label = "detached" });

                Assert.Equal(5, grid.VisualRowCount);
                Assert.Same(second, grid.ItemsSource);
            });
        }

        [Fact]
        public void ItemsSource_Selection_ShouldPruneRowsRemovedFromSource()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(3));
                var grid = new ZGrid { ItemsSource = data };
                grid.SelectedIndex = 2;
                Assert.Equal(2, grid.SelectedIndex);

                data.RemoveAt(2);
                Assert.Equal(-1, grid.SelectedIndex);
            });
        }

        [Fact]
        public void ItemsSource_Refresh_ShouldPreserveActiveSortAndRegrowViewport()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(new[]
                {
                    new Row { Id = 3, Label = "R3", Amount = 30.0 },
                    new Row { Id = 1, Label = "R1", Amount = 10.0 },
                    new Row { Id = 2, Label = "R2", Amount = 20.0 }
                });
                var grid = new ZGrid { ItemsSource = data };

                grid.SortByColumnAsync(0).GetAwaiter().GetResult();
                PumpDispatcher();
                Assert.Equal(SortDirection.Ascending, grid.Columns[0].SortOrder);
                Assert.Equal(1, grid.GetModelRowIndex(0));

                using var sortedAgain = new ManualResetEventSlim(false);
                grid.SortingCompleted += (s, e) => sortedAgain.Set();

                data.Add(new Row { Id = 0, Label = "R0", Amount = 5.0 });
                Assert.True(sortedAgain.Wait(5000));

                Assert.Equal(4, grid.VisualRowCount);
                Assert.Equal(SortDirection.Ascending, grid.Columns[0].SortOrder);
                Assert.Equal(3, grid.GetModelRowIndex(0));
            });
        }

        [Fact]
        public void SetDataSource_List_ShouldStillBindAfterItemsSourceExists()
        {
            StaTestRunner.Run(() =>
            {
                var grid = new ZGrid { ItemsSource = BuildRows(3) };
                grid.SetDataSource(BuildRows(9));

                Assert.Equal(9, grid.VisualRowCount);
            });
        }
    }
}
