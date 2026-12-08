using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroPlatform.Concurrency
{
    /// <summary>
    /// Shared waiter-queue helpers for the async events. Invariant: every queued promise is pending; a cancelled
    /// promise is removed from the queue (under the owner's lock) before it is faulted, so a recycled pooled
    /// promise can never be completed by a later <c>Set</c>.
    /// </summary>
    internal static class AsyncEventWaiters
    {
        internal static ValueTask Enqueue(object owner, object syncLock, Queue<ZeroPromise> waiters,
            CancellationToken cancellationToken, Action<object?> cancelCallback)
        {
            var promise = ZeroPromisePool.Rent();
            waiters.Enqueue(promise);

            if (cancellationToken.CanBeCanceled)
            {
                // Caller holds syncLock: the promise cannot complete before its registration is stored.
                promise.Owner = owner;
                promise.CancellationToken = cancellationToken;
#if NET8_0_OR_GREATER
                promise.Registration = cancellationToken.UnsafeRegister(cancelCallback, promise);
#else
                promise.Registration = cancellationToken.Register(cancelCallback, promise);
#endif
            }

            return promise.Task;
        }

        internal static void Cancel(object syncLock, Queue<ZeroPromise> waiters, ZeroPromise promise)
        {
            CancellationToken ct;
            lock (syncLock)
            {
                if (!Remove(waiters, promise))
                {
                    return;
                }
                ct = promise.CancellationToken;
            }
            promise.TrySetException(new OperationCanceledException(ct));
        }

        private static bool Remove(Queue<ZeroPromise> queue, ZeroPromise target)
        {
            bool found = false;
            int count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var waiter = queue.Dequeue();
                if (!found && ReferenceEquals(waiter, target))
                {
                    found = true;
                    continue;
                }
                queue.Enqueue(waiter);
            }
            return found;
        }
    }

    /// <summary>
    /// Represents a zero-allocation, awaitable asynchronous manual-reset event.
    /// Once set, all current and future awaiters complete immediately until <see cref="Reset"/> is called.
    /// </summary>
    public sealed class AsyncManualResetEvent
    {
        private static readonly Action<object?> s_cancel = static s =>
        {
            var p = (ZeroPromise)s!;
            if (p.Owner is AsyncManualResetEvent ev)
            {
                AsyncEventWaiters.Cancel(ev._syncLock, ev._waiters, p);
            }
        };

        private readonly object _syncLock = new();
        private readonly Queue<ZeroPromise> _waiters = new();
        private int _state; // 1 = signaled, 0 = unsignaled

        /// <summary>
        /// Gets whether the event is currently in a signaled state.
        /// </summary>
        public bool IsSet => Volatile.Read(ref _state) == 1;

        /// <summary>
        /// Initializes a new instance of the <see cref="AsyncManualResetEvent"/> class.
        /// </summary>
        /// <param name="initialState">True if the initial state is signaled; false otherwise.</param>
        public AsyncManualResetEvent(bool initialState = false)
        {
            _state = initialState ? 1 : 0;
        }

        /// <summary>
        /// Asynchronously waits for the event to be signaled.
        /// Returns a zero-allocation <see cref="ValueTask"/> if already signaled.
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

            if (Volatile.Read(ref _state) == 1)
                return default; // Fast-path: already signaled, 0 allocation

            lock (_syncLock)
            {
                if (Volatile.Read(ref _state) == 1)
                    return default;

                return AsyncEventWaiters.Enqueue(this, _syncLock, _waiters, cancellationToken, s_cancel);
            }
        }

        /// <summary>
        /// Sets the state of the event to signaled, allowing one or more awaiters to proceed.
        /// </summary>
        public void Set()
        {
            lock (_syncLock)
            {
                if (Volatile.Read(ref _state) == 1)
                    return;

                Volatile.Write(ref _state, 1);
                while (_waiters.Count > 0)
                {
                    _waiters.Dequeue().TrySetResult();
                }
            }
        }

        /// <summary>
        /// Sets the state of the event to unsignaled, causing awaiters to suspend.
        /// </summary>
        public void Reset()
        {
            lock (_syncLock)
            {
                Volatile.Write(ref _state, 0);
            }
        }
    }

    /// <summary>
    /// Represents a zero-allocation, awaitable asynchronous auto-reset event.
    /// When signaled, exactly one awaiting caller is unblocked and the event automatically resets to unsignaled.
    /// </summary>
    public sealed class AsyncAutoResetEvent
    {
        private static readonly Action<object?> s_cancel = static s =>
        {
            var p = (ZeroPromise)s!;
            if (p.Owner is AsyncAutoResetEvent ev)
            {
                AsyncEventWaiters.Cancel(ev._syncLock, ev._waiters, p);
            }
        };

        private readonly object _syncLock = new();
        private readonly Queue<ZeroPromise> _waiters = new();
        private int _state; // 1 = signaled, 0 = unsignaled

        /// <summary>
        /// Gets whether the event is currently in a signaled state.
        /// </summary>
        public bool IsSet => Volatile.Read(ref _state) == 1;

        /// <summary>
        /// Initializes a new instance of the <see cref="AsyncAutoResetEvent"/> class.
        /// </summary>
        /// <param name="initialState">True if the initial state is signaled; false otherwise.</param>
        public AsyncAutoResetEvent(bool initialState = false)
        {
            _state = initialState ? 1 : 0;
        }

        /// <summary>
        /// Asynchronously waits for the event to be signaled.
        /// Automatically transitions back to unsignaled once an awaiter unblocks.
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
                if (Volatile.Read(ref _state) == 1)
                {
                    Volatile.Write(ref _state, 0); // Consume signal immediately
                    return default;
                }

                return AsyncEventWaiters.Enqueue(this, _syncLock, _waiters, cancellationToken, s_cancel);
            }
        }

        /// <summary>
        /// Sets the state of the event to signaled.
        /// If an awaiter is queued, it is unblocked immediately and the event remains unsignaled.
        /// </summary>
        public void Set()
        {
            lock (_syncLock)
            {
                while (_waiters.Count > 0)
                {
                    if (_waiters.Dequeue().TrySetResult())
                    {
                        return; // Unblocked one waiter, keep state at 0
                    }
                }

                // No waiter was unblocked, store the signal
                Volatile.Write(ref _state, 1);
            }
        }

        /// <summary>
        /// Sets the state of the event to unsignaled without releasing any awaiters.
        /// </summary>
        public void Reset()
        {
            lock (_syncLock)
            {
                Volatile.Write(ref _state, 0);
            }
        }
    }
}
