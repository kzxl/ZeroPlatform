using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ZeroPlatform.Concurrency.Tests
{
    public class ZeroWorkStealingPoolTests
    {
        [Fact]
        public void WorkStealingDeque_OwnerLifo_And_Grow_WorkCorrectly()
        {
            var deque = new WorkStealingDeque<string>(4);
            for (int i = 0; i < 100; i++)
            {
                deque.PushBottom("item-" + i);
            }

            Assert.Equal(100, deque.Count);

            // Owner pops in LIFO order
            for (int i = 99; i >= 0; i--)
            {
                Assert.True(deque.TryPopBottom(out string? item));
                Assert.Equal("item-" + i, item);
            }

            Assert.False(deque.TryPopBottom(out _));
        }

        [Fact]
        public async Task WorkStealingDeque_SingleOwnerMultiStealers_NoDuplicatesOrLosses()
        {
            const int totalItems = 20_000;
            var deque = new WorkStealingDeque<object>(8);
            var seen = new ConcurrentDictionary<int, int>();
            int completed = 0;

            var ownerTask = Task.Run(() =>
            {
                for (int i = 0; i < totalItems; i++)
                {
                    deque.PushBottom(i);
                    if ((i & 3) == 0 && deque.TryPopBottom(out object? popped))
                    {
                        int val = (int)popped!;
                        Assert.True(seen.TryAdd(val, 1), $"Duplicate pop: {val}");
                        Interlocked.Increment(ref completed);
                    }
                }

                while (deque.TryPopBottom(out object? remaining))
                {
                    int val = (int)remaining!;
                    Assert.True(seen.TryAdd(val, 1), $"Duplicate remaining pop: {val}");
                    Interlocked.Increment(ref completed);
                }
            });

            var stealers = Enumerable.Range(0, 3).Select(_ => Task.Run(() =>
            {
                while (Volatile.Read(ref completed) < totalItems)
                {
                    if (deque.TryStealTop(out object? stolen))
                    {
                        int val = (int)stolen!;
                        Assert.True(seen.TryAdd(val, 1), $"Duplicate steal: {val}");
                        Interlocked.Increment(ref completed);
                    }
                    else
                    {
                        Thread.SpinWait(1);
                    }
                }
            })).ToArray();

            await ownerTask;
            await Task.WhenAll(stealers);

            Assert.Equal(totalItems, seen.Count);
        }

        [Fact]
        public async Task WorkStealingPool_RecursiveForkJoin_And_ImmediateWakeup()
        {
            using var pool = new ZeroWorkStealingPool(4);
            const int totalTasks = 2000;
            int executed = 0;
            var allDone = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            for (int i = 0; i < 20; i++)
            {
                pool.Post(() =>
                {
                    // Worker-local nested submissions hit the worker's Chase-Lev deque directly
                    for (int j = 0; j < 99; j++)
                    {
                        pool.Post(() =>
                        {
                            if (Interlocked.Increment(ref executed) == totalTasks)
                                allDone.TrySetResult(true);
                        });
                    }

                    if (Interlocked.Increment(ref executed) == totalTasks)
                        allDone.TrySetResult(true);
                });
            }

            var winner = await Task.WhenAny(allDone.Task, Task.Delay(TimeSpan.FromSeconds(5)));
            Assert.Same(allDone.Task, winner);
            Assert.Equal(totalTasks, Volatile.Read(ref executed));
        }

        [Fact]
        public async Task WorkStealingPool_ExecuteAsync_HonorsCancellationAndReturnsValue()
        {
            using var pool = new ZeroWorkStealingPool(2);

            int value = await pool.ExecuteAsync(() => 123);
            Assert.Equal(123, value);

            using var preCanceled = new CancellationTokenSource();
            preCanceled.Cancel();
            bool ran = false;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () => await pool.ExecuteAsync(() => { ran = true; }, preCanceled.Token));
            Assert.False(ran);
        }

        [Fact]
        public void WorkStealingPool_DisposeWhileWorkersSleeping_CompletesCleanly()
        {
            var pool = new ZeroWorkStealingPool(4);
            pool.Post(() => Thread.Sleep(15));
            Thread.Sleep(40); // Ensure workers are parked
            pool.Dispose();
            Assert.True(pool.IsDisposed);
        }
    }
}
