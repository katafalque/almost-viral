using System;
using System.Collections.Generic;

namespace Game.Presentation.Pooling
{
    /// <summary>
    /// Generic reference-type pool. Get/Release never allocate once prewarmed (the
    /// backing Stack only grows/shrinks its internal array on the initial prewarm).
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> _free;
        private readonly Func<T> _factory;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;
        private readonly int _hardCap;

        public int LiveCount { get; private set; }

        public ObjectPool(Func<T> factory, Action<T> onGet = null, Action<T> onRelease = null,
            int prewarm = 0, int hardCap = int.MaxValue)
        {
            _factory = factory;
            _onGet = onGet;
            _onRelease = onRelease;
            _hardCap = hardCap;
            _free = new Stack<T>(prewarm);

            for (int i = 0; i < prewarm; i++)
            {
                _free.Push(_factory());
            }
        }

        /// <summary>Returns false (and no item) if the hard cap of live items is reached.</summary>
        public bool TryGet(out T item)
        {
            if (LiveCount >= _hardCap)
            {
                item = null;
                return false;
            }

            item = _free.Count > 0 ? _free.Pop() : _factory();
            LiveCount++;
            _onGet?.Invoke(item);
            return true;
        }

        public void Release(T item)
        {
            if (item == null) return;
            _onRelease?.Invoke(item);
            _free.Push(item);
            if (LiveCount > 0) LiveCount--;
        }
    }
}
