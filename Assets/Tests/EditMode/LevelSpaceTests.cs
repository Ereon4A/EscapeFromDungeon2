using System.Linq;
using System.Numerics;
using EscapeFromDungeon.Generation;
using EscapeFromDungeon.World;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class LevelSpaceTests
    {
        private static LevelLayout Generate(int seed) =>
            new LevelGenerator().Generate(seed, new GenerationSettings { Templates = StarterRoomTemplates.CreateAll() });

        [Test]
        public void CellCenter_IsInTheMiddleOfTheCell()
        {
            var space = new LevelSpace(2f, 4f);

            Vector3 center = space.CellCenter(new Cell(3, -2), 1f);

            Assert.That(center, Is.EqualTo(new Vector3(7f, 1f, -3f)));
        }

        [Test]
        public void WallPull_PointsIntoCornerAndIsZeroInTheOpen()
        {
            LevelLayout layout = Generate(7);
            Cell open = layout.PlayerStart; // middle of the 7x7 start room

            Assert.That(LevelSpace.WallPull(layout, open), Is.EqualTo(Vector2.Zero));

            int checkedCorners = 0;
            for (int y = layout.Min.Y; y <= layout.Max.Y; y++)
            {
                for (int x = layout.Min.X; x <= layout.Max.X; x++)
                {
                    var cell = new Cell(x, y);
                    if (layout.GetTile(cell) != TileKind.Floor) continue;

                    bool north = layout.GetTile(cell.Step(Direction.North)) != TileKind.Floor;
                    bool east = layout.GetTile(cell.Step(Direction.East)) != TileKind.Floor;
                    bool south = layout.GetTile(cell.Step(Direction.South)) != TileKind.Floor;
                    bool west = layout.GetTile(cell.Step(Direction.West)) != TileKind.Floor;
                    if (!(north && east && !south && !west)) continue;

                    Assert.That(LevelSpace.WallPull(layout, cell), Is.EqualTo(new Vector2(1f, 1f)));
                    checkedCorners++;
                }
            }

            Assert.That(checkedCorners, Is.GreaterThan(0));
        }

        [Test]
        public void FitMap_CentersOnLevelAndFitsTheWiderSide()
        {
            var space = new LevelSpace(2f, 4f);

            // 10 x 4 cells = 20 m x 8 m
            MapFrame square = space.FitMap(new Cell(0, 0), new Cell(9, 3), aspect: 1f, margin: 1f);
            MapFrame wide = space.FitMap(new Cell(0, 0), new Cell(9, 3), aspect: 4f, margin: 0f);

            Assert.That(square.CenterX, Is.EqualTo(10f));
            Assert.That(square.CenterZ, Is.EqualTo(4f));
            Assert.That(square.OrthographicSize, Is.EqualTo(11f)); // width / 2 + margin
            Assert.That(wide.OrthographicSize, Is.EqualTo(4f)); // depth / 2 wins on a wide view
        }

        [Test]
        public void Meshes_HaveOneFloorAndCeilingQuadPerFloorCell()
        {
            LevelLayout layout = Generate(11);
            int floorCells = CountCells(layout, c => layout.GetTile(c) == TileKind.Floor);

            LevelMeshes meshes = LevelMeshBuilder.Build(layout, new LevelSpace(2f, 4f), 2f);

            Assert.That(meshes.Floor.QuadCount, Is.EqualTo(floorCells));
            Assert.That(meshes.Ceiling.QuadCount, Is.EqualTo(floorCells));
        }

        [Test]
        public void Meshes_HaveOneWallQuadPerFloorEdge()
        {
            LevelLayout layout = Generate(11);
            int edges = 0;
            for (int y = layout.Min.Y; y <= layout.Max.Y; y++)
            {
                for (int x = layout.Min.X; x <= layout.Max.X; x++)
                {
                    var cell = new Cell(x, y);
                    if (layout.GetTile(cell) != TileKind.Floor) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        if (layout.GetTile(cell.Step((Direction)d)) != TileKind.Floor) edges++;
                    }
                }
            }

            LevelMeshes meshes = LevelMeshBuilder.Build(layout, new LevelSpace(2f, 4f), 2f);

            Assert.That(meshes.Walls.QuadCount, Is.EqualTo(edges));
        }

        [Test]
        public void Meshes_TrianglesFaceTheirNormals()
        {
            LevelMeshes meshes = LevelMeshBuilder.Build(Generate(3), new LevelSpace(2f, 4f), 2f);

            foreach (MeshData mesh in new[] { meshes.Floor, meshes.Ceiling, meshes.Walls })
            {
                for (int i = 0; i < mesh.Triangles.Count; i += 3)
                {
                    Vector3 a = mesh.Vertices[mesh.Triangles[i]];
                    Vector3 b = mesh.Vertices[mesh.Triangles[i + 1]];
                    Vector3 c = mesh.Vertices[mesh.Triangles[i + 2]];

                    // Unity draws clockwise triangles; with this cross product order they point along the normal
                    Vector3 facing = Vector3.Cross(b - a, c - a);
                    Assert.That(Vector3.Dot(facing, mesh.Normals[mesh.Triangles[i]]), Is.GreaterThan(0f));
                }
            }
        }

        [Test]
        public void Meshes_WallsFaceIntoFloorCells()
        {
            LevelLayout layout = Generate(5);
            var space = new LevelSpace(2f, 4f);
            MeshData walls = LevelMeshBuilder.Build(layout, space, 2f).Walls;

            for (int q = 0; q < walls.QuadCount; q++)
            {
                Vector3 middle = Enumerable.Range(q * 4, 4).Select(i => walls.Vertices[i])
                    .Aggregate(Vector3.Zero, (sum, v) => sum + v) / 4f;
                Vector3 inside = middle + walls.Normals[q * 4] * 0.1f;
                Vector3 behind = middle - walls.Normals[q * 4] * 0.1f;

                Assert.That(layout.GetTile(ToCell(inside, space)), Is.EqualTo(TileKind.Floor));
                Assert.That(layout.GetTile(ToCell(behind, space)), Is.Not.EqualTo(TileKind.Floor));
            }
        }

        private static Cell ToCell(Vector3 world, LevelSpace space) =>
            new Cell((int)System.Math.Floor(world.X / space.CellSize), (int)System.Math.Floor(world.Z / space.CellSize));

        private static int CountCells(LevelLayout layout, System.Func<Cell, bool> predicate)
        {
            int count = 0;
            for (int y = layout.Min.Y; y <= layout.Max.Y; y++)
            {
                for (int x = layout.Min.X; x <= layout.Max.X; x++)
                {
                    if (predicate(new Cell(x, y))) count++;
                }
            }

            return count;
        }
    }
}
