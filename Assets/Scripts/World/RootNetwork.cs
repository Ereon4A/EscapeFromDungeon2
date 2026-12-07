using System;
using System.Collections.Generic;
using System.Numerics;
using EscapeFromDungeon.Generation;

namespace EscapeFromDungeon.World
{
    public sealed class RootSettings
    {
        /// <summary>Root radius right at the tree, in metres.</summary>
        public float MaxRadius { get; set; } = 0.35f;

        /// <summary>Root radius at the cells farthest from the tree, in metres.</summary>
        public float MinRadius { get; set; } = 0.04f;

        /// <summary>How quickly roots thin out: 1 = evenly with distance, higher = thick only near the heart.</summary>
        public float Falloff { get; set; } = 1.5f;

        /// <summary>How far a root may wander from the middle of a cell, as a fraction of the cell size.</summary>
        public float Wander { get; set; } = 0.3f;

        /// <summary>Gap kept between a root's surface and the nearest wall, in metres.</summary>
        public float WallClearance { get; set; } = 0.05f;
    }

    /// <summary>One root: a line along the floor that thins out as it goes away from the tree.</summary>
    public sealed class RootStrand
    {
        /// <summary>Level-space points on the floor (Y = 0), from the tree end to the tip.</summary>
        public List<Vector3> Points { get; } = new List<Vector3>();

        public List<float> Radii { get; } = new List<float>();

        /// <summary>The floor cell of each point.</summary>
        public List<Cell> Cells { get; } = new List<Cell>();
    }

    /// <summary>
    /// The roots of the floor's tree. From every room a root runs back to the tree along the
    /// shortest way over the floor; roots that meet merge, like tributaries of a river.
    /// Thickness depends only on the walking distance to the tree, so a player can read
    /// how far from the center they are from the roots under their feet.
    /// Deterministic: the wander of each cell comes from a hash of the seed and the cell.
    /// </summary>
    public sealed class RootNetwork
    {
        private readonly Dictionary<Cell, int> _distance;

        public IReadOnlyList<RootStrand> Strands { get; }

        /// <summary>Largest walking distance (in cells) from the tree to any floor cell.</summary>
        public int MaxDistance { get; }

        private RootNetwork(List<RootStrand> strands, Dictionary<Cell, int> distance, int maxDistance)
        {
            Strands = strands;
            _distance = distance;
            MaxDistance = maxDistance;
        }

        /// <summary>Walking distance in cells from the tree, or -1 for cells the roots cannot reach.</summary>
        public int DistanceToTree(Cell cell) => _distance.TryGetValue(cell, out int d) ? d : -1;

        public static RootNetwork Build(LevelLayout layout, LevelSpace space, int seed, RootSettings settings)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            if (space == null) throw new ArgumentNullException(nameof(space));
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            if (!layout.Tree.HasValue)
                return new RootNetwork(new List<RootStrand>(), new Dictionary<Cell, int>(), 0);

            Cell tree = layout.Tree.Value;
            var distance = new Dictionary<Cell, int>();
            var parent = new Dictionary<Cell, Cell>();
            int maxDistance = WalkFromTree(layout, tree, distance, parent);

            // Every root ends in the deepest corner of a room, so each room has one reaching in
            var children = new Dictionary<Cell, List<Cell>>();
            foreach (PlacedRoom room in layout.Rooms)
            {
                if (room.Index == layout.CenterRoom || room.Kind == RoomKind.Corridor) continue;
                if (!TryFindDeepestCell(layout, room, distance, out Cell tip)) continue;

                for (Cell cell = tip; cell != tree; cell = parent[cell])
                {
                    Cell up = parent[cell];
                    if (!children.TryGetValue(up, out List<Cell> list))
                    {
                        list = new List<Cell>();
                        children[up] = list;
                    }

                    if (list.Contains(cell)) break; // the rest of the way is already a root
                    list.Add(cell);
                }
            }

            var reach = new Dictionary<Cell, int>();
            Reach(tree, children, distance, reach);

            // Deepest branch first: it continues the current root, the others split off as new roots
            foreach (List<Cell> list in children.Values)
            {
                list.Sort((a, b) =>
                {
                    int byReach = reach[b].CompareTo(reach[a]);
                    if (byReach != 0) return byReach;
                    int byX = a.X.CompareTo(b.X);
                    return byX != 0 ? byX : a.Y.CompareTo(b.Y);
                });
            }

            var strands = new List<RootStrand>();
            var pending = new Queue<(Cell from, Cell first)>();
            if (children.TryGetValue(tree, out List<Cell> fromTree))
            {
                foreach (Cell first in fromTree) pending.Enqueue((tree, first));
            }

