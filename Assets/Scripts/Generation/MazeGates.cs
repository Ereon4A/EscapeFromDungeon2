using System;
using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    public sealed class GateSettings
    {
        /// <summary>How many passages become gates (fewer if the floor has fewer passages on loops).</summary>
        public int GateCount { get; set; } = 6;

        /// <summary>Share of the gates that start closed, as far as every room stays reachable.</summary>
        public float InitiallyClosedShare { get; set; } = 0.5f;
    }

    /// <summary>A passage between two rooms that can close and open.</summary>
    public readonly struct Gate
    {
        public readonly int Index;

        /// <summary>Index into LevelLayout.Connections.</summary>
        public readonly int Connection;

        public readonly int RoomA;
        public readonly int RoomB;

        /// <summary>The two neighbouring doorway cells; the gate stands on the edge between them.</summary>
        public readonly Cell DoorA;
        public readonly Cell DoorB;

        public Gate(int index, int connection, RoomConnection link)
        {
            Index = index;
            Connection = connection;
            RoomA = link.RoomA;
            RoomB = link.RoomB;
            DoorA = link.DoorA;
            DoorB = link.DoorB;
        }
    }

    public readonly struct GateChange
    {
        public readonly int Gate;
        public readonly bool Open;

        public GateChange(int gate, bool open)
        {
            Gate = gate;
            Open = open;
        }

        public override string ToString() => $"gate {Gate} {(Open ? "opens" : "closes")}";
    }

    /// <summary>
    /// The shifting part of a floor: passages on loops that open and close over time.
    /// Rule that is never broken: every room stays reachable, so no one gets locked in
    /// and the exit can always be reached. Bridges (passages whose loss would cut the floor
    /// in two) are therefore never gates.
    ///
    /// Plain C#, deterministic from the seed: on the network the server plans a shift and
    /// sends only the resulting changes.
    /// </summary>
    public sealed class MazeGates
    {
        private readonly LevelLayout _layout;
        private readonly int _seed;
        private readonly bool[] _open;
        private readonly Dictionary<int, int> _gateByConnection = new Dictionary<int, int>();

        public IReadOnlyList<Gate> Gates { get; }

        public MazeGates(LevelLayout layout, int seed, GateSettings settings)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            _seed = seed;

            var random = new Random(unchecked(seed * 486187739 + 7919));
            var gates = new List<Gate>();
            foreach (int connection in PickGateConnections(layout, settings.GateCount, random))
            {
                _gateByConnection[connection] = gates.Count;
                gates.Add(new Gate(gates.Count, connection, layout.Connections[connection]));
            }

            Gates = gates;
            _open = new bool[gates.Count];
            for (int i = 0; i < _open.Length; i++) _open[i] = true;

            CloseInitialGates(settings.InitiallyClosedShare, random);
        }

        public bool IsOpen(int gate) => _open[gate];

        /// <summary>True when every room can be reached from the start room through open passages.</summary>
        public bool EveryRoomReachable() => CountReachable(closedConnection: -1) == _layout.Rooms.Count;

        /// <summary>
        /// Decides shift number <paramref name="shiftIndex"/>: one closed gate opens and one open gate
        /// closes, chosen at random from the seed, never breaking reachability.
        /// <paramref name="canClose"/> lets the caller veto gates that someone is standing in.
        /// Does not change state; pass the result to <see cref="Apply"/>.
        /// </summary>
        public IReadOnlyList<GateChange> PlanShift(int shiftIndex, Func<int, bool> canClose = null)
        {
            var changes = new List<GateChange>();
            if (Gates.Count == 0) return changes;

            var random = new Random(ShiftSeed(shiftIndex));
            var open = new List<int>();
            var closed = new List<int>();
            for (int i = 0; i < Gates.Count; i++) (_open[i] ? open : closed).Add(i);
            Shuffle(open, random);
            Shuffle(closed, random);

            // Opening never cuts anything off, so open first and test closings with it already open
            var state = (bool[])_open.Clone();
            if (closed.Count > 0)
            {
                int opening = closed[0];
                state[opening] = true;
                changes.Add(new GateChange(opening, true));
            }

            foreach (int gate in open)
            {
                if (canClose != null && !canClose(gate)) continue;

                state[gate] = false;
                if (CountReachable(state) == _layout.Rooms.Count)
                {
                    changes.Add(new GateChange(gate, false));
                    break;
                }
                state[gate] = true;
            }

            return changes;
        }

        public void Apply(IReadOnlyList<GateChange> changes)
        {
            foreach (GateChange change in changes) _open[change.Gate] = change.Open;
        }

        /// <summary>Which gates are open right now, by gate index. Sent to players who join mid-floor.</summary>
        public bool[] Snapshot() => (bool[])_open.Clone();

        /// <summary>Takes over a <see cref="Snapshot"/> of the same floor made on another machine.</summary>
        public void Restore(bool[] open)
        {
            if (open == null) throw new ArgumentNullException(nameof(open));
            if (open.Length != _open.Length)
            {
                throw new ArgumentException($"Expected {_open.Length} gates but got {open.Length}: " +
                                            "the floors are not the same.", nameof(open));
            }

            Array.Copy(open, _open, _open.Length);
        }

        private int ShiftSeed(int shiftIndex)
        {
            unchecked
            {
                uint h = (uint)_seed * 0x9E3779B1u ^ (uint)shiftIndex * 0x85EBCA77u;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                return (int)h;
            }
        }

        private void CloseInitialGates(float share, Random random)
        {
            share = Math.Max(0f, Math.Min(1f, share));
            int wanted = (int)Math.Round(share * Gates.Count, MidpointRounding.AwayFromZero);
            if (share > 0f && Gates.Count > 0) wanted = Math.Max(1, wanted); // a single gate still gets to start closed
            var order = new List<int>();
            for (int i = 0; i < Gates.Count; i++) order.Add(i);
            Shuffle(order, random);

            int closedCount = 0;
            foreach (int gate in order)
            {
                if (closedCount >= wanted) break;

                _open[gate] = false;
                if (CountReachable(_open) == _layout.Rooms.Count) closedCount++;
                else _open[gate] = true;
            }
        }

        private int CountReachable(bool[] gateOpen) => CountReachable(-1, gateOpen);

        private int CountReachable(int closedConnection, bool[] gateOpen = null)
        {
            gateOpen = gateOpen ?? _open;
            var neighbours = Neighbours(_layout, connection =>
                connection != closedConnection &&
                (!_gateByConnection.TryGetValue(connection, out int gate) || gateOpen[gate]));

            var seen = new bool[_layout.Rooms.Count];
            var queue = new Queue<int>();
            seen[_layout.StartRoom] = true;
            queue.Enqueue(_layout.StartRoom);
            int count = 1;

            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                foreach (int next in neighbours[room])
                {
                    if (seen[next]) continue;
                    seen[next] = true;
                    count++;
                    queue.Enqueue(next);
                }
            }

            return count;
        }

        private static List<int>[] Neighbours(LevelLayout layout, Func<int, bool> usable)
        {
            var neighbours = new List<int>[layout.Rooms.Count];
            for (int i = 0; i < neighbours.Length; i++) neighbours[i] = new List<int>();

            for (int c = 0; c < layout.Connections.Count; c++)
            {
                if (!usable(c)) continue;
                RoomConnection link = layout.Connections[c];
                neighbours[link.RoomA].Add(link.RoomB);
                neighbours[link.RoomB].Add(link.RoomA);
            }

            return neighbours;
        }

        /// <summary>
        /// Passages that lie on a loop (not bridges), loop corridors first, then in random order.
        /// </summary>
        private static List<int> PickGateConnections(LevelLayout layout, int count, Random random)
        {
            bool[] bridge = FindBridges(layout);

            var loopSide = new List<int>();
            var other = new List<int>();
            for (int c = 0; c < layout.Connections.Count; c++)
            {
                if (bridge[c]) continue;
                RoomConnection link = layout.Connections[c];
                bool touchesLoop = IsLoopCorridor(layout.Rooms[link.RoomA]) || IsLoopCorridor(layout.Rooms[link.RoomB]);
                (touchesLoop ? loopSide : other).Add(c);
            }

            Shuffle(loopSide, random);
            Shuffle(other, random);

            var picked = new List<int>();
            foreach (int c in loopSide)
            {
                if (picked.Count < count) picked.Add(c);
            }
            foreach (int c in other)
            {
                if (picked.Count < count) picked.Add(c);
            }

            picked.Sort(); // gate indices follow connection order, independent of the shuffle
            return picked;
        }

        private static bool IsLoopCorridor(PlacedRoom room) =>
            room.Template.Name.StartsWith(LevelGenerator.LoopCorridorPrefix, StringComparison.Ordinal);

        /// <summary>Tarjan's bridge search over connections (iterative, edges by index).</summary>
        private static bool[] FindBridges(LevelLayout layout)
        {
            int rooms = layout.Rooms.Count;
            var edges = new List<(int to, int connection)>[rooms];
            for (int i = 0; i < rooms; i++) edges[i] = new List<(int, int)>();
            for (int c = 0; c < layout.Connections.Count; c++)
            {
                RoomConnection link = layout.Connections[c];
                edges[link.RoomA].Add((link.RoomB, c));
                edges[link.RoomB].Add((link.RoomA, c));
            }

            var bridge = new bool[layout.Connections.Count];
            var order = new int[rooms];
            var low = new int[rooms];
            for (int i = 0; i < rooms; i++) order[i] = -1;
            int time = 0;

            for (int start = 0; start < rooms; start++)
            {
                if (order[start] >= 0) continue;

                var stack = new Stack<(int room, int viaConnection, int nextEdge)>();
                order[start] = low[start] = time++;
                stack.Push((start, -1, 0));

                while (stack.Count > 0)
                {
                    (int room, int via, int nextEdge) = stack.Pop();
                    if (nextEdge < edges[room].Count)
                    {
                        stack.Push((room, via, nextEdge + 1));
                        (int to, int connection) = edges[room][nextEdge];
                        if (connection == via) continue;

                        if (order[to] < 0)
                        {
                            order[to] = low[to] = time++;
                            stack.Push((to, connection, 0));
                        }
                        else
                        {
                            low[room] = Math.Min(low[room], order[to]);
                        }
                        continue;
                    }

                    // Room finished: hand its low value to the parent
                    if (via >= 0)
                    {
                        RoomConnection link = layout.Connections[via];
                        int parent = link.RoomA == room ? link.RoomB : link.RoomA;
                        low[parent] = Math.Min(low[parent], low[room]);
                        if (low[room] > order[parent]) bridge[via] = true;
                    }
                }
            }

            return bridge;
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}
