using System.Collections.Generic;
using EscapeFromDungeon.Run;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class FloorSeedsTests
    {
        [Test]
        public void SameInput_GivesSameSeed()
        {
            Assert.That(FloorSeeds.For(42, 100), Is.EqualTo(FloorSeeds.For(42, 100)));
        }

        [Test]
        public void KnownValue_NeverChanges()
        {
            // Guards against accidental changes of the hash: saves and network peers rely on it.
            // If you change FloorSeeds on purpose, update this value and accept that old saves get new levels.
            Assert.That(FloorSeeds.For(0, 0), Is.EqualTo(0));
            Assert.That(FloorSeeds.For(12345, 100), Is.EqualTo(251313830));
        }

        [Test]
        public void EveryFloorOfARun_GetsADifferentSeed()
        {
            var seeds = new HashSet<int>();
            for (int floor = 1; floor <= 100; floor++)
            {
                seeds.Add(FloorSeeds.For(7, floor));
            }

            Assert.That(seeds.Count, Is.EqualTo(100));
        }

        [Test]
        public void DifferentRuns_GetDifferentSeedsForTheSameFloor()
        {
            Assert.That(FloorSeeds.For(1, 100), Is.Not.EqualTo(FloorSeeds.For(2, 100)));
        }
    }
}