            while (pending.Count > 0)
            {
                (Cell from, Cell first) = pending.Dequeue();
                var strand = new RootStrand();
                AddPoint(strand, from, tree, layout, space, seed, settings, distance, maxDistance);

                Cell cell = first;
                while (true)
                {
                    AddPoint(strand, cell, tree, layout, space, seed, settings, distance, maxDistance);
                    if (!children.TryGetValue(cell, out List<Cell> next) || next.Count == 0) break;

                    for (int i = 1; i < next.Count; i++) pending.Enqueue((cell, next[i]));
                    cell = next[0];
                }

                strands.Add(strand);
            }

            return new RootNetwork(strands, distance, maxDistance);
        }

        /// <summary>Breadth-first over floor cells; fixed neighbour order keeps the paths deterministic.</summary>
        private static int WalkFromTree(LevelLayout layout, Cell tree, Dictionary<Cell, int> distance, Dictionary<Cell, Cell> parent)
        {
            var queue = new Queue<Cell>();
            distance[tree] = 0;
            queue.Enqueue(tree);
            int max = 0;

            while (queue.Count > 0)
            {
                Cell cell = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Cell next = cell.Step((Direction)d);
                    if (distance.ContainsKey(next) || layout.GetTile(next) != TileKind.Floor) continue;

                    distance[next] = distance[cell] + 1;
                    parent[next] = cell;
                    max = Math.Max(max, distance[next]);
                    queue.Enqueue(next);
                }
            }

            return max;
        }

        private static bool TryFindDeepestCell(LevelLayout layout, PlacedRoom room, Dictionary<Cell, int> distance, out Cell deepest)
        {
            deepest = default;
            int best = -1;
            foreach (Cell local in room.Shape.OccupiedCells)
            {
                Cell cell = room.ToLevel(local);
                if (layout.GetTile(cell) != TileKind.Floor) continue;
                if (distance.TryGetValue(cell, out int d) && d > best)
                {
                    best = d;
                    deepest = cell;
                }
            }
            return best >= 0;
        }

        /// <summary>Deepest distance reachable below each root cell.</summary>
        private static int Reach(Cell cell, Dictionary<Cell, List<Cell>> children, Dictionary<Cell, int> distance, Dictionary<Cell, int> reach)
        {
            // Iterative post-order: roots can be hundreds of cells long
            var stack = new Stack<(Cell cell, bool done)>();
            stack.Push((cell, false));
            while (stack.Count > 0)
            {
                (Cell current, bool done) = stack.Pop();
                children.TryGetValue(current, out List<Cell> kids);

                if (!done)
                {
                    stack.Push((current, true));
                    if (kids != null)
                    {
                        foreach (Cell kid in kids) stack.Push((kid, false));
                    }
                    continue;
                }

                int deepest = distance[current];
                if (kids != null)
                {
                    foreach (Cell kid in kids) deepest = Math.Max(deepest, reach[kid]);
                }
                reach[current] = deepest;
            }

            return reach[cell];
        }

        private static void AddPoint(RootStrand strand, Cell cell, Cell tree, LevelLayout layout, LevelSpace space,
            int seed, RootSettings settings, Dictionary<Cell, int> distance, int maxDistance)
        {
            float radius = Radius(distance[cell], maxDistance, settings);
            Vector3 center = space.CellCenter(cell);

            if (cell != tree)
            {
                float half = space.CellSize / 2f;
                float limit = Math.Max(0f, half - radius - settings.WallClearance);
                float wander = Math.Min(settings.Wander * space.CellSize, limit);

                float x = (Hash01(seed, cell, 0) * 2f - 1f) * wander;
                float z = (Hash01(seed, cell, 1) * 2f - 1f) * wander;
                center += new Vector3(x, 0f, z);
            }

            strand.Points.Add(center);
            strand.Radii.Add(radius);
            strand.Cells.Add(cell);
        }

        /// <summary>Thick at the tree, thin at the farthest cell; never grows with distance.</summary>
        public static float Radius(int distance, int maxDistance, RootSettings settings)
        {
            float t = maxDistance <= 0 ? 0f : Math.Min(1f, (float)distance / maxDistance);
            float closeness = (float)Math.Pow(1f - t, settings.Falloff);
            return settings.MinRadius + (settings.MaxRadius - settings.MinRadius) * closeness;
        }

        /// <summary>Stable pseudo-random value in [0, 1) per seed, cell and channel.</summary>
        private static float Hash01(int seed, Cell cell, int channel)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)cell.X * 0x85EBCA77u;
                h ^= (uint)cell.Y * 0xC2B2AE3Du;
                h ^= (uint)channel * 0x27D4EB2Fu;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return (h >> 8) / 16777216f;
            }
        }
    }
}
