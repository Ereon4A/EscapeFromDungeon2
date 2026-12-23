using System;
using System.Collections.Generic;
using System.Linq;

namespace EscapeFromDungeon.Generation
{
    /// <summary>Picks where the players of a team start, so they stand next to each other and not inside each other.</summary>
    public static class PlayerSpawnCells
    {
        /// <summary>
        /// The start cell and the free floor cells nearest to it on foot. Skips cells with chests, decor or enemies.
        /// Returns fewer than <paramref name="count"/> only if the floor runs out of space.
        /// </summary>
        public static IReadOnlyList<Cell> Pick(LevelLayout layout, int count)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));

            var taken = new HashSet<Cell>(layout.Chests.Concat(layout.Decor).Concat(layout.Enemies).Select(spot => spot.Cell));
            var picked = new List<Cell>();
            var seen = new HashSet<Cell> { layout.PlayerStart };
            var queue = new Queue<Cell>();
            queue.Enqueue(layout.PlayerStart);

            while (queue.Count > 0 && picked.Count < count)
            {
                Cell cell = queue.Dequeue();
                if (!taken.Contains(cell)) picked.Add(cell);

                foreach (Cell next in new[]
                         {
                             new Cell(cell.X + 1, cell.Y), new Cell(cell.X - 1, cell.Y),
                             new Cell(cell.X, cell.Y + 1), new Cell(cell.X, cell.Y - 1)
                         })
                {
                    if (layout.GetTile(next) == TileKind.Floor && seen.Add(next)) queue.Enqueue(next);
                }
            }

            return picked;
        }
    }
}
