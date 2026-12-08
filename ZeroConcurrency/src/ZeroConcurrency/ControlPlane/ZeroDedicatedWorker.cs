using System;
using System.Diagnostics;
using System.Threading;

namespace ZeroPlatform.Concurrency
{
    /// <summary>
    /// Dedicated background worker operating on an isolated OS thread, optimized for hard real-time and streaming loops.
    /// Equipped with an adaptive backoff strategy (Spin -> Yield -> Sleep) to achieve sub-microsecond latency without saturating CPU when idle.
    /// </summary>
    public sealed class ZeroDedicatedWorker : IDisposable
    {
        private const int StateCreated = 0;
        private const int StateRunning = 1;
        private const int StateStopping = 2;
        private const int StateStopped = 3;
        private const int StateDisposed = 4;

        private readonly Thread _thread;
        private readonly Func<bool> _workLoop;
        private int _state;

        /// <summary>
        /// Raised when the worker loop delegate throws an unhandled exception.
        /// Without a subscriber, the error is written to <see cref="Trace"/>.
        /// </summary>
        public event Action<Exception>? WorkItemFaulted;

        /// <summary>
        /// Initializes a new instance of the <see cref="ZeroDedicatedWorker"/> class.
        /// </summary>
        /// <param name="name">Descriptive thread identifier for profiling and diagnostics.</param>
        /// <param name="workLoop">Work loop function. Returns <c>true</c> when work was processed; <c>false</c> when idle (triggers backoff).</param>
        /// <param name="priority">OS thread priority (defaults to <see cref="ThreadPriority.AboveNormal"/> for real-time telemetry).</param>
        public ZeroDedicatedWorker(string name, Func<bool> workLoop, ThreadPriority priority = ThreadPriority.AboveNormal)
        {
            _workLoop = workLoop ?? throw new ArgumentNullException(nameof(workLoop));

            _thread = new Thread(RunLoop)
            {
                Name = name,
                IsBackground = true,
                Priority = priority
            };
        }

        /// <summary>
        /// Gets a value indicating whether the worker thread is actively running.
        /// </summary>
        public bool IsRunning => Volatile.Read(ref _state) == StateRunning;

        /// <summary>
        /// Starts the dedicated worker thread.
        /// </summary>
        public void Start()
        {
            int previous = Interlocked.CompareExchange(ref _state, StateRunning, StateCreated);
            if (previous == StateCreated)
            {
                _thread.Start();
                return;
            }

            if (previous == StateDisposed)
                throw new ObjectDisposedException(nameof(ZeroDedicatedWorker));

            if (previous == StateRunning)
                return;

            throw new InvalidOperationException("Cannot restart a ZeroDedicatedWorker once stopped.");
        }

        /// <summary>
        /// Requests worker termination and waits for the thread to exit cleanly.
        /// Safe to call from within the worker thread itself (requests stop without self-join deadlock).
        /// </summary>
        /// <param name="timeoutMs">Maximum milliseconds to wait for thread join.</param>
        /// <returns><c>true</c> if the thread exited cleanly (or stop was requested from inside the worker); otherwise <c>false</c>.</returns>
        public bool Stop(int timeoutMs = 2000)
        {
            while (true)
            {
                int current = Volatile.Read(ref _state);
                if (current == StateCreated || current == StateStopped || current == StateDisposed)
                    return true;

                if (current == StateStopping)
                    break;

                if (Interlocked.CompareExchange(ref _state, StateStopping, StateRunning) == StateRunning)
                    break;
            }

            if (ReferenceEquals(Thread.CurrentThread, _thread))
                return true;

            return _thread.Join(timeoutMs);
        }

        private void RunLoop()
        {
            try
            {
                SpinWait spinner = default;
                while (Volatile.Read(ref _state) == StateRunning)
                {
                    bool hasWork = _workLoop();
                    if (hasWork)
                    {
                        spinner.Reset();
                    }
                    else
                    {
                        // Adaptive backoff: lightweight spin -> yield -> sleep 1ms
                        spinner.SpinOnce();
                    }
                }
            }
            catch (Exception ex)
            {
                ReportFault(ex);
            }
            finally
            {
                while (true)
                {
                    int current = Volatile.Read(ref _state);
                    if (current == StateDisposed)
                        break;
                    if (Interlocked.CompareExchange(ref _state, StateStopped, current) == current)
                        break;
                }
            }
        }

        private void ReportFault(Exception ex)
        {
            var handler = WorkItemFaulted;
            if (handler == null)
            {
                Trace.TraceError($"[ZeroDedicatedWorker Error in {_thread.Name}]: {ex}");
                return;
            }

            try
            {
                handler(ex);
            }
            catch (Exception handlerEx)
            {
                Trace.TraceError($"[ZeroDedicatedWorker] WorkItemFaulted handler threw: {handlerEx}");
            }
        }

        /// <summary>
        /// Releases all resources used by the worker.
        /// </summary>
        public void Dispose()
        {
            int previous = Interlocked.Exchange(ref _state, StateDisposed);
            if (previous == StateDisposed)
                return;

            if ((previous == StateRunning || previous == StateStopping) && !ReferenceEquals(Thread.CurrentThread, _thread))
            {
                _thread.Join(2000);
            }
        }
    }
}
