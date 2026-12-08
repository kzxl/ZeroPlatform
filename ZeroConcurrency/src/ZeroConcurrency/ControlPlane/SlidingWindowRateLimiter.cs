using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroPlatform.Concurrency.RateLimiting
{
    /// <summary>
    /// Weighted sliding-window counter rate limiter with zero heap allocations on hot paths.
    /// Prevents fixed-window boundary burst doubling by weighting the prior window's count
    /// proportionally to the remaining overlap with the sliding window.
    /// </summary>
    public sealed class SlidingWindowRateLimiter
    {
        private const double MaxDelayMsPerIteration = 60_000.0;

        private readonly int _permitLimit;
        private readonly TimeSpan _window;
        private readonly long _windowTicks;

        private SpinLock _spinLock = new SpinLock(enableThreadOwnerTracking: false);
        private long _currentWindowStartTicks;
        private int _currentCount;
        private int _previousCount;

        /// <summary>
        /// Gets the maximum number of permits allowed per sliding window.
        /// </summary>
        public int PermitLimit => _permitLimit;

        /// <summary>
        /// Gets the sliding window duration.
        /// </summary>
        public TimeSpan Window => _window;

        /// <summary>
        /// Gets the current weighted request count across the active sliding window.
        /// </summary>
        public double EstimatedCurrentCount
        {
            get
            {
                bool lockTaken = false;
                try
                {
                    _spinLock.Enter(ref lockTaken);
                    return GetEffectiveCount(Stopwatch.GetTimestamp());
                }
                finally
                {
                    if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
                }
            }
        }

        /// <summary>
        /// Gets the approximate integer permits currently available.
        /// </summary>
        public int AvailablePermits
        {
            get
            {
                double remaining = _permitLimit - EstimatedCurrentCount;
                return remaining <= 0.0 ? 0 : (int)Math.Floor(remaining);
            }
        }

        /// <summary>
        /// Initializes a new instance of <see cref="SlidingWindowRateLimiter"/>.
        /// </summary>
        /// <param name="permitLimit">Maximum permits allowed within any window of length <paramref name="window"/>.</param>
        /// <param name="window">Duration of the sliding window (must be positive).</param>
        public SlidingWindowRateLimiter(int permitLimit, TimeSpan window)
        {
            if (permitLimit <= 0)
                throw new ArgumentOutOfRangeException(nameof(permitLimit), "Permit limit must be positive.");
            if (window <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(window), "Window duration must be positive.");

            long windowTicks = (long)Math.Round(window.TotalSeconds * Stopwatch.Frequency);
            if (windowTicks <= 0)
                windowTicks = 1;

            _permitLimit = permitLimit;
            _window = window;
            _windowTicks = windowTicks;
            _currentWindowStartTicks = Stopwatch.GetTimestamp();
        }

        /// <summary>
        /// Attempts to acquire <paramref name="permits"/> immediately without blocking.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryAcquire(int permits = 1)
        {
            if (permits <= 0)
                throw new ArgumentOutOfRangeException(nameof(permits), "Permits must be positive.");
            if (permits > _permitLimit)
                return false;

            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);

                double effective = GetEffectiveCount(Stopwatch.GetTimestamp());
                if (effective + permits <= _permitLimit + 1e-9)
                {
                    _currentCount += permits;
                    return true;
                }

                return false;
            }
            finally
            {
                if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
            }
        }

        /// <summary>
        /// Attempts to acquire <paramref name="permits"/> immediately without blocking,
        /// outputting the estimated wait duration until enough sliding-window capacity decays.
        /// </summary>
        public bool TryAcquire(int permits, out TimeSpan retryAfter)
        {
            if (permits <= 0 || permits > _permitLimit)
                throw new ArgumentOutOfRangeException(nameof(permits), $"Permits ({permits}) must be between 1 and permitLimit ({_permitLimit}).");

            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);

                long now = Stopwatch.GetTimestamp();
                double effective = GetEffectiveCount(now);
                if (effective + permits <= _permitLimit + 1e-9)
                {
                    _currentCount += permits;
                    retryAfter = TimeSpan.Zero;
                    return true;
                }

                long elapsed = Math.Max(0L, now - _currentWindowStartTicks);
                double waitTicks = ComputeRetryAfterTicks(permits, elapsed);
                double waitSeconds = waitTicks / Stopwatch.Frequency;
                retryAfter = TimeSpan.FromSeconds(Math.Max(0.0, waitSeconds));
                return false;
            }
            finally
            {
                if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
            }
        }

        /// <summary>
        /// Asynchronously waits until <paramref name="permits"/> can be acquired within the sliding window.
        /// Completes synchronously with zero allocation when capacity is available immediately.
        /// </summary>
        public async ValueTask AcquireAsync(int permits = 1, CancellationToken cancellationToken = default)
        {
            if (permits <= 0 || permits > _permitLimit)
                throw new ArgumentOutOfRangeException(nameof(permits), $"Permits ({permits}) must be between 1 and permitLimit ({_permitLimit}).");

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                double waitTicks;
                bool lockTaken = false;
                try
                {
                    _spinLock.Enter(ref lockTaken);

                    long now = Stopwatch.GetTimestamp();
                    double effective = GetEffectiveCount(now);
                    if (effective + permits <= _permitLimit + 1e-9)
                    {
                        _currentCount += permits;
                        return;
                    }

                    long elapsed = Math.Max(0L, now - _currentWindowStartTicks);
                    waitTicks = ComputeRetryAfterTicks(permits, elapsed);
                }
                finally
                {
                    if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
                }

                double rawMs = Math.Ceiling((waitTicks / Stopwatch.Frequency) * 1000.0);
                int delayMs = rawMs >= MaxDelayMsPerIteration
                    ? (int)MaxDelayMsPerIteration
                    : (rawMs < 1.0 ? 1 : (int)rawMs);

                await Task.Delay(delayMs, cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Resets both current and previous window counters to zero.
        /// </summary>
        public void Reset()
        {
            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);
                _currentWindowStartTicks = Stopwatch.GetTimestamp();
                _currentCount = 0;
                _previousCount = 0;
            }
            finally
            {
                if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private double GetEffectiveCount(long now)
        {
            long elapsed = now - _currentWindowStartTicks;
            if (elapsed <= 0)
            {
                return _currentCount + _previousCount;
            }

            if (elapsed >= _windowTicks)
            {
                long windowsPassed = elapsed / _windowTicks;
                if (windowsPassed == 1)
                {
                    _previousCount = _currentCount;
                    _currentCount = 0;
                    _currentWindowStartTicks += _windowTicks;
                }
                else
                {
                    _previousCount = 0;
                    _currentCount = 0;
                    _currentWindowStartTicks += windowsPassed * _windowTicks;
                }

                elapsed = now - _currentWindowStartTicks;
            }

            double overlapWeight = 1.0 - ((double)elapsed / _windowTicks);
            return _currentCount + (_previousCount * overlapWeight);
        }

        private double ComputeRetryAfterTicks(int permits, long elapsedInCurrentWindow)
        {
            int roomInCurrent = _permitLimit - _currentCount - permits;
            if (roomInCurrent >= 0)
            {
                if (_previousCount <= 0)
                    return 1.0;

                double targetElapsed = _windowTicks * (1.0 - ((double)roomInCurrent / _previousCount));
                double delta = targetElapsed - elapsedInCurrentWindow;
                return delta > 1.0 ? delta : 1.0;
            }

            // Current window alone already consumes too many permits; wait for roll into next window
            // plus enough decay of _currentCount (which becomes next _previousCount).
            long ticksToNextWindow = Math.Max(0L, _windowTicks - elapsedInCurrentWindow);
            int nextRoom = _permitLimit - permits;
            if (_currentCount <= 0 || nextRoom <= 0)
            {
                return ticksToNextWindow + _windowTicks;
            }

            double nextElapsed = _windowTicks * (1.0 - ((double)nextRoom / _currentCount));
            return ticksToNextWindow + Math.Max(0.0, nextElapsed);
        }
    }
}
