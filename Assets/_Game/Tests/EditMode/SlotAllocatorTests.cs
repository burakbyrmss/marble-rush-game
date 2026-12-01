using System;
using System.Collections.Generic;
using System.Linq;
using MarbleRush.Features.Tracks;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §6: Start Slots are random, never by join order.</summary>
    public class SlotAllocatorTests
    {
        [Test]
        public void HandsOutEverySlotExactlyOnce()
        {
            var slots = new SlotAllocator(30, new Random(1));

            List<int> taken = Enumerable.Range(0, 30).Select(_ => slots.Take()).ToList();

            Assert.That(taken.OrderBy(s => s), Is.EqualTo(Enumerable.Range(0, 30)));
            Assert.That(slots.Available, Is.EqualTo(0));
        }

        [Test]
        public void TakingFromAFullTrack_Throws()
        {
            var slots = new SlotAllocator(1, new Random(1));
            slots.Take();

            Assert.Throws<InvalidOperationException>(() => slots.Take());
        }

        [Test]
        public void Reset_FreesEverySlot()
        {
            var slots = new SlotAllocator(5, new Random(1));
            slots.Take();
            slots.Take();

            slots.Reset();

            Assert.That(slots.Available, Is.EqualTo(5));
        }

        [Test]
        public void TheFirstJoinerDoesNotAlwaysGetTheSameSlot()
        {
            var random = new Random(7);
            var firstSlots = new HashSet<int>();

            for (int race = 0; race < 50; race++)
                firstSlots.Add(new SlotAllocator(30, random).Take());

            Assert.That(firstSlots.Count, Is.GreaterThan(10));
        }

        [Test]
        public void EverySlotIsAboutEquallyLikely()
        {
            var random = new Random(3);
            var counts = new int[10];
            const int Races = 10000;

            for (int race = 0; race < Races; race++)
                counts[new SlotAllocator(10, random).Take()]++;

            // Expected 1000 per slot; 4 standard deviations ≈ ±120.
            Assert.That(counts, Has.All.InRange(880, 1120));
        }
    }
}
