using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ZeroPlatform.Concurrency.Tests
{
    public class ZeroAsyncSyncPrimitivesTests
    {
        [Fact]
        public async Task ZeroAsyncLock_TryLock_And_DoubleDisposeSafety()
        {
            var asyncLock = new ZeroAsyncLock();
            Assert.False(asyncLock.IsLocked);

            Assert.True(asyncLock.TryLock(out var first));
            Assert.True(asyncLock.IsLocked);
            Assert.False(asyncLock.TryLock(out _));

            // Waiter queues while locked
            var waiterTask = asyncLock.LockAsync().AsTask();
            Assert.Equal(1, asyncLock.WaitingCount);

            // Releasing first hands lock directly to waiter; second Dispose on first MUST NOT release waiter's lock!
            first.Dispose();
            var second = await waiterTask;
            first.Dispose();
            Assert.True(asyncLock.IsLocked);

            second.Dispose();
            Assert.False(asyncLock.IsLocked);

            // Default releaser Dispose is a no-op
            ZeroAsyncLock.Releaser empty = default;
            empty.Dispose();
            Assert.False(asyncLock.IsLocked);
        }

        [Fact]
        public async Task ZeroAsyncLock_Cancellation_DoesNotLeakLockOrCorruptWaiters()
        {
            var asyncLock = new ZeroAsyncLock();
            using var held = await asyncLock.LockAsync();

            using var cts = new CancellationTokenSource();
            var canceledValueTask = asyncLock.LockAsync(cts.Token);
            var nextTask = asyncLock.LockAsync().AsTask();
            Assert.Equal(2, asyncLock.WaitingCount);

            cts.Cancel();
            var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await canceledValueTask);
            Assert.Equal(cts.Token, ex.CancellationToken);
            Assert.Equal(1, asyncLock.WaitingCount);

            held.Dispose();
            using var next = await nextTask;
            Assert.True(asyncLock.IsLocked);
        }

        [Fact]
        public async Task ZeroAsyncLock_HighContention_EnforcesMutualExclusion()
        {
            var asyncLock = new ZeroAsyncLock();
            int inCriticalSection = 0;
            int counter = 0;

            var tasks = new Task[8];
            for (int t = 0; t < tasks.Length; t++)
            {
                tasks[t] = Task.Run(async () =>
                {
                    for (int i = 0; i < 500; i++)
                    {
                        using (await asyncLock.LockAsync().ConfigureAwait(false))
                        {
                            Assert.Equal(1, Interlocked.Increment(ref inCriticalSection));
                            counter++;
                            Assert.Equal(0, Interlocked.Decrement(ref inCriticalSection));
                        }
                    }
                });
            }

            await Task.WhenAll(tasks);
            Assert.Equal(4000, counter);
            Assert.False(asyncLock.IsLocked);
        }

        [Fact]
        public async Task ZeroAsyncSemaphore_BoundedPermits_Timeout_And_Cancellation()
        {
            var sem = new ZeroAsyncSemaphore(initialCount: 1, maxCount: 2);
            Assert.Equal(1, sem.CurrentCount);
            Assert.Equal(2, sem.MaxCount);

            Assert.True(sem.TryWait());
            Assert.Equal(0, sem.CurrentCount);
            Assert.False(sem.TryWait());

            // Finite timeout returns false without leaking waiters
            Assert.False(await sem.WaitAsync(TimeSpan.FromMilliseconds(25)));
            Assert.Equal(0, sem.WaitingCount);

            // Caller cancellation throws OperationCanceledException with matching token
            using (var cts = new CancellationTokenSource(25))
            {
                var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    async () => await sem.WaitAsync(TimeSpan.FromSeconds(5), cts.Token));
                Assert.Equal(cts.Token, ex.CancellationToken);
            }
            Assert.Equal(0, sem.WaitingCount);

            // Atomic Release check: exceeding MaxCount throws without waking waiters or changing count
            var pending = sem.WaitAsync().AsTask();
            Assert.Equal(1, sem.WaitingCount);
            Assert.Throws<SemaphoreFullException>(() => sem.Release(4));
            Assert.Equal(1, sem.WaitingCount);
            Assert.False(pending.IsCompleted);

            Assert.Equal(0, sem.Release(2)); // wakes 1 waiter and leaves 1 permit
            await pending;
            Assert.Equal(1, sem.CurrentCount);
            Assert.Throws<SemaphoreFullException>(() => sem.Release(2));
        }

        [Fact]
        public async Task AsyncManualResetEvent_ConcurrentSetAndReset_NeverStrandsWaiters()
        {
            var ev = new AsyncManualResetEvent(false);

            for (int round = 0; round < 100; round++)
            {
                var waiters = new List<Task>();
                for (int i = 0; i < 4; i++)
                {
                    waiters.Add(ev.WaitAsync().AsTask());
                }

                ev.Set();
                await Task.WhenAll(waiters);
                ev.Reset();
            }
        }

        [Fact]
        public async Task ZeroDedicatedWorker_Lifecycle_SelfStop_And_FaultReporting()
        {
            var faultTcs = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var faultWorker = new ZeroDedicatedWorker("FaultWorker", () => throw new InvalidOperationException("worker-fail"));
            faultWorker.WorkItemFaulted += ex => faultTcs.TrySetResult(ex);

            faultWorker.Start();
            var reported = await faultTcs.Task;
            Assert.IsType<InvalidOperationException>(reported);
            Assert.Equal("worker-fail", reported.Message);

            // Self-stop inside work loop must return true without deadlocking
            using var selfStopWorker = new ZeroDedicatedWorker("SelfStopWorker", () => false);
            var selfStopResult = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            ZeroDedicatedWorker? selfRef = null;
            selfRef = new ZeroDedicatedWorker("SelfStop", () =>
            {
                selfStopResult.TrySetResult(selfRef!.Stop());
                return false;
            });

            selfRef.Start();
            // Calling Start() again while running is idempotent
            selfRef.Start();
            Assert.True(await selfStopResult.Task);

            // Allow thread to finish and verify Start() after stop throws InvalidOperationException
            await Task.Delay(30);
            Assert.Throws<InvalidOperationException>(() => selfRef.Start());
            selfRef.Dispose();
        }
    }
}
