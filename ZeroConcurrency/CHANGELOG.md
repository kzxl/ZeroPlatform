# Changelog

All notable changes to `ZeroConcurrency` are documented in this file.

`ZeroConcurrency` is versioned independently via `ConcurrencyVersion` in `Directory.Build.props`; releases are published with the `concurrency-v<VersionPrefix>` tag.

## Unreleased


- Added `net10.0` target framework.
- Enabled `IsTrimmable` and `IsAotCompatible` on `net8.0+`.
## 3.1.0 — 2026-12-14

### Added
- `ZeroAsyncLock`: zero-allocation fast-path async mutual exclusion lock with FIFO waiter fairness, token-guarded `Releaser`, and cancellation safety.
- `ZeroAsyncSemaphore`: zero-allocation fast-path bounded async semaphore with FIFO fairness, finite timeout support, and zero OS handles.
- `SlidingWindowRateLimiter`: weighted sliding-window counter rate limiter preventing fixed-window boundary burst doubling.
- `DisruptorRing<T>`: additive `Next(CancellationToken)`, `TryNext(out long)`, `Next(int count, CancellationToken)`, and `Publish(long low, long high)` batch/cancellation-safe APIs.
- `ZeroWorkStealingPool`: additive `ExecuteAsync(Action, CancellationToken)` and `ExecuteAsync<T>(Func<T>, CancellationToken)` overloads.
- `TokenBucketRateLimiter`: `TryAcquire(double tokens, out TimeSpan retryAfter)` overload.
- `ZeroDedicatedWorker`: `WorkItemFaulted` event and `Trace` error fallback.
- `ZeroMmfMpmcQueue`: `TryRecoverAbandonedSlots(TimeSpan leaseTimeout)` and `RecoveredSlotCount` for cross-process producer/consumer crash recovery.

### Changed & Fixed
- `ZeroMpmcRingBuffer<T>` & `ZeroMpmcRingBuffer64<T>`: eliminated L1 cache-line false sharing via bijective cache-line strided index permutation (`MapIndex`) and spin backoff on contention; aligned `ZeroMpmcRingBuffer64<T>.IsEmpty` with modular difference semantics.
- `ZeroWorkStealingPool`: replaced per-worker `ConcurrentQueue` + `WaitOne(10)` kernel polling with Chase-Lev lock-free work-stealing deques (`WorkStealingDeque<T>`), worker-local LIFO submission affinity, and event-driven monitor parking.
- `ZeroMmfMpmcQueue`: prevented permanent slot deadlock when `TryDequeue` receives an undersized destination buffer; fixed `Clear()` 32-byte truncation bug; enforced header capacity/slot-size validation on reopen.
- `ZeroPromise` / `ZeroChannel` / `AsyncManualResetEvent` / `AsyncAutoResetEvent`: bounded promise pools to 4096 entries, preserved caller `CancellationToken` on `OperationCanceledException`, synchronized `AsyncManualResetEvent.Set`/`Reset`, and honored `CancellationToken` in `ZeroChannel.WaitToReadAsync`.
- `TokenBucketRateLimiter`: rejected `NaN`/`Infinity` inputs, enabled memory barriers on `SpinLock.Exit`, and clamped `AcquireAsync` delay durations safely.
- `ZeroDedicatedWorker`: synchronized lifecycle state transitions atomically and guarded `Stop` against self-join deadlocks.
- `ZeroNativeRingBuffer`: used `Interlocked.Exchange` when freeing slots during `Dispose`.
- Build quality gates: enabled XML documentation generation, `.snupkg` symbols, SourceLink, `IsTrimmable`, and `IsAotCompatible` on `net8.0`.
