using System;
using System.Collections.Generic;

namespace MarbleRush.Features.Tracks
{
    /// <summary>
    /// Hands out Start Slots at random, never by join order (requirements §6).
    /// </summary>
    public sealed class SlotAllocator
    {
        readonly int _slotCount;
        readonly Random _random;
        readonly List<int> _free = new List<int>();

        public SlotAllocator(int slotCount, Random random)
        {
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            _slotCount = slotCount;
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Reset();
        }

        public int Available => _free.Count;

        /// <summary>Makes every slot free again.</summary>
        public void Reset()
        {
            _free.Clear();
            for (int i = 0; i < _slotCount; i++)
                _free.Add(i);
        }

        /// <summary>Takes a random free slot.</summary>
        public int Take()
        {
            if (_free.Count == 0)
                throw new InvalidOperationException("Every Start Slot is taken.");

            int index = _random.Next(_free.Count);
            int slot = _free[index];
            _free[index] = _free[_free.Count - 1];
            _free.RemoveAt(_free.Count - 1);
            return slot;
        }
    }
}
