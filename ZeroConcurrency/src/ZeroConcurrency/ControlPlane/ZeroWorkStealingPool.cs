using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroPlatform.Concurrency
{
    /// <summary>
    /// High-throughput, low-latency work-stealing thread pool built on Chase-Lev lock-free deques
    /// with event-driven worker parking (zero idle CPU polling).
    /// </summary>
    public sealed class ZeroWorkStealingPool : IDisposable
    {
        [ThreadStatic]
        private static ZeroWorkStealingPool? t_currentPool;

        [ThreadStatic]
        private static int t_currentWorkerIndex;

        private readonly int _workerCount;
        private readonly Thread[] _workers;
        private readonly WorkStealingDeque<Action>[] _deques;
        private readonly ConcurrentQueue<Action>[] _externalQueues;
        private readonly object _parkLock = new();
        private readonly CancellationTokenSource _cts = new();

        private int _roundRobinIndex;
        private int _pendingWork;
        private int _sleepingWorkers;
        private int _disposed;

        /// <summary>
        /// Gets the number of worker threads managed by the pool.
        /// </summary>
        public int WorkerCount => _workerCount;

        /// <summary>
        /// Gets whether the pool has been disposed.
        /// </summary>
        public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

        /// <summary>
        /// Raised on the worker thread when a work item submitted via <see cref="Post(Action)"/> or
        /// <see cref="Post{TState}(Action{TState}, TState)"/> throws. Without a subscriber the exception is
        /// written to <see cref="System.Diagnostics.Trace"/> so failures are never fully silent.
        /// </summary>
        public event Action<Exception>? WorkItemFaulted;

        /// <summary>
        /// Initializes a new instance of the <see cref="ZeroWorkStealingPool"/> class.
        /// </summary>
        /// <param name="workerCount">Number of dedicated worker threads (defaults to logical processor count).</param>
        /// <param name="threadNamePrefix">Optional name prefix for worker threads.</param>
        public ZeroWorkStealingPool(int workerCount = 0, string threadNamePrefix = "ZeroWorker")
        {
            _workerCount = workerCount > 0 ? workerCount : Math.Max(1, Environment.ProcessorCount);
            _workers = new Thread[_workerCount];
            _deques = new WorkStealingDeque<Action>[_workerCount];
            _externalQueues = new ConcurrentQueue<Action>[_workerCount];

            for (int i = 0; i < _workerCount; i++)
            {
                _deques[i] = new WorkStealingDeque<Action>();
                _externalQueues[i] = new ConcurrentQueue<Action>();
            }

            for (int i = 0; i < _workerCount; i++)
            {
                int workerIndex = i;
                _workers[i] = new Thread(() => WorkerLoop(workerIndex))
                {
                    Name = $"{threadNamePrefix}-{workerIndex}",
                    IsBackground = true,
                    Priority = ThreadPriority.AboveNormal
                };
                _workers[i].Start();
            }
        }

        /// <summary>
        /// Dispatches a work item to the pool with minimal scheduling overhead.
        /// Worker-local submissions push directly onto the worker's LIFO Chase-Lev deque.
        /// </summary>
        /// <param name="action">The delegate to execute.</param>
        public void Post(Action action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            ThrowIfDisposed();
            EnqueueWork(action);
        }

        /// <summary>
        /// Dispatches a stateful work item to the pool using pooled work-item objects to avoid closure allocations.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Post<TState>(Action<TState> action, TState state)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            ThrowIfDisposed();

            var workItem = PooledStateWorkItem<TState>.Rent(action, state);
            EnqueueWork(workItem.InvokeAction);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void EnqueueWork(Action action)
        {
            // Increment before enqueue so _pendingWork never drops below the actual queued item count.
            Interlocked.Increment(ref _pendingWork);
            try
            {
                if (ReferenceEquals(t_currentPool, this))
                {
                    _deques[t_currentWorkerIndex].PushBottom(action);
                }
                else
                {
                    int targetIndex = (int)((uint)Interlocked.Increment(ref _roundRobinIndex) % (uint)_workerCount);
                    _externalQueues[targetIndex].Enqueue(action);
                }
            }
            catch
            {
                Interlocked.Decrement(ref _pendingWork);
                throw;
            }

            if (Volatile.Read(ref _sleepingWorkers) > 0)
            {
                lock (_parkLock)
                {
                    if (Volatile.Read(ref _sleepingWorkers) > 0)
                    {
                        Monitor.Pulse(_parkLock);
                    }
                }
            }
        }

        /// <summary>
        /// Executes a work item asynchronously, returning a zero-allocation awaitable <see cref="ValueTask"/>.
        /// </summary>
        public ValueTask ExecuteAsync(Action action)
        {
            return ExecuteAsync(action, CancellationToken.None);
        }

        /// <summary>
        /// Executes a work item asynchronously with cancellation support, returning a pooled <see cref="ValueTask"/>.
        /// </summary>
        public ValueTask ExecuteAsync(Action action, CancellationToken cancellationToken)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            ThrowIfDisposed();

            if (cancellationToken.IsCancellationRequested)
            {
#if NET8_0_OR_GREATER
                return ValueTask.FromCanceled(cancellationToken);
#else
                return new ValueTask(Task.FromCanceled(cancellationToken));
#endif
            }

            var promise = ZeroPromisePool.Rent();
            Post(static s =>
            {
                if (s.ct.IsCancellationRequested)
                {
                    s.promise.TrySetException(new OperationCanceledException(s.ct));
                    return;
                }

                try
                {
                    s.action();
                    s.promise.TrySetResult();
                }
                catch (Exception ex)
                {
                    s.promise.TrySetException(ex);
                }
            }, (action, promise, ct: cancellationToken));

            return promise.Task;
        }

        /// <summary>
        /// Executes a function asynchronously and returns its result via a pooled <see cref="ValueTask{T}"/>.
        /// </summary>
        public ValueTask<T> ExecuteAsync<T>(Func<T> function)
        {
            return ExecuteAsync(function, CancellationToken.None);
        }

        /// <summary>
        /// Executes a function asynchronously with cancellation support and returns its result via a pooled <see cref="ValueTask{T}"/>.
        /// </summary>
        public ValueTask<T> ExecuteAsync<T>(Func<T> function, CancellationToken cancellationToken)
        {
            if (function == null)
                throw new ArgumentNullException(nameof(function));

            ThrowIfDisposed();

            if (cancellationToken.IsCancellationRequested)
            {
#if NET8_0_OR_GREATER
                return ValueTask.FromCanceled<T>(cancellationToken);
#else
                return new ValueTask<T>(Task.FromCanceled<T>(cancellationToken));
#endif
            }

            var promise = ZeroPromisePool<T>.Rent();
            Post(static s =>
            {
                if (s.ct.IsCancellationRequested)
                {
                    s.promise.TrySetException(new OperationCanceledException(s.ct));
                    return;
                }

                try
                {
                    T result = s.function();
                    s.promise.TrySetResult(result);
                }
                catch (Exception ex)
                {
                    s.promise.TrySetException(ex);
                }
            }, (function, promise, ct: cancellationToken));

            return promise.Task;
        }

        internal interface IWorkItem
        {
            void Execute();
        }

        private sealed class PooledStateWorkItem<TState> : IWorkItem, IZeroWorkItem
        {
            private const int MaxPoolSize = 1024;
            private static PooledStateWorkItem<TState>? s_fastItem;
            private static readonly PooledStateWorkItem<TState>?[] s_pool = new PooledStateWorkItem<TState>?[MaxPoolSize];
            private static int s_head;
            private static int s_lock;

            public Action<TState>? Action;
            public TState? State;
            public readonly Action InvokeAction;

            private PooledStateWorkItem()
            {
                InvokeAction = Execute;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static PooledStateWorkItem<TState> Rent(Action<TState> action, TState state)
            {
                var item = Interlocked.Exchange(ref s_fastItem, null);
                if (item == null && !TryPopPool(out item))
                {
                    item = new PooledStateWorkItem<TState>();
                }

                item!.Action = action;
                item.State = state;
                return item;
            }

            public void Execute()
            {
                var action = Action;
                var state = State!;
                Action = null;
                State = default;

                Return(this);
                action?.Invoke(state);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static void Return(PooledStateWorkItem<TState> item)
            {
                if (Interlocked.CompareExchange(ref s_fastItem, item, null) != null)
                {
                    TryPushPool(item);
                }
            }

            private static bool TryPopPool(out PooledStateWorkItem<TState>? item)
            {
                if (Volatile.Read(ref s_head) == 0)
                {
                    item = null;
                    return false;
                }

                var spinner = new SpinWait();
                while (Interlocked.CompareExchange(ref s_lock, 1, 0) != 0)
                {
                    spinner.SpinOnce();
                }

                int head = s_head - 1;
                if (head >= 0)
                {
                    item = s_pool[head];
                    s_pool[head] = null;
                    s_head = head;
                    Volatile.Write(ref s_lock, 0);
                    return true;
                }

                Volatile.Write(ref s_lock, 0);
                item = null;
                return false;
            }

            private static void TryPushPool(PooledStateWorkItem<TState> item)
            {
                var spinner = new SpinWait();
                while (Interlocked.CompareExchange(ref s_lock, 1, 0) != 0)
                {
                    spinner.SpinOnce();
                }

                int head = s_head;
                if ((uint)head < (uint)MaxPoolSize)
                {
                    s_pool[head] = item;
                    s_head = head + 1;
                }

                Volatile.Write(ref s_lock, 0);
            }
        }

        private void WorkerLoop(int workerIndex)
        {
            t_currentPool = this;
            t_currentWorkerIndex = workerIndex;

            var myDeque = _deques[workerIndex];
            var myExternal = _externalQueues[workerIndex];
            var token = _cts.Token;
            int stealCursor = (workerIndex + 1) % _workerCount;

            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (TryTakeWork(workerIndex, myDeque, myExternal, ref stealCursor, out var action))
                    {
                        Interlocked.Decrement(ref _pendingWork);
                        ExecuteActionSafely(action!);
                        continue;
                    }

                    // Brief cooperative spin to absorb fast burst arrivals without kernel parking.
                    bool foundDuringSpin = false;
                    for (int spin = 0; spin < 32; spin++)
                    {
                        if (token.IsCancellationRequested)
                            break;

                        Thread.SpinWait(4);
                        if (TryTakeWork(workerIndex, myDeque, myExternal, ref stealCursor, out action))
                        {
                            Interlocked.Decrement(ref _pendingWork);
                            ExecuteActionSafely(action!);
                            foundDuringSpin = true;
                            break;
                        }
                    }

                    if (foundDuringSpin || token.IsCancellationRequested)
                        continue;

                    // Park on monitor only when no pending work remains.
                    lock (_parkLock)
                    {
                        if (token.IsCancellationRequested || IsDisposed)
                            break;

                        Interlocked.Increment(ref _sleepingWorkers);
                        try
                        {
                            if (Volatile.Read(ref _pendingWork) <= 0 && !token.IsCancellationRequested && !IsDisposed)
                            {
                                Monitor.Wait(_parkLock);
                            }
                        }
                        finally
                        {
                            Interlocked.Decrement(ref _sleepingWorkers);
                        }
                    }
                }

                // Drain remaining local and external work items on shutdown.
                while (myDeque.TryPopBottom(out var remaining) || myExternal.TryDequeue(out remaining))
                {
                    Interlocked.Decrement(ref _pendingWork);
                    ExecuteActionSafely(remaining!);
                }
            }
            finally
            {
                t_currentPool = null;
                t_currentWorkerIndex = 0;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool TryTakeWork(
            int workerIndex,
            WorkStealingDeque<Action> myDeque,
            ConcurrentQueue<Action> myExternal,
            ref int stealCursor,
            out Action? action)
        {
            // 1. Own LIFO deque (hot cache locality)
            if (myDeque.TryPopBottom(out action))
                return true;

            // 2. Own external submission queue
            if (myExternal.TryDequeue(out action))
                return true;

            // 3. Work stealing from peer deques and external queues
            if (_workerCount > 1)
            {
                int start = stealCursor;
                for (int offset = 0; offset < _workerCount; offset++)
                {
                    int peerIndex = (start + offset) % _workerCount;
                    if (peerIndex == workerIndex)
                        continue;

                    if (_deques[peerIndex].TryStealTop(out action) ||
                        _externalQueues[peerIndex].TryDequeue(out action))
                    {
                        stealCursor = (peerIndex + 1) % _workerCount;
                        return true;
                    }
                }
            }

            action = null;
            return false;
        }

        private void ExecuteActionSafely(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                // Isolate the worker thread from the failure, but never discard the exception silently.
                ReportFault(ex);
            }
        }

        private void ReportFault(Exception ex)
        {
            var handler = WorkItemFaulted;
            if (handler == null)
            {
                System.Diagnostics.Trace.TraceError("[ZeroWorkStealingPool] Unobserved work item exception: " + ex);
                return;
            }

            try
            {
                handler(ex);
            }
            catch (Exception handlerEx)
            {
                System.Diagnostics.Trace.TraceError("[ZeroWorkStealingPool] WorkItemFaulted handler threw: " + handlerEx);
            }
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0)
                throw new ObjectDisposedException(nameof(ZeroWorkStealingPool));
        }

        /// <summary>
        /// Shuts down all worker threads gracefully.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            _cts.Cancel();

            lock (_parkLock)
            {
                Monitor.PulseAll(_parkLock);
            }

            for (int i = 0; i < _workerCount; i++)
            {
                if (!ReferenceEquals(Thread.CurrentThread, _workers[i]))
                {
                    _workers[i].Join(500);
                }
            }

            _cts.Dispose();
        }
    }
}
