using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using EscapeFromDungeon.Generation;
using EscapeFromDungeon.World;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class RootNetworkTests
    {
        private const int SeedsToCheck = 60;
        private static readonly LevelSpace Space = new LevelSpace(2f, 4f);
        private static readonly RootSettings Settings = new RootSettings();

        private static LevelLayout Generate(int seed, bool withHeart = true)
        {
            IReadOnlyList<RoomTemplate> templates = StarterRoomTemplates.CreateAll();
            if (!withHeart) templates = templates.Where(t => t.Kind != RoomKind.Heart).ToList();
            return new LevelGenerator().Generate(seed, new GenerationSettings { Templates = templates });
        }

        private static RootNetwork Roots(LevelLayout layout, int seed) => RootNetwork.Build(layout, Space, seed, Settings);

        [Test]
        public void EveryRoom_HasARootReachingIn()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                var rootCells = new HashSet<Cell>(Roots(layout, seed).Strands.SelectMany(s => s.Cells));

                foreach (PlacedRoom room in layout.Rooms)
                {
                    if (room.Kind == RoomKind.Corridor) continue;
                    bool reached = room.Shape.OccupiedCells.Any(local => rootCells.Contains(room.ToLevel(local)));
                    Assert.That(reached, Is.True, $"seed {seed}: no root in {room.Template.Name}");
                }
            }
        }

        [Test]
        public void Roots_StartAtTheTreeAndAreConnected()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                RootNetwork roots = Roots(layout, seed);
                var covered = new HashSet<Cell> { layout.Tree.Value };

                // Strands come ordered from the tree outwards: each one starts on a cell already covered
                foreach (RootStrand strand in roots.Strands)
                {
                    Assert.That(covered.Contains(strand.Cells[0]), Is.True, $"seed {seed}: loose root");
                    foreach (Cell cell in strand.Cells) covered.Add(cell);
                }
            }
        }

        [Test]
        public void Roots_GetThinnerAwayFromTheTree()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);
                RootNetwork roots = Roots(layout, seed);

                foreach (RootStrand strand in roots.Strands)
                {
                    for (int i = 1; i < strand.Radii.Count; i++)
                    {
                        Assert.That(roots.DistanceToTree(strand.Cells[i]), Is.EqualTo(roots.DistanceToTree(strand.Cells[i - 1]) + 1),
                            $"seed {seed}: a root steps one cell farther each point");
                        Assert.That(strand.Radii[i], Is.LessThanOrEqualTo(strand.Radii[i - 1]), $"seed {seed}");
                    }
                }
            }
        }

        [Test]
        public void Radius_GoesFromMaxAtTheTreeToMinAtTheEdge()
        {
            Assert.That(RootNetwork.Radius(0, 40, Settings), Is.EqualTo(Settings.MaxRadius).Within(1e-5f));
            Assert.That(RootNetwork.Radius(40, 40, Settings), Is.EqualTo(Settings.MinRadius).Within(1e-5f));
            Assert.That(RootNetwork.Radius(10, 40, Settings), Is.GreaterThan(RootNetwork.Radius(30, 40, Settings)));
        }

        [Test]
        public void Roots_StayClearOfWalls()
        {
            for (int seed = 0; seed < SeedsToCheck; seed++)
            {
                LevelLayout layout = Generate(seed);

                foreach (RootStrand strand in Roots(layout, seed).Strands)
                {
                    for (int i = 0; i < strand.Points.Count - 1; i++)
                    {
                        // Sample along each segment, since the tube runs between the points too
                        for (int s = 0; s <= 4; s++)
                        {
                            float t = s / 4f;
                            Vector3 point = Vector3.Lerp(strand.Points[i], strand.Points[i + 1], t);
                            float radius = strand.Radii[i] + (strand.Radii[i + 1] - strand.Radii[i]) * t;
                            Assert.That(ClearanceToWalls(layout, point), Is.GreaterThanOrEqualTo(radius - 1e-4f),
                                $"seed {seed}: root touches a wall at {point}");
                        }
                    }
                }
            }
        }

        [Test]
        public void SameSeed_GivesTheSameRoots()
        {
            LevelLayout layout = Generate(21);

            string a = Signature(Roots(layout, 21));
            string b = Signature(Roots(layout, 21));
            string other = Signature(Roots(layout, 22));

            Assert.That(a, Is.EqualTo(b));
            Assert.That(a, Is.Not.EqualTo(other), "the wander comes from the seed");
        }

        [Test]
        public void NoHeart_NoRoots()
        {
            LevelLayout layout = Generate(4, withHeart: false);

            Assert.That(Roots(layout, 4).Strands, Is.Empty);
        }

        [Test]
        public void RootMesh_TrianglesFaceOutwards()
        {
            LevelLayout layout = Generate(9);
            var meshes = new[]
            {
                RootMeshBuilder.BuildRoots(Roots(layout, 9)),
                RootMeshBuilder.BuildTrunk(Vector3.Zero, 4f, 0.6f, 0.4f)
            };

            foreach (MeshData mesh in meshes)
            {
                Assert.That(mesh.Triangles.Count, Is.GreaterThan(0));
                for (int i = 0; i < mesh.Triangles.Count; i += 3)
                {
                    Vector3 a = mesh.Vertices[mesh.Triangles[i]];
                    Vector3 b = mesh.Vertices[mesh.Triangles[i + 1]];
                    Vector3 c = mesh.Vertices[mesh.Triangles[i + 2]];
                    Vector3 facing = Vector3.Cross(b - a, c - a);
                    if (facing.LengthSquared() < 1e-12f) continue; // degenerate sliver at a sharp bend

                    Vector3 normal = mesh.Normals[mesh.Triangles[i]] + mesh.Normals[mesh.Triangles[i + 1]] + mesh.Normals[mesh.Triangles[i + 2]];
                    Assert.That(Vector3.Dot(facing, normal), Is.GreaterThan(0f));
                }
            }
        }

        /// <summary>Distance from a point on the floor to the nearest wall face or wall corner.</summary>
        private static float ClearanceToWalls(LevelLayout layout, Vector3 point)
        {
            float size = Space.CellSize;
            var cell = new Cell((int)Math.Floor(point.X / size), (int)Math.Floor(point.Z / size));
            if (layout.GetTile(cell) != TileKind.Floor) return -1f;

            float best = float.MaxValue;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var near = new Cell(cell.X + dx, cell.Y + dy);
                    if (layout.GetTile(near) == TileKind.Floor) continue;

                    // Distance from the point to the square of that solid cell
                    float x0 = near.X * size, x1 = x0 + size, z0 = near.Y * size, z1 = z0 + size;
                    float ox = Math.Max(0f, Math.Max(x0 - point.X, point.X - x1));
                    float oz = Math.Max(0f, Math.Max(z0 - point.Z, point.Z - z1));
                    best = Math.Min(best, (float)Math.Sqrt(ox * ox + oz * oz));
                }
            }
            return best;
        }

        private static string Signature(RootNetwork roots) =>
            string.Join(";", roots.Strands.SelectMany(s => s.Points).Select(p => $"{p.X:F3},{p.Z:F3}"));
    }
}
