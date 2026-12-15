using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Xunit;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridItemsSourceTests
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

        [Fact]
        public void ItemsSource_List_ShouldGenerateColumnsAndRows()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid { ItemsSource = BuildRows(7) };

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
                using var grid = new ZGrid { ItemsSource = data };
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
                using var grid = new ZGrid { ItemsSource = data };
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
                using var grid = new ZGrid { ItemsSource = backing.Where(r => r.Amount < 10.0) };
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
                using var grid = new ZGrid { AutoGenerateColumns = false };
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
                using var grid = new ZGrid { ItemsSource = BuildRows(6) };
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
                using var grid = new ZGrid { ItemsSource = first };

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
                using var grid = new ZGrid { ItemsSource = data };
                grid.SelectedVisualRow = 2;
                Assert.Equal(2, grid.SelectedVisualRow);

                data.RemoveAt(2);
                Assert.Equal(-1, grid.SelectedVisualRow);
            });
        }

        [Fact]
        public void ItemsSource_Grouping_ShouldRebuildGroupRowsAfterInsert()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(6));
                using var grid = new ZGrid { ItemsSource = data };
                grid.GroupBy(2);
                int grouped = grid.VisualRowCount;
                Assert.True(grouped > 6);

                data.Add(new Row { Id = 7, Label = "R7", Amount = 10.5 });
                Assert.Equal(grouped + 2, grid.VisualRowCount);
            });
        }
    }
}
