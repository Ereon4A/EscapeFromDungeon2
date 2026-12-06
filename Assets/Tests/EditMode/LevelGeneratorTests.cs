using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EscapeFromDungeon.Generation;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class LevelGeneratorTests
    {
        private const int SeedsToCheck = 300;

        private static GenerationSettings Settings() => new GenerationSettings
        {
            Templates = StarterRoomTemplates.CreateAll(),
            MinRooms = 12,
            MaxRooms = 20,
            ChestCount = 4,
            EnemyCount = 1
        };

        private static LevelLayout Generate(int seed) => new LevelGenerator().Generate(seed, Settings());

        [Test]
        public void SameSeed_GivesIdenticalLayout()
        {
            Assert.That(Signature(Generate(1234)), Is.EqualTo(Signature(Generate(1234))));
        }

        [Test]
        public void DifferentSeeds_GiveDifferentLayouts()
        {
            var signatures = new HashSet<string>();
            for (int seed = 0; seed < 20; seed++) signatures.Add(Signature(Generate(seed)));

            Assert.That(signatures.Count, Is.GreaterThanOrEqualTo(19));
        }

        [Test]
        public void ManySeeds_AllGenerate()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                int s = seed;
                Assert.DoesNotThrow(() => Generate(s), $"seed {s}");
            }
        }

        [Test]
        public void StarterTemplates_RarelyNeedRetries()
        {
            // Keeps generation cheap: if template changes make most attempts fail, this catches it
            double average = Enumerable.Range(0, SeedsToCheck).Average(seed => Generate(seed).Attempt);
            Assert.That(average, Is.LessThan(2.0));
        }

        [Test]
        public void RoomCount_StaysWithinSettings()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                int rooms = Generate(seed).Rooms.Count;
                Assert.That(rooms, Is.InRange(12, 20), $"seed {seed}");
            }
        }

        [Test]
        public void Rooms_NeverOverlap()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                var used = new HashSet<Cell>();
                foreach (PlacedRoom room in Generate(seed).Rooms)
                {
                    foreach (Cell local in room.Shape.OccupiedCells)
                    {
                        Assert.That(used.Add(room.ToLevel(local)), Is.True, $"seed {seed}: overlap at {room.ToLevel(local)}");
                    }
                }
            }
        }

        [Test]
        public void EveryFloorCell_IsReachableFromThePlayerStart()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                HashSet<Cell> reachable = FloodFill(layout, layout.PlayerStart);

                foreach (Cell cell in AllCells(layout))
                {
                    if (layout.GetTile(cell) == TileKind.Floor)
                        Assert.That(reachable.Contains(cell), Is.True, $"seed {seed}: {cell} is unreachable");
                }
            }
        }

        [Test]
        public void Level_IsSealed_NoFloorNextToTheVoid()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                foreach (Cell cell in AllCells(layout))
                {
                    if (layout.GetTile(cell) != TileKind.Floor) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        Cell next = cell.Step((Direction)d);
                        Assert.That(layout.GetTile(next), Is.Not.EqualTo(TileKind.Empty), $"seed {seed}: hole at {next}");
                    }
                }
            }
        }

        [Test]
        public void Exit_IsTheFarthestRoomFromTheStart()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                int exitDistance = layout.DistanceFromStart[layout.ExitRoom];

                Assert.That(layout.Rooms[layout.ExitRoom].Kind, Is.EqualTo(RoomKind.Exit));
                Assert.That(exitDistance, Is.EqualTo(layout.DistanceFromStart.Max()), $"seed {seed}");
                Assert.That(layout.GetTile(layout.Exit), Is.EqualTo(TileKind.Floor));
                Assert.That(layout.GetTile(layout.PlayerStart), Is.EqualTo(TileKind.Floor));
            }
        }

        [Test]
        public void OnlyOneStartAndOneExit()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                Assert.That(layout.Rooms.Count(r => r.Kind == RoomKind.Start), Is.EqualTo(1), $"seed {seed}");
                Assert.That(layout.Rooms.Count(r => r.Kind == RoomKind.Exit), Is.EqualTo(1), $"seed {seed}");
            }
        }

        [Test]
        public void MaxPerFloor_IsRespected()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                foreach (IGrouping<RoomTemplate, PlacedRoom> group in layout.Rooms.GroupBy(r => r.Template))
                {
                    if (group.Key.MaxPerFloor == 0) continue;
                    Assert.That(group.Count(), Is.LessThanOrEqualTo(group.Key.MaxPerFloor), $"seed {seed}: {group.Key.Name}");
                }
            }
        }

        [Test]
        public void Chests_AreOutsideTheStartRoomOnDistinctCells()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);

                Assert.That(layout.Chests.Count, Is.EqualTo(4), $"seed {seed}");
                Assert.That(layout.Chests.Select(c => c.Cell).Distinct().Count(), Is.EqualTo(layout.Chests.Count));
                foreach (LevelSpot chest in layout.Chests)
                {
                    Assert.That(chest.Room, Is.Not.EqualTo(layout.StartRoom), $"seed {seed}");
                    Assert.That(layout.GetTile(chest.Cell), Is.EqualTo(TileKind.Floor));
                }
            }
        }

        [Test]
        public void Enemies_SpawnAwayFromTheStart()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                Assert.That(layout.Enemies.Count, Is.EqualTo(1), $"seed {seed}");
                foreach (LevelSpot enemy in layout.Enemies)
                {
                    Assert.That(layout.DistanceFromStart[enemy.Room], Is.GreaterThanOrEqualTo(2), $"seed {seed}");
                }
            }
        }

        [Test]
        public void CenterDistances_AreZeroAtTheCenterAndCoverEveryRoom()
        {
            LevelLayout layout = Generate(77);

            Assert.That(layout.DistanceFromCenter[layout.CenterRoom], Is.Zero);
            Assert.That(layout.DistanceFromCenter.All(d => d >= 0), Is.True, "every room is connected");
            Assert.That(layout.DistanceFromCenter.Max(), Is.LessThanOrEqualTo(layout.DistanceFromStart.Max()),
                "the center is never farther from the edge than the start is");
        }

        [Test]
        public void ImpossibleSettings_ThrowLevelGenerationException()
        {
            // Only dead-end rooms besides the start: at most start + 4 rooms can ever fit
            GenerationSettings settings = Settings();
            settings.Templates = settings.Templates.Where(t => t.Name == "Start" || t.Name == "Exit" || t.Name == "Storeroom").ToList();
            settings.MinRooms = 10;
            settings.MaxRooms = 10;
            settings.MaxAttempts = 3;

            Assert.Throws<LevelGenerationException>(() => new LevelGenerator().Generate(1, settings));
        }

        [Test]
        public void MissingExitTemplate_ThrowsArgumentException()
        {
            GenerationSettings settings = Settings();
            settings.Templates = settings.Templates.Where(t => t.Kind != RoomKind.Exit).ToList();

            Assert.Throws<ArgumentException>(() => new LevelGenerator().Generate(1, settings));
        }

        private static string Signature(LevelLayout layout)
        {
            var text = new StringBuilder();
            foreach (PlacedRoom room in layout.Rooms)
            {
                text.Append(room.Template.Name).Append('/').Append(room.Shape.Rotation).Append('@').Append(room.Origin).Append(';');
            }
            foreach (LevelSpot chest in layout.Chests) text.Append('C').Append(chest.Cell);
            foreach (LevelSpot enemy in layout.Enemies) text.Append('E').Append(enemy.Cell);
            return text.ToString();
        }

        private static IEnumerable<Cell> AllCells(LevelLayout layout)
        {
            for (int y = layout.Min.Y; y <= layout.Max.Y; y++)
            {
                for (int x = layout.Min.X; x <= layout.Max.X; x++)
                {
                    yield return new Cell(x, y);
                }
            }
        }

        private static HashSet<Cell> FloodFill(LevelLayout layout, Cell from)
        {
            var visited = new HashSet<Cell> { from };
            var queue = new Queue<Cell>();
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                Cell cell = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Cell next = cell.Step((Direction)d);
                    if (layout.GetTile(next) == TileKind.Floor && visited.Add(next)) queue.Enqueue(next);
                }
            }
            return visited;
        }
    }
}
