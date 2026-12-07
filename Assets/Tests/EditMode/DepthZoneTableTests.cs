using System.Collections.Generic;
using EscapeFromDungeon.Generation;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class DepthZoneTableTests
    {
        private static DepthZoneTable Starter() => new DepthZoneTable(new List<FloorRange>
        {
            new FloorRange(100, 76),
            new FloorRange(75, 51),
            new FloorRange(50, 26),
            new FloorRange(25, 1)
        });

        [Test]
        public void IndexOf_FindsZone_IncludingBoundaries()
        {
            DepthZoneTable table = Starter();

            Assert.That(table.IndexOf(100), Is.EqualTo(0));
            Assert.That(table.IndexOf(76), Is.EqualTo(0));
            Assert.That(table.IndexOf(75), Is.EqualTo(1));
            Assert.That(table.IndexOf(26), Is.EqualTo(2));
            Assert.That(table.IndexOf(1), Is.EqualTo(3));
        }

        [Test]
        public void IndexOf_ReturnsMinusOne_OutsideEveryZone()
        {
            DepthZoneTable table = Starter();

            Assert.That(table.IndexOf(0), Is.EqualTo(-1));
            Assert.That(table.IndexOf(101), Is.EqualTo(-1));
        }

        [Test]
        public void Progress_GoesFromZeroAtEntryToOneAtLastFloor()
        {
            var range = new FloorRange(100, 76);

            Assert.That(range.Progress(100), Is.EqualTo(0f));
            Assert.That(range.Progress(88), Is.EqualTo(0.5f).Within(1e-5));
            Assert.That(range.Progress(76), Is.EqualTo(1f));
        }

        [Test]
        public void Progress_OfSingleFloorZone_IsZero()
        {
            Assert.That(new FloorRange(10, 10).Progress(10), Is.EqualTo(0f));
        }

        [Test]
        public void Ramp_RoundsToNearest()
        {
            Assert.That(DepthZoneTable.Ramp(6, 0f), Is.EqualTo(0));
            Assert.That(DepthZoneTable.Ramp(6, 0.5f), Is.EqualTo(3));
            Assert.That(DepthZoneTable.Ramp(3, 0.5f), Is.EqualTo(2));
            Assert.That(DepthZoneTable.Ramp(6, 1f), Is.EqualTo(6));
        }

        [Test]
        public void Validate_StarterZones_HaveNoProblems()
        {
            Assert.That(Starter().Validate(100, 1), Is.Empty);
        }

        [Test]
        public void Validate_ReportsGapsOverlapsAndInvertedRanges()
        {
            var table = new DepthZoneTable(new List<FloorRange>
            {
                new FloorRange(100, 70),
                new FloorRange(72, 41), // 72-70 overlap
                new FloorRange(30, 1), // 40-31 gap
                new FloorRange(5, 8) // inverted
            });

            List<string> problems = table.Validate(100, 1);

            Assert.That(problems, Has.Some.Contains("No zone covers floors 40-31"));
            Assert.That(problems, Has.Some.Contains("More than one zone covers floors 72-70"));
            Assert.That(problems, Has.Some.Contains("inverted"));
            Assert.That(problems.Count, Is.EqualTo(3));
        }

        [Test]
        public void Validate_ReportsSingleFloorGap()
        {
            var table = new DepthZoneTable(new List<FloorRange> { new FloorRange(100, 51), new FloorRange(49, 1) });

            Assert.That(table.Validate(100, 1), Is.EqualTo(new[] { "No zone covers floors 50." }));
        }
    }
}
