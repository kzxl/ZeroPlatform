using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using ZeroUI.Core.DataGrid;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Thread-safe row-range coalesce helper for async virtual chunk invalidation.
    /// Rapid <see cref="AsyncVirtualGridSource{T}.ChunkLoaded"/> events merge into one pending range
    /// until <see cref="TryTake"/> drains it (typically from a coalesced UI invalidate).
    /// </summary>
    public sealed class AsyncVirtualInvalidateCoalescer
    {
        private readonly object _gate = new object();
        private int _startRow = int.MaxValue;
        private int _endExclusive = -1;

        /// <summary>True when at least one row range is waiting to be flushed.</summary>
        public bool HasPending
        {
            get
            {
                lock (_gate)
                    return _endExclusive >= _startRow;
            }
        }

        /// <summary>
        /// Merges <paramref name="startRow"/>..<paramref name="startRow"/>+<paramref name="count"/> into the pending range.
        /// Returns <c>true</c> when this call created the pending window (caller should schedule a flush).
        /// </summary>
        public bool Request(int startRow, int count)
        {
            if (count <= 0 || startRow < 0)
                return false;

            lock (_gate)
            {
                bool wasEmpty = _endExclusive < _startRow;
                int end = startRow + count;
                if (wasEmpty)
                {
                    _startRow = startRow;
                    _endExclusive = end;
                }
                else
                {
                    if (startRow < _startRow)
                        _startRow = startRow;
                    if (end > _endExclusive)
                        _endExclusive = end;
                }

                return wasEmpty;
            }
        }

        /// <summary>
        /// Drains the pending range. Returns <c>false</c> when nothing was pending.
        /// </summary>
        public bool TryTake(out int startRow, out int count)
        {
            lock (_gate)
            {
                if (_endExclusive < _startRow)
                {
                    startRow = 0;
                    count = 0;
                    return false;
                }

                startRow = _startRow;
                count = _endExclusive - _startRow;
                _startRow = int.MaxValue;
                _endExclusive = -1;
                return count > 0;
            }
        }

        /// <summary>Clears any pending range without flushing.</summary>
        public void Reset()
        {
            lock (_gate)
            {
                _startRow = int.MaxValue;
                _endExclusive = -1;
            }
        }
    }

    public partial class ZGrid
    {
        private readonly AsyncVirtualInvalidateCoalescer _asyncVirtualInvalidate = new AsyncVirtualInvalidateCoalescer();
        private Action? _asyncVirtualUnwire;
        private Action? _flushAsyncVirtualInvalidateAction;

        /// <summary>
        /// Assigns <paramref name="source"/> as <see cref="DataSource"/> and subscribes to
        /// <see cref="AsyncVirtualGridSource{T}.ChunkLoaded"/> so loaded chunks invalidate the
        /// corresponding model row range (coalesced via <see cref="AsyncVirtualInvalidateCoalescer"/>).
        /// </summary>
        /// <remarks>
        /// Core already returns the <c>"..."</c> shimmer placeholder from
        /// <see cref="AsyncVirtualGridSource{T}.GetCellValue"/> until a chunk is cached.
        /// This host invalidates on <c>ChunkLoaded</c> so the placeholder is replaced once data arrives.
        /// Changing <see cref="DataSource"/> or disposing the grid unsubscribes and calls
        /// <see cref="AsyncVirtualGridSource{T}.ClearCache"/>.
        /// </remarks>
        public void AttachAsyncVirtualSource<T>(AsyncVirtualGridSource<T> source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            UnwireAsyncVirtualSource();

            if (!ReferenceEquals(_dataSource, source))
                DataSource = source;

            EventHandler<ChunkLoadedEventArgs> handler = OnAsyncVirtualChunkLoaded;
            source.ChunkLoaded += handler;
            _asyncVirtualUnwire = () =>
            {
                source.ChunkLoaded -= handler;
                source.ClearCache();
            };
        }

        /// <summary>
        /// Unsubscribes from a previously attached async virtual source, clears its cache,
        /// and optionally clears <see cref="DataSource"/>.
        /// </summary>
        public void DetachAsyncVirtualSource(bool clearDataSource = false)
        {
            UnwireAsyncVirtualSource();
            if (clearDataSource && _dataSource != null)
                DataSource = null;
        }

        private void UnwireAsyncVirtualSource()
        {
            Action? unwire = Interlocked.Exchange(ref _asyncVirtualUnwire, null);
            unwire?.Invoke();
            _asyncVirtualInvalidate.Reset();
        }

        private void OnAsyncVirtualChunkLoaded(object? sender, ChunkLoadedEventArgs e)
        {
            if (IsDisposed || e == null || e.Count <= 0)
                return;

            // First request in a coalesce window schedules a single UI flush.
            if (!_asyncVirtualInvalidate.Request(e.StartRow, e.Count))
                return;

            ScheduleAsyncVirtualInvalidateFlush();
        }

        private void ScheduleAsyncVirtualInvalidateFlush()
        {
            if (IsDisposed)
                return;

            if (!IsHandleCreated)
            {
                FlushAsyncVirtualInvalidate();
                return;
            }

            Action flush = _flushAsyncVirtualInvalidateAction ??= FlushAsyncVirtualInvalidate;
            try
            {
                BeginInvoke(flush);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
                // Handle torn down between IsHandleCreated and BeginInvoke.
                FlushAsyncVirtualInvalidate();
            }
        }

        private void FlushAsyncVirtualInvalidate()
        {
            if (IsDisposed)
            {
                _asyncVirtualInvalidate.Reset();
                return;
            }

            if (!_asyncVirtualInvalidate.TryTake(out int startRow, out int count))
                return;

            InvalidateAsyncVirtualRowRange(startRow, count);
        }

        /// <summary>
        /// Invalidates the visual rows covering the loaded model-row range when the map is identity;
        /// otherwise falls back to a full <see cref="Control.Invalidate()"/>.
        /// </summary>
        private void InvalidateAsyncVirtualRowRange(int modelStartRow, int count)
        {
            if (count <= 0)
                return;

            // Grouping / filter maps break 1:1 model→visual mapping; full invalidate is safest.
            if (_groupedMap.HasGrouping || _rowIndexMap.ActiveCount != (_dataSource?.TotalRowCount ?? 0))
            {
                Invalidate();
                return;
            }

            int visualStart = modelStartRow;
            int visualEndExclusive = Math.Min(modelStartRow + count, VisualRowCount);
            if (visualStart < 0)
                visualStart = 0;
            if (visualStart >= visualEndExclusive)
                return;

            if (visualEndExclusive - visualStart == 1)
            {
                InvalidateRow(visualStart);
                return;
            }

            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            int firstY = topOffset + GetRowY(visualStart) - _scrollY;
            int lastY = topOffset + GetRowY(visualEndExclusive - 1) - _scrollY;
            int height = (lastY - firstY) + _rowHeight;
            if (height <= 0)
            {
                Invalidate();
                return;
            }

            var rect = new Rectangle(0, firstY, Math.Max(1, ClientSize.Width), height);
            Invalidate(rect);
        }
    }
}
