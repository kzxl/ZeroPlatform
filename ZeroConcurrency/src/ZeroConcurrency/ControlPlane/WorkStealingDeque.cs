using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace ZeroPlatform.Concurrency
{
    /// <summary>
    /// Lock-free Chase-Lev work-stealing deque (Lê et al., PPoPP 2013 weak-memory-model formulation).
    /// Supports single-owner LIFO <see cref="PushBottom"/> and <see cref="TryPopBottom"/> for cache locality,
    /// and multi-stealer FIFO <see cref="TryStealTop"/> for load balancing.
    /// </summary>
    /// <typeparam name="T">Reference element type.</typeparam>
    internal sealed class WorkStealingDeque<T> where T : class
    {
        private sealed class CircularArray
        {
            private readonly T?[] _slots;
            private readonly int _mask;

            public int Capacity => _slots.Length;

            public CircularArray(int capacityPowerOfTwo)
            {
                _slots = new T?[capacityPowerOfTwo];
                _mask = capacityPowerOfTwo - 1;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public T? Get(long index) => Volatile.Read(ref _slots[(int)(index & _mask)]);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Put(long index, T? value) => Volatile.Write(ref _slots[(int)(index & _mask)], value);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Clear(long index) => Volatile.Write(ref _slots[(int)(index & _mask)], null);

            public CircularArray Grow(long bottom, long top)
            {
                var next = new CircularArray(_slots.Length << 1);
                for (long i = top; i < bottom; i++)
                {
                    next.Put(i, Get(i));
                }
                return next;
            }
        }

        private CircularArray _array;
        private long _top;
        private long _bottom;

        public WorkStealingDeque(int initialCapacityPowerOfTwo = 64)
        {
            if (initialCapacityPowerOfTwo < 2 || (initialCapacityPowerOfTwo & (initialCapacityPowerOfTwo - 1)) != 0)
                throw new ArgumentException("Initial capacity must be a power of two.", nameof(initialCapacityPowerOfTwo));

            _array = new CircularArray(initialCapacityPowerOfTwo);
            _top = 0;
            _bottom = 0;
        }

        /// <summary>
        /// Approximate count of items currently in the deque.
        /// </summary>
        public int Count
        {
            get
            {
                long diff = Volatile.Read(ref _bottom) - Volatile.Read(ref _top);
                return diff <= 0 ? 0 : (int)diff;
            }
        }

        /// <summary>
        /// Pushes an item onto the bottom of the deque. Must only be called by the owning thread.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void PushBottom(T item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            long b = _bottom;
            long t = Volatile.Read(ref _top);
            CircularArray a = _array;

            if (b - t >= a.Capacity)
            {
                a = a.Grow(b, t);
                Volatile.Write(ref _array, a);
            }

            a.Put(b, item);
            Volatile.Write(ref _bottom, b + 1);
        }

        /// <summary>
        /// Pops an item from the bottom of the deque (LIFO). Must only be called by the owning thread.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryPopBottom(out T? item)
        {
            long b = _bottom - 1;
            CircularArray a = _array;

            // Full fence guarantees _bottom store is visible to stealers before reading _top.
            Interlocked.Exchange(ref _bottom, b);
            long t = Volatile.Read(ref _top);

            if (t <= b)
            {
                item = a.Get(b);
                if (t == b)
                {
                    // Last-element contention with concurrent stealers.
                    bool won = Interlocked.CompareExchange(ref _top, t + 1, t) == t;
                    if (won)
                    {
                        a.Clear(b);
                    }
                    else
                    {
                        item = null;
                    }

                    Volatile.Write(ref _bottom, b + 1);
                    return won;
                }

                a.Clear(b);
                return true;
            }

            Volatile.Write(ref _bottom, b + 1);
            item = null;
            return false;
        }

        /// <summary>
        /// Steals an item from the top of the deque (FIFO). Thread-safe for concurrent stealers.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryStealTop(out T? item)
        {
            long t = Volatile.Read(ref _top);
            Interlocked.MemoryBarrier();
            long b = Volatile.Read(ref _bottom);

            if (t < b)
            {
                CircularArray a = Volatile.Read(ref _array);
                T? candidate = a.Get(t);
                if (Interlocked.CompareExchange(ref _top, t + 1, t) == t)
                {
                    item = candidate;
                    return item != null;
                }
            }

            item = null;
            return false;
        }
    }
}
