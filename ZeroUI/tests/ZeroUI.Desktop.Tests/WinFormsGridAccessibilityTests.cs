using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsGridAccessibilityTests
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

        private static AccessibleObject? FindFirstChildWithRole(AccessibleObject parent, AccessibleRole role)
        {
            for (int i = 0; i < parent.GetChildCount(); i++)
            {
                AccessibleObject? child = parent.GetChild(i);
                if (child != null && child.Role == role) return child;
            }
            return null;
        }

        private static ZGrid CreateBoundGrid(int count)
        {
            var grid = new ZGrid { ItemsSource = BuildRows(count) };
            grid.Columns[0].HeaderText = "Id";
            return grid;
        }

        [Fact]
        public void Accessibility_Grid_ShouldExposeTableRoleAndDimensions()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateBoundGrid(5);
                var accessible = grid.AccessibilityObject;

                Assert.Equal(AccessibleRole.Table, accessible.Role);
                Assert.Equal("3 columns, 5 rows", accessible.Value);
            });
        }

        [Fact]
        public void Accessibility_Children_ShouldBeHeaderPlusVisualRows()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateBoundGrid(4);
                var accessible = grid.AccessibilityObject;

                Assert.Equal(5, accessible.GetChildCount());
                Assert.Equal(AccessibleRole.Column, accessible.GetChild(0)!.Role);
                Assert.Equal(AccessibleRole.Row, accessible.GetChild(1)!.Role);
                Assert.Null(accessible.GetChild(9));
            });
        }

        [Fact]
        public void Accessibility_Row_ShouldExposeCellsNamedByColumnHeader()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateBoundGrid(3);
                var row = grid.AccessibilityObject.GetChild(1)!;

                Assert.Equal("1", row.Name);
                Assert.Equal(3, row.GetChildCount());

                var cell = row.GetChild(0)!;
                Assert.Equal(AccessibleRole.Cell, cell.Role);
                Assert.Equal("Id: 1", cell.Name);
                Assert.Equal("1", cell.Value);
                Assert.Same(row, cell.Parent);
            });
        }

        [Fact]
        public void Accessibility_Row_ShouldBeHiddenFromCellEnumerationWhenGrouped()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateBoundGrid(6);
                grid.GroupBy(2);

                var groupRow = FindFirstChildWithRole(grid.AccessibilityObject, AccessibleRole.Outline);

                Assert.NotNull(groupRow);
                Assert.Equal(AccessibleRole.Outline, groupRow!.Role);
                Assert.Contains("items", groupRow.Name);
                Assert.Equal(0, groupRow.GetChildCount());
            });
        }

        [Fact]
        public void Accessibility_Selection_ShouldDriveGridSelection()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateBoundGrid(6);
                var row = grid.AccessibilityObject.GetChild(3)!;

                Assert.False((row.State & AccessibleStates.Selected) == AccessibleStates.Selected);
                row.Select(AccessibleSelection.TakeSelection);

                Assert.Equal(2, grid.SelectedVisualRow);
                Assert.True((grid.AccessibilityObject.GetChild(3)!.State & AccessibleStates.Selected) != 0);
            });
        }

        [Fact]
        public void Accessibility_EditableCell_ShouldWriteThroughToSource()
        {
            StaTestRunner.Run(() =>
            {
                var data = BuildRows(3);
                using var grid = new ZGrid { ItemsSource = data };
                var cell = grid.AccessibilityObject.GetChild(2)!.GetChild(0)!;

                cell.Value = "77";

                Assert.Equal("77", cell.Value);
                Assert.Equal(77, data[1].Id);
            });
        }

        [Fact]
        public void Accessibility_Tree_ShouldFollowLiveCollectionChanges()
        {
            StaTestRunner.Run(() =>
            {
                var data = new ObservableCollection<Row>(BuildRows(3));
                using var grid = new ZGrid { ItemsSource = data };
                Assert.Equal(4, grid.AccessibilityObject.GetChildCount());

                data.Add(new Row { Id = 4, Label = "R4", Amount = 30.0 });
                Assert.Equal(5, grid.AccessibilityObject.GetChildCount());
                Assert.Equal("3 columns, 4 rows", grid.AccessibilityObject.Value);
            });
        }

        [Fact]
        public void Accessibility_CardView_ShouldDegradeToListWithoutColumnHeader()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateBoundGrid(3);
                grid.ViewType = GridViewType.CardView;
                var accessible = grid.AccessibilityObject;

                Assert.Equal(AccessibleRole.List, accessible.Role);
                Assert.Equal(3, accessible.GetChildCount());
                Assert.Equal(AccessibleRole.Row, accessible.GetChild(0)!.Role);
                Assert.Equal(0, accessible.GetChild(0)!.GetChildCount());
            });
        }

        [Fact]
        public void Accessibility_ColumnMetadata_ShouldOverrideHeaderTextAndAddDescription()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateBoundGrid(3);
                grid.Columns[0].AccessibleName = "Identifier";
                grid.Columns[0].AccessibleDescription = "Primary key of the record";

                var accessible = grid.AccessibilityObject;
                var headerStrip = FindFirstChildWithRole(accessible, AccessibleRole.Column);
                Assert.NotNull(headerStrip);

                var columnHeader = FindFirstChildWithRole(headerStrip!, AccessibleRole.ColumnHeader);
                Assert.NotNull(columnHeader);
                Assert.Equal("Identifier", columnHeader!.Name);
                Assert.Equal("Primary key of the record", columnHeader.Description);

                var row = FindFirstChildWithRole(accessible, AccessibleRole.Row);
                Assert.NotNull(row);
                var cell = row!.GetChild(0);
                Assert.NotNull(cell);
                Assert.Equal("Identifier: 1", cell!.Name);
                Assert.Equal("Primary key of the record", cell.Description);
            });
        }

        [Fact]
        public void Accessibility_GroupRowName_ShouldUseColumnAccessibleName()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = CreateBoundGrid(4);
                grid.Columns[1].AccessibleName = "Description";
                grid.GroupBy(1);

                var accessible = grid.AccessibilityObject;
                var groupRow = FindFirstChildWithRole(accessible, AccessibleRole.Outline);

                Assert.NotNull(groupRow);
                Assert.StartsWith("Description:", groupRow!.Name);
            });
        }

        [Fact]
        public void Accessibility_Disabled_ShouldFallBackToDefaultControlObject()
        {
            StaTestRunner.Run(() =>
            {
                ZGrid.AccessibilityEnabled = false;
                try
                {
                    using var grid = CreateBoundGrid(2);
                    Assert.NotEqual(AccessibleRole.Table, grid.AccessibilityObject.Role);
                }
                finally
                {
                    ZGrid.AccessibilityEnabled = true;
                }

                using var enabled = CreateBoundGrid(2);
                Assert.Equal(AccessibleRole.Table, enabled.AccessibilityObject.Role);
            });
        }
    }
}
