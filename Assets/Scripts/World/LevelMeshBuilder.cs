using System.Collections.Generic;
using System.Numerics;
using EscapeFromDungeon.Generation;

namespace EscapeFromDungeon.World
{
    /// <summary>Engine-free mesh buffers; LevelBuilder copies them into a UnityEngine.Mesh.</summary>
    public sealed class MeshData
    {
        public List<Vector3> Vertices { get; } = new List<Vector3>();
        public List<Vector3> Normals { get; } = new List<Vector3>();
        public List<Vector2> Uvs { get; } = new List<Vector2>();
        public List<int> Triangles { get; } = new List<int>();

        public int QuadCount => Vertices.Count / 4;

        /// <summary>
        /// Adds a quad given clockwise as seen from the side it faces
        /// (bottom-left, top-left, top-right, bottom-right): Unity's front-face winding.
        /// </summary>
        public void AddQuad(Vector3 bottomLeft, Vector3 topLeft, Vector3 topRight, Vector3 bottomRight,
            Vector3 normal, Vector2 uvBottomLeft, Vector2 uvTopRight)
        {
            int first = Vertices.Count;

            Vertices.Add(bottomLeft);
            Vertices.Add(topLeft);
            Vertices.Add(topRight);
            Vertices.Add(bottomRight);

            for (int i = 0; i < 4; i++) Normals.Add(normal);

            Uvs.Add(uvBottomLeft);
            Uvs.Add(new Vector2(uvBottomLeft.X, uvTopRight.Y));
            Uvs.Add(uvTopRight);
            Uvs.Add(new Vector2(uvTopRight.X, uvBottomLeft.Y));

            Triangles.Add(first);
            Triangles.Add(first + 1);
            Triangles.Add(first + 2);
            Triangles.Add(first);
            Triangles.Add(first + 2);
            Triangles.Add(first + 3);
        }
    }

    public sealed class LevelMeshes
    {
        public MeshData Floor { get; } = new MeshData();
        public MeshData Ceiling { get; } = new MeshData();
        public MeshData Walls { get; } = new MeshData();
    }

    /// <summary>
    /// Turns a layout into floor, ceiling and wall surfaces. Walls are thin faces on the edges
    /// between floor and non-floor cells, facing into the room: no cubes, no jagged corners.
    /// UVs are in world space (metres / textureSize), so textures tile evenly and continue
    /// across neighbouring cells instead of stretching.
    /// </summary>
    public static class LevelMeshBuilder
    {
        public static LevelMeshes Build(LevelLayout layout, LevelSpace space, float textureSize)
        {
            var meshes = new LevelMeshes();
            float s = space.CellSize;
            float h = space.WallHeight;
            float t = textureSize;

            for (int y = layout.Min.Y; y <= layout.Max.Y; y++)
            {
                for (int x = layout.Min.X; x <= layout.Max.X; x++)
                {
                    var cell = new Cell(x, y);
                    if (layout.GetTile(cell) != TileKind.Floor) continue;

                    float x0 = x * s, x1 = x0 + s;
                    float z0 = y * s, z1 = z0 + s;

                    meshes.Floor.AddQuad(
                        new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0),
                        Vector3.UnitY, new Vector2(x0 / t, z0 / t), new Vector2(x1 / t, z1 / t));

                    // Seen from below: X runs to the left, so the quad is mirrored compared to the floor
                    meshes.Ceiling.AddQuad(
                        new Vector3(x1, h, z0), new Vector3(x1, h, z1), new Vector3(x0, h, z1), new Vector3(x0, h, z0),
                        -Vector3.UnitY, new Vector2(-x1 / t, z0 / t), new Vector2(-x0 / t, z1 / t));

                    float vTop = h / t;

                    if (IsSolid(layout, cell.Step(Direction.North)))
                    {
                        meshes.Walls.AddQuad(
                            new Vector3(x0, 0f, z1), new Vector3(x0, h, z1), new Vector3(x1, h, z1), new Vector3(x1, 0f, z1),
                            -Vector3.UnitZ, new Vector2(x0 / t, 0f), new Vector2(x1 / t, vTop));
                    }

                    if (IsSolid(layout, cell.Step(Direction.South)))
                    {
                        meshes.Walls.AddQuad(
                            new Vector3(x1, 0f, z0), new Vector3(x1, h, z0), new Vector3(x0, h, z0), new Vector3(x0, 0f, z0),
                            Vector3.UnitZ, new Vector2(-x1 / t, 0f), new Vector2(-x0 / t, vTop));
                    }

                    if (IsSolid(layout, cell.Step(Direction.East)))
                    {
                        meshes.Walls.AddQuad(
                            new Vector3(x1, 0f, z1), new Vector3(x1, h, z1), new Vector3(x1, h, z0), new Vector3(x1, 0f, z0),
                            -Vector3.UnitX, new Vector2(-z1 / t, 0f), new Vector2(-z0 / t, vTop));
                    }

                    if (IsSolid(layout, cell.Step(Direction.West)))
                    {
                        meshes.Walls.AddQuad(
                            new Vector3(x0, 0f, z0), new Vector3(x0, h, z0), new Vector3(x0, h, z1), new Vector3(x0, 0f, z1),
                            Vector3.UnitX, new Vector2(z0 / t, 0f), new Vector2(z1 / t, vTop));
                    }
                }
            }

            return meshes;
        }

        private static bool IsSolid(LevelLayout layout, Cell cell) => layout.GetTile(cell) != TileKind.Floor;
    }
}
