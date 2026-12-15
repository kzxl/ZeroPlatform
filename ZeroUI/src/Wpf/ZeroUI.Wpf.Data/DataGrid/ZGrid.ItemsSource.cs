using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using ZeroData.Core;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        private IEnumerable? _itemsSource;
        private IList? _itemsMirror;
        private INotifyCollectionChanged? _notifyingSource;
        private IBindingList? _bindingListSource;
        private bool _boundSortHooked;
        private bool _refreshPendingAfterSort;

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                nameof(ItemsSource),
                typeof(IEnumerable),
                typeof(ZGrid),
                new PropertyMetadata(null, OnItemsSourcePropertyChanged));

        /// <summary>
        /// Gets or sets the collection rendered by the grid. Sources implementing
        /// <see cref="INotifyCollectionChanged"/> or <see cref="IBindingList"/> keep rows, grouping,
        /// sorting, scroll offset and selection synchronized while the collection mutates.
        /// </summary>
        [Category("Data")]
        [Description("Collection bound to the grid. Live refresh requires INotifyCollectionChanged or IBindingList.")]
        public IEnumerable? ItemsSource
        {
            get => (IEnumerable?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public static readonly DependencyProperty AutoGenerateColumnsProperty =
            DependencyProperty.Register(
                nameof(AutoGenerateColumns),
                typeof(bool),
                typeof(ZGrid),
                new PropertyMetadata(true));

        /// <summary>
        /// Gets or sets a value indicating whether column definitions are derived from the bound
        /// source while the grid has no explicit columns.
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Derives column definitions from the bound source when no explicit column exists.")]
        public bool AutoGenerateColumns
        {
            get => (bool)GetValue(AutoGenerateColumnsProperty);
            set => SetValue(AutoGenerateColumnsProperty, value);
        }

        private static void OnItemsSourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((ZGrid)d).ApplyItemsSource(e.NewValue as IEnumerable);
        }

        private void ApplyItemsSource(IEnumerable? source)
        {
            DetachCollectionNotifications();
            _itemsSource = source;
            _itemsMirror = null;

            if (source == null)
            {
                DataSource = null;
                return;
            }

            object effective = source;
            if (!IsDirectlyConsumable(source))
            {
                _itemsMirror = MaterializeTypedList(source);
                effective = _itemsMirror;
            }

            SetDataSource(effective, AutoGenerateColumns);
            AttachCollectionNotifications(source);

            if (!_boundSortHooked)
            {
                _boundSortHooked = true;
                SortingCompleted += OnBoundSortCompleted;
            }
        }

        private void OnBoundSortCompleted(object? sender, TimeSpan elapsed)
        {
            if (!_refreshPendingAfterSort) return;
            _refreshPendingAfterSort = false;
            QueueRefresh();
        }

        /// <summary>
        /// Re-projects a lazily evaluated bound source into the list instance the grid already owns so
        /// sorting, grouping and selection keep their identity across a refresh.
        /// </summary>
        private void SyncItemsMirror()
        {
            if (_itemsMirror == null || _itemsSource == null) return;

            _itemsMirror.Clear();
            foreach (object item in _itemsSource)
            {
                _itemsMirror.Add(item);
            }
        }

        private static bool IsDirectlyConsumable(IEnumerable source)
        {
            if (source is IZeroVirtualSource || source is DataTable || source is DataView || source is DataFrame)
            {
                return true;
            }

            foreach (Type iface in source.GetType().GetInterfaces())
            {
                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IList<>))
                {
                    return true;
                }
            }

            return false;
        }

        private static IList MaterializeTypedList(IEnumerable source)
        {
            Type? elementType = null;
            foreach (Type iface in source.GetType().GetInterfaces())
            {
                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                {
                    elementType = iface.GetGenericArguments()[0];
                    break;
                }
            }

            if (elementType == null)
            {
                return source.Cast<object>().ToList();
            }

            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
            foreach (object item in source)
            {
                list.Add(item);
            }

            return list;
        }

        private void AttachCollectionNotifications(IEnumerable source)
        {
            if (source is INotifyCollectionChanged notifying)
            {
                notifying.CollectionChanged += OnBoundCollectionChanged;
                _notifyingSource = notifying;
                return;
            }

            if (source is IBindingList bindingList)
            {
                bindingList.ListChanged += OnBoundListChanged;
                _bindingListSource = bindingList;
            }
        }

        private void DetachCollectionNotifications()
        {
            if (_notifyingSource != null)
            {
                _notifyingSource.CollectionChanged -= OnBoundCollectionChanged;
                _notifyingSource = null;
            }

            if (_bindingListSource != null)
            {
                _bindingListSource.ListChanged -= OnBoundListChanged;
                _bindingListSource = null;
            }
        }

        private void OnBoundCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            QueueRefresh();
        }

        private void OnBoundListChanged(object? sender, ListChangedEventArgs e)
        {
            QueueRefresh();
        }

        private void QueueRefresh()
        {
            if (!Dispatcher.CheckAccess())
            {
                if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
                {
                    Dispatcher.BeginInvoke((Action)QueueRefresh);
                }
                return;
            }

            RefreshData();
        }

        /// <summary>
        /// Re-reads the row count from the active source, re-applies grouping and the current sort,
        /// clamps the viewport and drops selection entries that fell outside the new row range.
        /// </summary>
        public void RefreshData()
        {
            if (_dataSource == null)
            {
                _rowIndexMap.ActiveCount = 0;
                _groupedMap.ResetIdentity(0);
                InvalidateSummaries();
                InvalidateVisual();
                return;
            }

            int sortColumn = -1;
            SortDirection sortDirection = SortDirection.None;
            SyncItemsMirror();
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].SortOrder != SortDirection.None)
                {
                    sortColumn = i;
                    sortDirection = _columns[i].SortOrder;
                    break;
                }
            }

            int rowCount = _dataSource.TotalRowCount;
            _rowIndexMap.ResetIdentity(rowCount);
            if (_groupColumnIndices.Length > 0)
            {
                GroupBy(_groupColumnIndices);
            }
            else
            {
                _groupedMap.ResetIdentity(rowCount);
            }

            if (sortColumn >= 0)
            {
                if (_isSorting)
                {
                    // A sort captured the previous row count; re-run the refresh once it lands.
                    _refreshPendingAfterSort = true;
                    return;
                }

                _ = SortColumnAsync(sortColumn, sortDirection);
            }

            _scrollY = Math.Max(0, Math.Min(GetMaxScrollY(), _scrollY));
            PruneSelection();
            InvalidateSummaries();
            InvalidateVisual();
        }

        private void PruneSelection()
        {
            int total = VisualRowCount;
            if (_selectedVisualRow >= total)
            {
                _selectedVisualRow = -1;
            }

            _selectedVisualRows.RemoveWhere(index => index >= total);
            _deselectedVisualRows.RemoveWhere(index => index >= total);

            if (_selectedVisualRow < 0 && _selectedVisualRows.Count == 0)
            {
                _selectedBlock = CellRange.Empty;
            }
        }
    }
}
