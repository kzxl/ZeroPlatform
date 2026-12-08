using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ZeroPlatform.Concurrency.Tests
{
    /// <summary>
    /// Regression tests for cancellation paths: a cancelled waiter must never stay reachable from a
    /// waiting queue after its pooled promise is recycled (ABA), and no item may be lost or invented.
    /// </summary>
    public class CancellationRegressionTests
    {
        [Fact]
        public async Task ReadAsync_Cancelled_DoesNotSwallowNextWrittenItem()
        {
            var channel = new ZeroChannel<int>(16);
            using var cts = new CancellationTokenSource();
            var pending = channel.ReadAsync(cts.Token);
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await pending);

            Assert.True(channel.TryWrite(42));
            Assert.True(channel.TryRead(out var value));
            Assert.Equal(42, value);
        }

        [Fact]
        public async Task ReadAsync_CancelledNotYetAwaited_DoesNotSwallowNextWrittenItem()
        {
            var channel = new ZeroChannel<int>(16);
            using var cts = new CancellationTokenSource();
            var pending = channel.ReadAsync(cts.Token);
            cts.Cancel();

            Assert.True(channel.TryWrite(42));
            Assert.True(channel.TryRead(out var value));
            Assert.Equal(42, value);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await pending);
        }

        [Fact]
        public async Task WriteAsync_CancelledAndAwaited_DoesNotDeliverPhantomItem()
        {
            var channel = new ZeroChannel<string>(2);
            Assert.True(channel.TryWrite("a"));
            Assert.True(channel.TryWrite("b"));
            using var cts = new CancellationTokenSource();
            var pending = channel.WriteAsync("c", cts.Token);
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await pending);

            Assert.Equal(new[] { "a", "b" }, Drain(channel));
        }

        [Fact]
        public async Task WriteAsync_CancelledNotYetAwaited_TryReadDoesNotThrowAndItemIsDropped()
        {
            var channel = new ZeroChannel<string>(2);
            Assert.True(channel.TryWrite("a"));
            Assert.True(channel.TryWrite("b"));
            using var cts = new CancellationTokenSource();
            var pending = channel.WriteAsync("c", cts.Token);
            cts.Cancel();

            Assert.Equal(new[] { "a", "b" }, Drain(channel));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await pending);
        }

        [Fact]
        public async Task TryWriteBatch_SkipsCancelledReaders()
        {
            var channel = new ZeroChannel<int>(16);
            using var cts = new CancellationTokenSource();
            var cancelledReader = channel.ReadAsync(cts.Token);
            cts.Cancel();

            Assert.Equal(1, channel.TryWriteBatch(new[] { 7 }));
            Assert.True(channel.TryRead(out var value));
            Assert.Equal(7, value);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await cancelledReader);
        }

        [Fact]
        public async Task CancelledOperations_DoNotPoisonSharedPromisePools()
        {
            // Repeat the failure sequences many times: recycled promises must stay usable for other channels.
            for (int i = 0; i < 200; i++)
            {
                var channel = new ZeroChannel<string>(2);
                channel.TryWrite("a");
                channel.TryWrite("b");
                using (var cts = new CancellationTokenSource())
                {
                    var w = channel.WriteAsync("c", cts.Token);
                    cts.Cancel();
                    await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await w);
                }
                Assert.Equal(new[] { "a", "b" }, Drain(channel));

                var other = new ZeroChannel<string>(4);
                var r = other.ReadAsync();
                Assert.True(other.TryWrite("x"));
                Assert.Equal("x", await Within(r.AsTask()));
            }
        }

        [Fact]
        public async Task RandomCancellation_ConservesItems_NoLossNoDuplicateNoPhantom()
        {
            const int Producers = 4, Consumers = 4, PerProducer = 2000;
            var channel = new ZeroChannel<int>(8);
            var written = new ConcurrentBag<int>();
            var received = new ConcurrentBag<int>();
            var rnd = new ThreadLocal<Random>(() => new Random(Guid.NewGuid().GetHashCode()));

            var producers = Enumerable.Range(0, Producers).Select(p => Task.Run(async () =>
            {
                for (int i = 0; i < PerProducer; i++)
                {
                    int item = p * PerProducer + i + 1; // never 0 => default(T) phantoms are detectable
                    using var cts = new CancellationTokenSource();
                    if (rnd.Value!.Next(4) == 0) cts.CancelAfter(rnd.Value.Next(0, 2));
                    try
                    {
                        await channel.WriteAsync(item, cts.Token).ConfigureAwait(false);
                        written.Add(item);
                    }
                    catch (OperationCanceledException)
                    {
                    }
                }
            })).ToArray();

            var consumers = Enumerable.Range(0, Consumers).Select(_ => Task.Run(async () =>
            {
                while (true)
                {
                    using var cts = new CancellationTokenSource();
                    if (rnd.Value!.Next(4) == 0) cts.CancelAfter(rnd.Value.Next(0, 2));
                    try
                    {
                        received.Add(await channel.ReadAsync(cts.Token).ConfigureAwait(false));
                    }
                    catch (OperationCanceledException)
                    {
                    }
                    catch (ZeroChannelClosedException)
                    {
                        return;
                    }
                }
            })).ToArray();

            await Within(Task.WhenAll(producers), 30);
            channel.Complete();
            await Within(Task.WhenAll(consumers), 30);

            var w = written.OrderBy(x => x).ToArray();
            var r = received.OrderBy(x => x).ToArray();
            Assert.DoesNotContain(0, r);
            Assert.Equal(w.Length, r.Length);
            Assert.Equal(w, r);
        }

        [Fact]
        public async Task WaitToReadAsync_PreservesOrderAndDoesNotLoseItemsWhenBufferRefills()
        {
            var channel = new ZeroChannel<int>(2);
            var wait = channel.WaitToReadAsync();
            Assert.True(channel.TryWrite(1));       // handed to the WaitToReadAsync reader
            Assert.True(await Within(wait.AsTask()));
            Assert.True(channel.TryWrite(2));
            Assert.True(channel.TryWrite(3));       // buffer full again

            Assert.Equal(new[] { 1, 2, 3 }, Drain(channel));
        }

        [Fact]
        public async Task AutoResetEvent_CancelledWaiter_DoesNotSwallowLaterSignals()
        {
            var ev = new AsyncAutoResetEvent();
            using (var cts = new CancellationTokenSource())
            {
                var cancelled = ev.WaitAsync(cts.Token);
                cts.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await cancelled);
            }

            for (int i = 0; i < 5; i++)
            {
                var waiter = ev.WaitAsync();
                ev.Set();
                await Within(waiter.AsTask());
            }
        }

        [Fact]
        public async Task ManualResetEvent_CancelledWaiter_DoesNotAffectLaterWaiters()
        {
            var ev = new AsyncManualResetEvent();
            using (var cts = new CancellationTokenSource())
            {
                var cancelled = ev.WaitAsync(cts.Token);
                cts.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await cancelled);
            }

            var w1 = ev.WaitAsync();
            var w2 = ev.WaitAsync();
            ev.Set();
            await Within(w1.AsTask());
            await Within(w2.AsTask());
        }

        [Fact]
        public async Task WorkStealingPool_Post_ReportsExceptionsThroughEvent()
        {
            using var pool = new ZeroWorkStealingPool(2);
            var reported = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
            pool.WorkItemFaulted += ex => reported.TrySetResult(ex);

            pool.Post(() => throw new InvalidOperationException("boom"));

            var ex = await Within(reported.Task);
            Assert.IsType<InvalidOperationException>(ex);
            Assert.Equal("boom", ex.Message);
        }

        [Fact]
        public async Task CancelledWaiters_PreserveCallerCancellationToken()
        {
            var channel = new ZeroChannel<int>(2);
            Assert.True(channel.TryWrite(1));
            Assert.True(channel.TryWrite(2));

            using (var ctsRead = new CancellationTokenSource())
            {
                var emptyChannel = new ZeroChannel<int>(2);
                var readTask = emptyChannel.ReadAsync(ctsRead.Token);
                ctsRead.Cancel();
                var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await readTask);
                Assert.Equal(ctsRead.Token, ex.CancellationToken);
            }

            using (var ctsWrite = new CancellationTokenSource())
            {
                var writeTask = channel.WriteAsync(2, ctsWrite.Token);
                ctsWrite.Cancel();
                var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await writeTask);
                Assert.Equal(ctsWrite.Token, ex.CancellationToken);
            }

            using (var ctsWaitToRead = new CancellationTokenSource())
            {
                var emptyChannel = new ZeroChannel<int>(2);
                var waitTask = emptyChannel.WaitToReadAsync(ctsWaitToRead.Token);
                ctsWaitToRead.Cancel();
                var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await waitTask);
                Assert.Equal(ctsWaitToRead.Token, ex.CancellationToken);
            }

            using (var ctsEvent = new CancellationTokenSource())
            {
                var mre = new AsyncManualResetEvent();
                var waitMre = mre.WaitAsync(ctsEvent.Token);
                ctsEvent.Cancel();
                var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await waitMre);
                Assert.Equal(ctsEvent.Token, ex.CancellationToken);
            }
        }

        private static async Task<T> Within<T>(Task<T> task, int seconds = 5)
        {
            if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds))).ConfigureAwait(false) != task)
                throw new TimeoutException("operation did not complete within " + seconds + " s");
            return await task.ConfigureAwait(false);
        }

        private static async Task Within(Task task, int seconds = 5)
        {
            if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds))).ConfigureAwait(false) != task)
                throw new TimeoutException("operation did not complete within " + seconds + " s");
            await task.ConfigureAwait(false);
        }

        private static List<T> Drain<T>(ZeroChannel<T> channel)
        {
            var items = new List<T>();
            while (channel.TryRead(out var item))
            {
                items.Add(item);
            }
            return items;
        }
    }
}
