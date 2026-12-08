using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroPlatform.Concurrency
{
    /// <summary>
    /// High-performance, zero-allocation fast-path asynchronous bounded semaphore with FIFO fairness,
    /// cancellation safety, and zero OS kernel handles.
    /// </summary>
    public sealed class ZeroAsyncSemaphore
    {
        private static readonly Action<object?> s_cancelWaiter = static s =>
        {
            var promise = (ZeroPromise)s!;
            if (promise.Owner is ZeroAsyncSemaphore owner)
            {
                owner.CancelWaiter(promise);
            }
        };

        private readonly object _syncLock = new();
        private readonly Queue<ZeroPromise> _waiters = new();
        private readonly int _maxCount;
        private int _currentCount;

        /// <summary>
        /// Initializes a new instance of <see cref="ZeroAsyncSemaphore"/>.
        /// </summary>
        /// <param name="initialCount">Initial number of available permits (&gt;= 0).</param>
        /// <param name="maxCount">Maximum number of permits (&gt; 0 and &gt;= <paramref name="initialCount"/>).</param>
        public ZeroAsyncSemaphore(int initialCount, int maxCount = int.MaxValue)
        {
            if (maxCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxCount), "Max count must be positive.");
            if (initialCount < 0 || initialCount > maxCount)
                throw new ArgumentOutOfRangeException(nameof(initialCount), "Initial count must be between 0 and maxCount.");

            _currentCount = initialCount;
            _maxCount = maxCount;
        }

        /// <summary>
        /// Gets the number of remaining permits currently available.
        /// </summary>
        public int CurrentCount => Volatile.Read(ref _currentCount);

        /// <summary>
        /// Gets the maximum number of permits allowed by this semaphore.
        /// </summary>
        public int MaxCount => _maxCount;

        /// <summary>
        /// Gets the approximate number of callers currently waiting for a permit.
        /// </summary>
        public int WaitingCount
        {
            get
            {
                lock (_syncLock)
                {
                    return _waiters.Count;
                }
            }
        }

        /// <summary>
        /// Attempts to consume a single permit synchronously without blocking.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryWait()
        {
            lock (_syncLock)
            {
                if (_currentCount > 0)
                {
                    Volatile.Write(ref _currentCount, _currentCount - 1);
                    return true;
                }

                return false;
            }
        }

        /// <summary>
        /// Asynchronously waits to enter the semaphore in FIFO order.
        /// Completes synchronously with zero heap allocation when a permit is available.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ValueTask WaitAsync(CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
            {
#if NET8_0_OR_GREATER
                return ValueTask.FromCanceled(cancellationToken);
#else
                return new ValueTask(Task.FromCanceled(cancellationToken));
#endif
            }

            lock (_syncLock)
            {
                if (_currentCount > 0)
                {
                    Volatile.Write(ref _currentCount, _currentCount - 1);
                    return default;
                }

                var promise = ZeroPromisePool.Rent();
                _waiters.Enqueue(promise);

                if (cancellationToken.CanBeCanceled)
                {
                    promise.Owner = this;
                    promise.CancellationToken = cancellationToken;
#if NET8_0_OR_GREATER
                    promise.Registration = cancellationToken.UnsafeRegister(s_cancelWaiter, promise);
#else
                    promise.Registration = cancellationToken.Register(s_cancelWaiter, promise);
#endif
                }

                return promise.Task;
            }
        }

        /// <summary>
        /// Asynchronously waits to enter the semaphore up to <paramref name="timeout"/>.
        /// Returns <c>true</c> if entered, <c>false</c> if the timeout elapsed before a permit became available.
        /// </summary>
        public ValueTask<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
        {
            if (timeout != Timeout.InfiniteTimeSpan && timeout < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(timeout), "Timeout must be non-negative or InfiniteTimeSpan.");

            if (cancellationToken.IsCancellationRequested)
            {
#if NET8_0_OR_GREATER
                return ValueTask.FromCanceled<bool>(cancellationToken);
#else
                return new ValueTask<bool>(Task.FromCanceled<bool>(cancellationToken));
#endif
            }

            if (TryWait())
            {
                return new ValueTask<bool>(true);
            }

            if (timeout == TimeSpan.Zero)
            {
                return new ValueTask<bool>(false);
            }

            if (timeout == Timeout.InfiniteTimeSpan)
            {
                return WaitInfiniteAsync(cancellationToken);
            }

            return WaitWithTimeoutAsync(timeout, cancellationToken);
        }

        private async ValueTask<bool> WaitInfiniteAsync(CancellationToken cancellationToken)
        {
            await WaitAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }

        private async ValueTask<bool> WaitWithTimeoutAsync(TimeSpan timeout, CancellationToken cancellationToken)
        {
            using var linkedCts = cancellationToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken)
                : new CancellationTokenSource();

            linkedCts.CancelAfter(timeout);

            try
            {
                await WaitAsync(linkedCts.Token).ConfigureAwait(false);
                return true;
            }
            catch (OperationCanceledException)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return false;
            }
        }

        /// <summary>
        /// Releases <paramref name="releaseCount"/> permits back to the semaphore and returns the previous count.
        /// </summary>
        public int Release(int releaseCount = 1)
        {
            if (releaseCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(releaseCount), "Release count must be positive.");

            lock (_syncLock)
            {
                int previousCount = _currentCount;
                int waitersToWake = Math.Min(releaseCount, _waiters.Count);
                long resultingCount = (long)previousCount + releaseCount - waitersToWake;
                if (resultingCount > _maxCount)
                {
                    throw new SemaphoreFullException();
                }

                int remaining = releaseCount;
                while (remaining > 0 && _waiters.Count > 0)
                {
                    var waiter = _waiters.Dequeue();
                    if (waiter.TrySetResult())
                    {
                        remaining--;
                    }
                }

                long newCount = (long)previousCount + remaining;
                if (newCount > _maxCount)
                {
                    throw new SemaphoreFullException();
                }

                Volatile.Write(ref _currentCount, (int)newCount);
                return previousCount;
            }
        }

        private void CancelWaiter(ZeroPromise promise)
        {
            CancellationToken ct;
            lock (_syncLock)
            {
                if (!RemoveWaiter(promise))
                {
                    return;
                }
                ct = promise.CancellationToken;
            }

            promise.TrySetException(new OperationCanceledException(ct));
        }

        private bool RemoveWaiter(ZeroPromise target)
        {
            bool found = false;
            int count = _waiters.Count;
            for (int i = 0; i < count; i++)
            {
                var waiter = _waiters.Dequeue();
                if (!found && ReferenceEquals(waiter, target))
                {
                    found = true;
                    continue;
                }
                _waiters.Enqueue(waiter);
            }
            return found;
        }
    }
}
