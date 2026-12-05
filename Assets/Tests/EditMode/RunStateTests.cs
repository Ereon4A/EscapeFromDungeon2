using System;
using EscapeFromDungeon.Run;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class RunStateTests
    {
        [Test]
        public void NewInstance_StartsAtStartingFloorWithEmptyInventory()
        {
            var state = new RunState();

            Assert.That(state.CurrentFloor, Is.EqualTo(RunState.StartingFloor));
            Assert.That(state.Batteries, Is.Zero);
            Assert.That(state.Adrenaline, Is.Zero);
            Assert.That(state.HasMap, Is.False);
            Assert.That(state.HasEscaped, Is.False);
        }

        [Test]
        public void StartNewRun_ResetsEverything()
        {
            var state = new RunState();
            state.Restore(5, 3, 2, true);

            state.StartNewRun();

            Assert.That(state.CurrentFloor, Is.EqualTo(RunState.StartingFloor));
            Assert.That(state.Batteries, Is.Zero);
            Assert.That(state.Adrenaline, Is.Zero);
            Assert.That(state.HasMap, Is.False);
        }

        [Test]
        public void DescendFloor_DecrementsFloorAndDropsMap()
        {
            var state = new RunState();
            state.GiveMap();
            state.AddBattery();

            state.DescendFloor();

            Assert.That(state.CurrentFloor, Is.EqualTo(RunState.StartingFloor - 1));
            Assert.That(state.HasMap, Is.False);
            Assert.That(state.Batteries, Is.EqualTo(1), "Items other than the map are kept");
        }

        [Test]
        public void DescendFloor_FromLastFloor_Escapes()
        {
            var state = new RunState();
            state.Restore(1, 0, 0, false);

            state.DescendFloor();

            Assert.That(state.HasEscaped, Is.True);
        }

        [Test]
        public void TryUseBattery_WithoutBatteries_ReturnsFalse()
        {
            var state = new RunState();

            Assert.That(state.TryUseBattery(), Is.False);
            Assert.That(state.Batteries, Is.Zero);
        }

        [Test]
        public void TryUseBattery_WithBattery_ConsumesOne()
        {
            var state = new RunState();
            state.AddBattery();
            state.AddBattery();

            Assert.That(state.TryUseBattery(), Is.True);
            Assert.That(state.Batteries, Is.EqualTo(1));
        }

        [Test]
        public void TryUseAdrenaline_WithoutAdrenaline_ReturnsFalse()
        {
            var state = new RunState();

            Assert.That(state.TryUseAdrenaline(), Is.False);
        }

        [Test]
        public void TryUseAdrenaline_WithAdrenaline_ConsumesOne()
        {
            var state = new RunState();
            state.AddAdrenaline();

            Assert.That(state.TryUseAdrenaline(), Is.True);
            Assert.That(state.Adrenaline, Is.Zero);
        }

        [Test]
        public void Restore_NegativeCounts_Throws()
        {
            var state = new RunState();

            Assert.Throws<ArgumentOutOfRangeException>(() => state.Restore(10, -1, 0, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => state.Restore(10, 0, -1, false));
        }
    }
}
