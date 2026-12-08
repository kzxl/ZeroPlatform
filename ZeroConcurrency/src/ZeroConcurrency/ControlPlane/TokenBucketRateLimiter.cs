using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroPlatform.Concurrency.RateLimiting
{
    /// <summary>
    /// Ultra-fast, zero-allocation token bucket rate limiter with microsecond timestamp precision.
    /// Thread-safe and lock-free/micro-spin based to maximize throughput under heavy concurrency.
    /// </summary>
    public sealed class TokenBucketRateLimiter
    {
        private const double MaxDelayMsPerIteration = 60_000.0;

        private readonly double _capacity;
        private readonly double _tokensPerSecond;
        private readonly double _tokensPerTick;

        private SpinLock _spinLock = new SpinLock(enableThreadOwnerTracking: false);
        private long _lastTimestamp;
        private double _availableTokens;

        /// <summary>
        /// Gets the maximum capacity (burst size) of the token bucket.
        /// </summary>
        public double Capacity => _capacity;

        /// <summary>
        /// Gets the sustained refill rate in tokens per second.
        /// </summary>
        public double TokensPerSecond => _tokensPerSecond;

        /// <summary>
        /// Initializes a new instance of <see cref="TokenBucketRateLimiter"/>.
        /// </summary>
        /// <param name="capacity">Maximum burst capacity (must be finite and greater than 0).</param>
        /// <param name="tokensPerSecond">Sustained rate of tokens replenished per second (must be finite and greater than 0).</param>
        /// <param name="initialTokens">Initial tokens in the bucket. If negative, defaults to full capacity.</param>
        public TokenBucketRateLimiter(double capacity, double tokensPerSecond, double initialTokens = -1)
        {
            if (double.IsNaN(capacity) || double.IsInfinity(capacity) || capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be finite and positive.");
            if (double.IsNaN(tokensPerSecond) || double.IsInfinity(tokensPerSecond) || tokensPerSecond <= 0)
                throw new ArgumentOutOfRangeException(nameof(tokensPerSecond), "Tokens per second must be finite and positive.");
            if (double.IsNaN(initialTokens) || double.IsInfinity(initialTokens))
                throw new ArgumentOutOfRangeException(nameof(initialTokens), "Initial tokens must be finite.");

            _capacity = capacity;
            _tokensPerSecond = tokensPerSecond;
            _tokensPerTick = tokensPerSecond / Stopwatch.Frequency;

            _availableTokens = initialTokens < 0 ? capacity : Math.Min(capacity, initialTokens);
            _lastTimestamp = Stopwatch.GetTimestamp();
        }

        /// <summary>
        /// Gets the currently available tokens, accounting for elapsed time up to now.
        /// </summary>
        public double AvailableTokens
        {
            get
            {
                bool lockTaken = false;
                try
                {
                    _spinLock.Enter(ref lockTaken);
                    ReplenishTokens(Stopwatch.GetTimestamp());
                    return _availableTokens;
                }
                finally
                {
                    if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
                }
            }
        }

        /// <summary>
        /// Attempts to acquire the specified number of tokens immediately without blocking.
        /// Returns true if tokens were acquired; false if insufficient tokens are available.
        /// Zero managed allocation.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryAcquire(double tokens = 1.0)
        {
            ValidatePositiveFiniteTokens(tokens);

            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);

                ReplenishTokens(Stopwatch.GetTimestamp());

                if (_availableTokens >= tokens)
                {
                    _availableTokens -= tokens;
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
        /// Attempts to acquire the specified number of tokens immediately without blocking,
        /// outputting the estimated wait duration when insufficient tokens are available.
        /// </summary>
        public bool TryAcquire(double tokens, out TimeSpan retryAfter)
        {
            ValidatePositiveFiniteTokens(tokens);
            if (tokens > _capacity)
                throw new ArgumentOutOfRangeException(nameof(tokens), "Requested tokens exceed total bucket capacity.");

            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);

                ReplenishTokens(Stopwatch.GetTimestamp());

                if (_availableTokens >= tokens)
                {
                    _availableTokens -= tokens;
                    retryAfter = TimeSpan.Zero;
                    return true;
                }

                double deficit = tokens - _availableTokens;
                double retrySeconds = deficit / _tokensPerSecond;
                double maxSeconds = TimeSpan.MaxValue.TotalSeconds - 1.0;
                retryAfter = retrySeconds >= maxSeconds
                    ? TimeSpan.MaxValue
                    : TimeSpan.FromSeconds(Math.Max(0.0, retrySeconds));
                return false;
            }
            finally
            {
                if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
            }
        }

        /// <summary>
        /// Asynchronously waits until the requested tokens are available and acquires them.
        /// If tokens are available immediately, completes synchronously with zero heap allocation.
        /// </summary>
        public async ValueTask AcquireAsync(double tokens = 1.0, CancellationToken cancellationToken = default)
        {
            ValidatePositiveFiniteTokens(tokens);
            if (tokens > _capacity)
                throw new ArgumentOutOfRangeException(nameof(tokens), "Requested tokens exceed total bucket capacity.");

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                double delaySeconds;
                bool lockTaken = false;

                try
                {
                    _spinLock.Enter(ref lockTaken);

                    ReplenishTokens(Stopwatch.GetTimestamp());

                    if (_availableTokens >= tokens)
                    {
                        _availableTokens -= tokens;
                        return;
                    }

                    double deficit = tokens - _availableTokens;
                    delaySeconds = deficit / _tokensPerSecond;
                }
                finally
                {
                    if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
                }

                double rawMs = Math.Ceiling(delaySeconds * 1000.0);
                int delayMs = rawMs >= MaxDelayMsPerIteration
                    ? (int)MaxDelayMsPerIteration
                    : (rawMs < 1.0 ? 1 : (int)rawMs);

                await Task.Delay(delayMs, cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Resets the bucket to a specific token level or full capacity.
        /// </summary>
        public void Reset(double? newTokens = null)
        {
            if (newTokens.HasValue && (double.IsNaN(newTokens.Value) || double.IsInfinity(newTokens.Value)))
                throw new ArgumentOutOfRangeException(nameof(newTokens), "Token count must be finite.");

            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);
                _lastTimestamp = Stopwatch.GetTimestamp();
                _availableTokens = newTokens.HasValue ? Math.Min(_capacity, Math.Max(0, newTokens.Value)) : _capacity;
            }
            finally
            {
                if (lockTaken) _spinLock.Exit(useMemoryBarrier: true);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ValidatePositiveFiniteTokens(double tokens)
        {
            if (double.IsNaN(tokens) || double.IsInfinity(tokens) || tokens <= 0)
                throw new ArgumentOutOfRangeException(nameof(tokens), "Tokens must be finite and positive.");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ReplenishTokens(long now)
        {
            long elapsedTicks = now - _lastTimestamp;
            if (elapsedTicks > 0)
            {
                double replenished = elapsedTicks * _tokensPerTick;
                _availableTokens = Math.Min(_capacity, _availableTokens + replenished);
                _lastTimestamp = now;
            }
        }
    }
}
