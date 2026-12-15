using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.WinForms.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsAsyncVirtualGridTests
    {
        [Fact]
        public void AsyncVirtualInvalidateCoalescer_MergesRapidRequests()
        {
            var coalescer = new AsyncVirtualInvalidateCoalescer();

            Assert.True(coalescer.Request(0, 50));
            Assert.False(coalescer.Request(50, 50));
            Assert.False(coalescer.Request(200, 25));
            Assert.True(coalescer.HasPending);

            Assert.True(coalescer.TryTake(out int start, out int count));
            Assert.Equal(0, start);
            Assert.Equal(225, count);
            Assert.False(coalescer.HasPending);
            Assert.False(coalescer.TryTake(out _, out _));

            Assert.True(coalescer.Request(10, 10));
            coalescer.Reset();
            Assert.False(coalescer.HasPending);
        }

        [Fact]
        public void WinForms_ZGrid_AttachAsyncVirtualSource_WiresChunkLoadedAndClearsOnDetach()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Id", "Id", 80));
                grid.Columns.Add(new ZeroColumn("Name", "Name", 120));

                var chunkLoaded = new ManualResetEventSlim(false);
                int chunkStart = -1;
                int chunkCount = -1;

                var source = new AsyncVirtualGridSource<string[]>(
                    totalRowCount: 200,
                    totalColumnCount: 2,
                    fetchFunc: (startRow, count, ct) =>
                    {
                        var rows = new List<string[]>(count);
                        for (int i = 0; i < count; i++)
                            rows.Add(new[] { $"ID_{startRow + i}", $"Name_{startRow + i}" });
                        return Task.FromResult<IReadOnlyList<string[]>>(rows);
                    },
                    valueExtractor: (row, col) => row[col],
                    chunkSize: 50);

                source.ChunkLoaded += (_, e) =>
                {
                    chunkStart = e.StartRow;
                    chunkCount = e.Count;
                    chunkLoaded.Set();
                };

                grid.AttachAsyncVirtualSource(source);
                Assert.Same(source, grid.DataSource);
                Assert.Equal(200, grid.VisualRowCount);

                var buffer = new CellValueBuffer();
                source.GetCellValue(0, 0, ref buffer);
                Assert.Equal("...", buffer.Text.ToString());

                Assert.True(chunkLoaded.Wait(TimeSpan.FromSeconds(2)), "ChunkLoaded should fire after on-demand fetch.");
                Assert.Equal(0, chunkStart);
                Assert.Equal(50, chunkCount);

                source.GetCellValue(0, 0, ref buffer);
                Assert.Equal("ID_0", buffer.Text.ToString());
                Assert.True(source.CachedChunkCount >= 1);

                grid.DetachAsyncVirtualSource(clearDataSource: true);
                Assert.Null(grid.DataSource);
                Assert.Equal(0, source.CachedChunkCount);
            });
        }

        [Fact]
        public void WinForms_ZGrid_DataSourceChange_UnsubscribesAsyncVirtualSource()
        {
            StaTestRunner.Run(() =>
            {
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Col", "Col", 100));

                var source = new AsyncVirtualGridSource<string[]>(
                    totalRowCount: 100,
                    totalColumnCount: 1,
                    fetchFunc: (startRow, count, ct) =>
                    {
                        var rows = new List<string[]>(count);
                        for (int i = 0; i < count; i++)
                            rows.Add(new[] { $"R{startRow + i}" });
                        return Task.FromResult<IReadOnlyList<string[]>>(rows);
                    },
                    valueExtractor: (row, col) => row[col],
                    chunkSize: 25);

                grid.AttachAsyncVirtualSource(source);

                var buffer = new CellValueBuffer();
                source.GetCellValue(0, 0, ref buffer);
                Thread.Sleep(100);
                Assert.True(source.CachedChunkCount >= 1);

                grid.DataSource = new EmptyVirtualSource();
                Assert.Equal(0, source.CachedChunkCount);
            });
        }

        private sealed class EmptyVirtualSource : IZeroVirtualSource
        {
            public int TotalRowCount => 0;
            public int TotalColumnCount => 1;

            public void GetCellValue(int rowIndex, int columnIndex, ref CellValueBuffer buffer)
            {
                buffer.Reset();
            }
        }
    }
}
