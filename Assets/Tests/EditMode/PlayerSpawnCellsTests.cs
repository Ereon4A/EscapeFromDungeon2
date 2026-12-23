using System.Collections.Generic;
using System.Linq;
using EscapeFromDungeon.Generation;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class PlayerSpawnCellsTests
    {
        private const int SeedsToCheck = 100;
        private const int Players = 4;

        private static LevelLayout Generate(int seed) =>
            new LevelGenerator().Generate(seed, new GenerationSettings { Templates = StarterRoomTemplates.CreateAll() });

        [Test]
        public void Pick_FirstPlayerStandsOnTheStartCell()
        {
            LevelLayout layout = Generate(1);

            Assert.That(PlayerSpawnCells.Pick(layout, Players)[0], Is.EqualTo(layout.PlayerStart));
        }

        [Test]
        public void Pick_GivesEveryPlayerTheirOwnFreeFloorCellNearby()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                IReadOnlyList<Cell> cells = PlayerSpawnCells.Pick(layout, Players);

                Assert.That(cells.Count, Is.EqualTo(Players), $"seed {seed}");
                Assert.That(cells.Distinct().Count(), Is.EqualTo(Players), $"seed {seed}: shared cell");
                foreach (Cell cell in cells)
                {
                    Assert.That(layout.GetTile(cell), Is.EqualTo(TileKind.Floor), $"seed {seed}: {cell}");
                    Assert.That(layout.Chests.Concat(layout.Decor).Concat(layout.Enemies).Any(spot => spot.Cell.Equals(cell)),
                        Is.False, $"seed {seed}: {cell} is taken");

                    int steps = System.Math.Abs(cell.X - layout.PlayerStart.X) + System.Math.Abs(cell.Y - layout.PlayerStart.Y);
                    Assert.That(steps, Is.LessThanOrEqualTo(3), $"seed {seed}: {cell} is too far from the team");
                }
            }
        }

        [Test]
        public void Pick_SameSeed_GivesTheSameCells()
        {
            Assert.That(PlayerSpawnCells.Pick(Generate(7), Players), Is.EqualTo(PlayerSpawnCells.Pick(Generate(7), Players)));
        }
    }
}
