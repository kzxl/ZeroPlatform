using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroPlatform.Concurrency
{
    /// <summary>
    /// High-performance, zero-allocation fast-path asynchronous mutual exclusion lock with FIFO waiter fairness
    /// and cancellation safety.
    /// </summary>
    public sealed class ZeroAsyncLock
    {
        private static readonly Action<object?> s_cancelWaiter = static s =>
        {
            var promise = (ZeroPromise<Releaser>)s!;
            if (promise.Owner is ZeroAsyncLock owner)
            {
                owner.CancelWaiter(promise);
            }
        };

        private readonly object _syncLock = new();
        private readonly Queue<ZeroPromise<Releaser>> _waiters = new();
        private bool _isLocked;
        private long _ownerToken;

        /// <summary>
        /// Disposable releaser returned by <see cref="TryLock"/> and <see cref="LockAsync"/>.
        /// Calling <see cref="Dispose"/> multiple times or on a default instance is a safe no-op.
        /// </summary>
        public readonly struct Releaser : IDisposable
        {
            private readonly ZeroAsyncLock? _owner;
            private readonly long _token;

            internal Releaser(ZeroAsyncLock owner, long token)
            {
                _owner = owner;
                _token = token;
            }

            /// <summary>
            /// Releases the lock if this releaser is still the active owner token.
            /// </summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose()
            {
                _owner?.Release(_token);
            }
        }

        /// <summary>
        /// Gets whether the lock is currently held.
        /// </summary>
        public bool IsLocked
        {
            get
            {
                lock (_syncLock)
                {
                    return _isLocked;
                }
            }
        }

        /// <summary>
        /// Gets the approximate number of callers currently waiting to acquire the lock.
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
        /// Attempts to acquire the lock synchronously without waiting.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryLock(out Releaser releaser)
        {
            lock (_syncLock)
            {
                if (!_isLocked)
                {
                    _isLocked = true;
                    releaser = new Releaser(this, ++_ownerToken);
                    return true;
                }

                releaser = default;
                return false;
            }
        }

        /// <summary>
        /// Asynchronously acquires the lock in FIFO order.
        /// Completes synchronously with zero heap allocation when uncontended.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ValueTask<Releaser> LockAsync(CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
            {
#if NET8_0_OR_GREATER
                return ValueTask.FromCanceled<Releaser>(cancellationToken);
#else
                return new ValueTask<Releaser>(Task.FromCanceled<Releaser>(cancellationToken));
#endif
            }

            lock (_syncLock)
            {
                if (!_isLocked)
                {
                    _isLocked = true;
                    return new ValueTask<Releaser>(new Releaser(this, ++_ownerToken));
                }

                var promise = ZeroPromisePool<Releaser>.Rent();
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

        private void Release(long token)
        {
            ZeroPromise<Releaser>? nextWaiter = null;
            long nextToken = 0;

            lock (_syncLock)
            {
                if (!_isLocked || token != _ownerToken)
                {
                    return;
                }

                while (_waiters.Count > 0)
                {
                    var candidate = _waiters.Dequeue();
                    nextToken = _ownerToken + 1;
                    if (candidate.TrySetResult(new Releaser(this, nextToken)))
                    {
                        _ownerToken = nextToken;
                        nextWaiter = candidate;
                        break;
                    }
                }

                if (nextWaiter == null)
                {
                    _isLocked = false;
                }
            }
        }

        private void CancelWaiter(ZeroPromise<Releaser> promise)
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

        private bool RemoveWaiter(ZeroPromise<Releaser> target)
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
