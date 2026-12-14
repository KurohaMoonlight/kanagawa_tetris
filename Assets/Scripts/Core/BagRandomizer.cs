using System;
using System.Collections.Generic;

namespace KanagawaTetris.Core
{
    /// <summary>
    /// Standard 7-bag Tetris randomizer with lookahead support for Next Queue UI.
    /// </summary>
    public class BagRandomizer
    {
        private readonly Queue<TetrominoType> _queue = new();
        private readonly List<TetrominoType> _scratchBag = new(7);
        private readonly Random _rng;

        public BagRandomizer(int? seed = null)
        {
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
            EnsureQueueSize(7);
        }

        public TetrominoType Next()
        {
            EnsureQueueSize(7);
            TetrominoType next = _queue.Dequeue();
            EnsureQueueSize(7);
            return next;
        }

        public void PeekNext(IList<TetrominoType> results, int count)
        {
            EnsureQueueSize(count);
            results.Clear();
            int i = 0;
            foreach (var item in _queue)
            {
                if (i >= count) break;
                results.Add(item);
                i++;
            }
        }

        public void Reset()
        {
            _queue.Clear();
            EnsureQueueSize(7);
        }

        private void EnsureQueueSize(int minCount)
        {
            while (_queue.Count < minCount)
            {
                RefillBag();
            }
        }

        private void RefillBag()
        {
            _scratchBag.Clear();
            _scratchBag.AddRange(TetrominoData.AllTypes);

            for (int i = _scratchBag.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (_scratchBag[i], _scratchBag[j]) = (_scratchBag[j], _scratchBag[i]);
            }

            for (int i = 0; i < _scratchBag.Count; i++)
            {
                _queue.Enqueue(_scratchBag[i]);
            }
        }
    }
}
