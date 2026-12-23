using System.Collections.Generic;
using System.Linq;
using System.Text;
using EscapeFromDungeon.Generation;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class MazeGatesTests
    {
        private const int SeedsToCheck = 40;
        private const int ShiftsToCheck = 300;

        private static LevelLayout Generate(int seed) =>
            new LevelGenerator().Generate(seed, new GenerationSettings { Templates = StarterRoomTemplates.CreateAll() });

        private static MazeGates Gates(LevelLayout layout, int seed) => new MazeGates(layout, seed, new GateSettings());

        [Test]
        public void Gates_AreNeverBridges()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                foreach (Gate gate in Gates(layout, seed).Gates)
                {
                    Assert.That(ConnectedWithout(layout, new HashSet<int> { gate.Connection }), Is.True,
                        $"seed {seed}: gate {gate.Index} is the only way somewhere");
                }
            }
        }

        [Test]
        public void MostFloors_HaveGates_AndSomeStartClosed()
        {
            int withGates = 0;
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                MazeGates gates = Gates(layout, seed);
                if (gates.Gates.Count == 0) continue;

                withGates++;
                Assert.That(gates.EveryRoomReachable(), Is.True, $"seed {seed}");
                Assert.That(gates.Gates.Any(g => !gates.IsOpen(g.Index)), Is.True, $"seed {seed}: nothing starts closed");
            }

            Assert.That(withGates, Is.GreaterThanOrEqualTo(SeedsToCheck * 9 / 10));
        }

        [Test]
        public void ManyShifts_NeverLockAnyRoomAway()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                MazeGates gates = Gates(layout, seed);

                for (int shift = 0; shift < ShiftsToCheck; shift++)
                {
                    gates.Apply(gates.PlanShift(shift));
                    Assert.That(gates.EveryRoomReachable(), Is.True, $"seed {seed}, shift {shift}");

                    var closed = new HashSet<int>(gates.Gates.Where(g => !gates.IsOpen(g.Index)).Select(g => g.Connection));
                    Assert.That(ConnectedWithout(layout, closed), Is.True, $"seed {seed}, shift {shift}");
                }
            }
        }

        [Test]
        public void Shifts_KeepTheNumberOfClosedGates()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                LevelLayout layout = Generate(seed);
                MazeGates gates = Gates(layout, seed);

                for (int shift = 0; shift < 50; shift++)
                {
                    int closedBefore = gates.Gates.Count(g => !gates.IsOpen(g.Index));
                    IReadOnlyList<GateChange> changes = gates.PlanShift(shift);
                    gates.Apply(changes);

                    // A full shift is one gate opening and one closing
                    if (changes.Count(c => c.Open) == 1 && changes.Count(c => !c.Open) == 1)
                        Assert.That(gates.Gates.Count(g => !gates.IsOpen(g.Index)), Is.EqualTo(closedBefore), $"seed {seed}, shift {shift}");
                }
            }
        }

        [Test]
        public void EveryGate_MovesSooner_OrLater()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                MazeGates gates = Gates(layout, seed);
                var moved = new HashSet<int>();

                for (int shift = 0; shift < ShiftsToCheck; shift++)
                {
                    IReadOnlyList<GateChange> changes = gates.PlanShift(shift);
                    foreach (GateChange change in changes) moved.Add(change.Gate);
                    gates.Apply(changes);
                }

                Assert.That(moved.Count, Is.EqualTo(gates.Gates.Count), $"seed {seed}: a gate never moved");
            }
        }

        [Test]
        public void SameSeed_GivesTheSameShifts()
        {
            LevelLayout layout = Generate(12);

            Assert.That(History(layout, 12), Is.EqualTo(History(layout, 12)));
            Assert.That(History(layout, 12), Is.Not.EqualTo(History(layout, 13)));
        }

        [Test]
        public void VetoedGate_IsNeverClosed()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                LevelLayout layout = Generate(seed);
                MazeGates gates = Gates(layout, seed);
                if (gates.Gates.Count == 0) continue;

                const int occupied = 0;
                for (int shift = 0; shift < 100; shift++)
                {
                    IReadOnlyList<GateChange> changes = gates.PlanShift(shift, gate => gate != occupied);
                    Assert.That(changes.Any(c => c.Gate == occupied && !c.Open), Is.False, $"seed {seed}, shift {shift}");
                    gates.Apply(changes);
                }
            }
        }

        private static string History(LevelLayout layout, int seed)
        {
            MazeGates gates = Gates(layout, seed);
            var text = new StringBuilder();
            for (int shift = 0; shift < 30; shift++)
            {
                IReadOnlyList<GateChange> changes = gates.PlanShift(shift);
                foreach (GateChange change in changes) text.Append(change).Append(';');
                gates.Apply(changes);
            }
            return text.ToString();
        }

        [Test]
        public void Restore_JoiningMidFloor_MatchesTheHostAndStaysInStep()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                MazeGates host = Gates(Generate(seed), seed);
                for (int shift = 0; shift < 5; shift++) host.Apply(host.PlanShift(shift));

                MazeGates client = Gates(Generate(seed), seed);
                client.Restore(host.Snapshot());
                Assert.That(client.Snapshot(), Is.EqualTo(host.Snapshot()), $"seed {seed}: right after joining");

                IReadOnlyList<GateChange> changes = host.PlanShift(5);
                host.Apply(changes);
                client.Apply(changes);
                Assert.That(client.Snapshot(), Is.EqualTo(host.Snapshot()), $"seed {seed}: after the next shift");
            }
        }

        [Test]
        public void Snapshot_IsACopy()
        {
            MazeGates gates = Gates(Generate(1), 1);
            bool[] before = gates.Snapshot();
            Assume.That(before, Is.Not.Empty);

            bool[] changed = gates.Snapshot();
            changed[0] = !changed[0];

            Assert.That(gates.Snapshot(), Is.EqualTo(before));
        }

        [Test]
        public void Restore_WrongGateCount_Throws()
        {
            MazeGates gates = Gates(Generate(1), 1);

            Assert.Throws<System.ArgumentException>(() => gates.Restore(new bool[gates.Gates.Count + 1]));
        }

        /// <summary>Independent check: are all rooms reachable when these connections are shut?</summary>
        private static bool ConnectedWithout(LevelLayout layout, HashSet<int> shut)
        {
            var neighbours = new List<int>[layout.Rooms.Count];
            for (int i = 0; i < neighbours.Length; i++) neighbours[i] = new List<int>();
            for (int c = 0; c < layout.Connections.Count; c++)
            {
                if (shut.Contains(c)) continue;
                neighbours[layout.Connections[c].RoomA].Add(layout.Connections[c].RoomB);
                neighbours[layout.Connections[c].RoomB].Add(layout.Connections[c].RoomA);
            }

            var seen = new HashSet<int> { layout.StartRoom };
            var queue = new Queue<int>();
            queue.Enqueue(layout.StartRoom);
            while (queue.Count > 0)
            {
                foreach (int next in neighbours[queue.Dequeue()])
                {
                    if (seen.Add(next)) queue.Enqueue(next);
                }
            }
            return seen.Count == layout.Rooms.Count;
        }
    }
}
