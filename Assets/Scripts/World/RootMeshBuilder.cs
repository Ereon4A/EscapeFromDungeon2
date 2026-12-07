using System;
using System.Collections.Generic;
using System.Numerics;

namespace EscapeFromDungeon.World
{
    /// <summary>Turns roots and the trunk into tube meshes. Engine-free, so it is tested without a scene.</summary>
    public static class RootMeshBuilder
    {
        /// <param name="sides">Vertices around each tube ring.</param>
        /// <param name="burial">How much of a root sinks into the floor: 0 = lies on top, 0.5 = half buried.</param>
        /// <param name="smoothing">Corner-cutting passes; each one doubles the points and rounds the bends.</param>
        public static MeshData BuildRoots(RootNetwork network, int sides = 6, float burial = 0.4f, int smoothing = 2)
        {
            if (network == null) throw new ArgumentNullException(nameof(network));
            if (sides < 3) throw new ArgumentOutOfRangeException(nameof(sides), "A tube needs at least 3 sides");

            var mesh = new MeshData();
            foreach (RootStrand strand in network.Strands)
            {
                if (strand.Points.Count < 2) continue;

                List<Vector3> points = strand.Points;
                List<float> radii = strand.Radii;
                for (int i = 0; i < smoothing; i++) Smooth(ref points, ref radii);

                // Lift each ring so only the wanted share of the tube is under the floor
                var centers = new List<Vector3>(points.Count);
                for (int i = 0; i < points.Count; i++)
                {
                    centers.Add(points[i] + new Vector3(0f, radii[i] * (1f - 2f * burial), 0f));
                }

                AddTube(mesh, centers, radii, sides);
            }

            return mesh;
        }

        /// <summary>A slightly swaying trunk from the floor to the given height, flared at the base.</summary>
        public static MeshData BuildTrunk(Vector3 basePosition, float height, float baseRadius, float topRadius,
            int sides = 12, int segments = 10)
        {
            if (sides < 3) throw new ArgumentOutOfRangeException(nameof(sides), "A tube needs at least 3 sides");
            if (segments < 1) throw new ArgumentOutOfRangeException(nameof(segments));

            var points = new List<Vector3>(segments + 1);
            var radii = new List<float>(segments + 1);
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float sway = 0.15f * baseRadius * (float)Math.Sin(t * Math.PI * 1.5);
                points.Add(basePosition + new Vector3(sway, t * height, sway * 0.5f));

                // Wide where the roots leave the trunk, then an even taper
                float flare = 1f + 0.8f * (float)Math.Pow(1f - t, 4);
                radii.Add((baseRadius + (topRadius - baseRadius) * t) * flare);
            }

            var mesh = new MeshData();
            AddTube(mesh, points, radii, sides);
            return mesh;
        }

        /// <summary>Chaikin corner cutting; keeps both ends where they are.</summary>
        private static void Smooth(ref List<Vector3> points, ref List<float> radii)
        {
            if (points.Count < 3) return;

            var newPoints = new List<Vector3>(points.Count * 2) { points[0] };
            var newRadii = new List<float>(points.Count * 2) { radii[0] };

            for (int i = 0; i < points.Count - 1; i++)
            {
                newPoints.Add(Vector3.Lerp(points[i], points[i + 1], 0.25f));
                newPoints.Add(Vector3.Lerp(points[i], points[i + 1], 0.75f));
                newRadii.Add(radii[i] + (radii[i + 1] - radii[i]) * 0.25f);
                newRadii.Add(radii[i] + (radii[i + 1] - radii[i]) * 0.75f);
            }

            newPoints.Add(points[points.Count - 1]);
            newRadii.Add(radii[radii.Count - 1]);

            points = newPoints;
            radii = newRadii;
        }

        /// <summary>Rings of vertices along the centre line, joined by outward-facing triangles.</summary>
        private static void AddTube(MeshData mesh, List<Vector3> centers, List<float> radii, int sides)
        {
            int first = mesh.Vertices.Count;
            int ringSize = sides + 1; // the seam vertex is doubled so the texture wraps cleanly
            float length = 0f;

            for (int i = 0; i < centers.Count; i++)
            {
                Vector3 previous = centers[Math.Max(0, i - 1)];
                Vector3 next = centers[Math.Min(centers.Count - 1, i + 1)];
                Vector3 tangent = Vector3.Normalize(next - previous);

                Vector3 reference = Math.Abs(tangent.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
                Vector3 side = Vector3.Normalize(Vector3.Cross(reference, tangent));
                Vector3 up = Vector3.Cross(tangent, side);

                if (i > 0) length += Vector3.Distance(centers[i - 1], centers[i]);

                for (int j = 0; j < ringSize; j++)
                {
                    double angle = 2.0 * Math.PI * j / sides;
                    Vector3 direction = side * (float)Math.Cos(angle) + up * (float)Math.Sin(angle);

                    mesh.Vertices.Add(centers[i] + direction * radii[i]);
                    mesh.Normals.Add(direction);
                    mesh.Uvs.Add(new Vector2((float)j / sides, length));
                }
            }

            for (int i = 0; i < centers.Count - 1; i++)
            {
                for (int j = 0; j < sides; j++)
                {
                    int a0 = first + i * ringSize + j;
                    int a1 = a0 + 1;
                    int b0 = a0 + ringSize;
                    int b1 = b0 + 1;

                    mesh.Triangles.Add(a0);
                    mesh.Triangles.Add(a1);
                    mesh.Triangles.Add(b1);
                    mesh.Triangles.Add(a0);
                    mesh.Triangles.Add(b1);
                    mesh.Triangles.Add(b0);
                }
            }
        }
    }
}
