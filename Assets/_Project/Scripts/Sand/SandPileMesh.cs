using System.Collections.Generic;
using UnityEngine;

namespace Sandglass.Sand
{
    /// <summary>
    /// Builds a low-poly sand pile mesh from code: one faceted mound plus scattered grains.
    /// No vertex is shared between triangles, so every face is flat and the pile reads as
    /// chunky low poly instead of a smooth dome or a box.
    /// </summary>
    public static class SandPileMesh
    {
        /// <summary>
        /// Height of the pile surface at a local point. The mesh and the grain cloud both
        /// use this, so grains always sit on the mound instead of inside it.
        /// </summary>
        public static float SurfaceHeight(float localX, float localZ, float radius, float height)
        {
            var u = Mathf.Sqrt(localX * localX + localZ * localZ) / Mathf.Max(0.001f, radius);
            if (u >= 1f) return 0f;

            // The mesh widens 10% flat at the top, so invert that radius profile to get t.
            var t = Mathf.Pow(Mathf.Clamp01((u - 0.1f) / 0.9f), 1f / 0.74f);
            return height * Mathf.Pow(1f - t, 1.05f);
        }

        /// <summary>
        /// Builds a pile that sits on y = 0. Grain lumps are welded into the same mesh,
        /// so the whole prop is one draw call.
        /// </summary>
        public static Mesh Generate(float radius, float height, int segments, int rings, int grainCount, int seed,
            float noiseScale = 1f)
        {
            segments = Mathf.Max(6, segments);
            rings = Mathf.Max(2, rings);

            var rng = new System.Random(seed);
            var noiseX = (float)rng.NextDouble() * 50f;
            var noiseY = (float)rng.NextDouble() * 50f;

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            // Where the surface is, before any grain is added. t = 0 is the top, 1 is the rim.
            // Two noise bands: a fine wobble and a slow lump, so the heap is uneven, not a cone.
            Vector3 Surface(float angle, float t)
            {
                var wobble = Mathf.PerlinNoise(
                    noiseX + Mathf.Cos(angle) * 1.6f,
                    noiseY + Mathf.Sin(angle) * 1.6f + t * 2.4f) - 0.5f;
                var lump = Mathf.PerlinNoise(
                    noiseX * 0.45f + Mathf.Cos(angle) * 0.85f,
                    noiseY * 0.45f + Mathf.Sin(angle) * 0.85f) - 0.5f;
                // Fine band: the graininess of the heap, one facet per lump of sand.
                var grain = Mathf.PerlinNoise(
                    noiseX + Mathf.Cos(angle) * 6.5f,
                    noiseY + Mathf.Sin(angle) * 6.5f + t * 13f) - 0.5f;

                // A small flat top (10% of the radius) keeps the pile from ending in a spike.
                var r = radius * (0.1f + 0.9f * Mathf.Pow(t, 0.74f))
                        * (1f + (wobble * 0.14f + lump * 0.11f + grain * 0.04f) * noiseScale);
                var y = t >= 1f
                    ? 0f
                    : height * Mathf.Pow(1f - t, 1.05f) * (1f + (wobble * 0.18f + lump * 0.26f) * noiseScale)
                      + height * grain * 0.02f * noiseScale;
                return new Vector3(Mathf.Cos(angle) * r, Mathf.Max(0f, y), Mathf.Sin(angle) * r);
            }

            // Mound grid: row 0 is the small top ring, row "rings" is the rim on the ground.
            var grid = new Vector3[rings + 1][];
            for (var r = 0; r <= rings; r++)
            {
                grid[r] = new Vector3[segments];
                for (var s = 0; s < segments; s++)
                {
                    var angle = s / (float)segments * Mathf.PI * 2f;
                    grid[r][s] = Surface(angle, r / (float)rings);
                }
            }

            // Close the small top ring with a flat cap through its centre.
            var capCentre = Vector3.zero;
            for (var s = 0; s < segments; s++) capCentre += grid[0][s];
            capCentre /= segments;

            for (var s = 0; s < segments; s++)
            {
                var next = (s + 1) % segments;
                AddOutward(vertices, uvs, triangles, capCentre, grid[0][s], grid[0][next], Vector3.up);
            }

            for (var r = 0; r < rings; r++)
            {
                for (var s = 0; s < segments; s++)
                {
                    var next = (s + 1) % segments;
                    var a = grid[r][s];
                    var b = grid[r][next];
                    var c = grid[r + 1][s];
                    var d = grid[r + 1][next];

                    var outward = new Vector3((a.x + d.x), 0.35f * height, (a.z + d.z));
                    AddOutward(vertices, uvs, triangles, a, c, b, outward);
                    AddOutward(vertices, uvs, triangles, b, c, d, outward);
                }
            }

            // A thin spill of grains at the foot of the pile. The heap itself gets its
            // grainy look from the surface facets, so these only soften the rim.
            for (var i = 0; i < grainCount; i++)
            {
                var angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

                var size = Mathf.Lerp(0.03f, 0.07f, (float)rng.NextDouble());
                var reach = radius * (1f + (float)rng.NextDouble() * 0.22f);
                var center = radial * reach + Vector3.up * (size * 0.25f);

                AddGrain(vertices, uvs, triangles, center, size, rng);
            }

            var mesh = new Mesh { name = "SandPile" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Adds a flat-shaded triangle whose front face points away from the pile.</summary>
        static void AddOutward(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            // Unity's front face is the side where cross(b - a, c - a) points, which is
            // also the side RecalculateNormals lights. Keep that cross pointing outward.
            var normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, outward) < 0f) (b, c) = (c, b);

            AddTriangle(vertices, uvs, triangles, a, b, c);
        }

        static void AddTriangle(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c)
        {
            var start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);

            var u = (a.z + b.z + c.z) * 0.15f;
            var v = (a.x + b.x + c.x) * 0.15f;
            uvs.Add(new Vector2(u, v));
            uvs.Add(new Vector2(u + 0.15f, v));
            uvs.Add(new Vector2(u, v + 0.15f));

            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        /// <summary>One grain: a small irregular block, so a heap of them looks like clumped sand.</summary>
        static void AddGrain(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
            Vector3 center, float size, System.Random rng)
        {
            var extents = new Vector3(
                size * Mathf.Lerp(0.85f, 1.3f, (float)rng.NextDouble()),
                size * Mathf.Lerp(0.5f, 0.9f, (float)rng.NextDouble()),
                size * Mathf.Lerp(0.85f, 1.3f, (float)rng.NextDouble()));

            var rotation = Quaternion.Euler(
                Mathf.Lerp(-20f, 20f, (float)rng.NextDouble()),
                (float)rng.NextDouble() * 360f,
                Mathf.Lerp(-20f, 20f, (float)rng.NextDouble()));

            // Corners walk around the box: bottom 0-3, top 4-7, in matching order.
            var signs = new[]
            {
                new Vector3(-1f, -1f, -1f), new Vector3(1f, -1f, -1f),
                new Vector3(1f, -1f, 1f), new Vector3(-1f, -1f, 1f),
                new Vector3(-1f, 1f, -1f), new Vector3(1f, 1f, -1f),
                new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, 1f)
            };

            var corners = new Vector3[8];
            for (var i = 0; i < 8; i++)
            {
                var sign = signs[i];

                var jitter = new Vector3(
                    Mathf.Lerp(0.82f, 1.12f, (float)rng.NextDouble()),
                    Mathf.Lerp(0.82f, 1.12f, (float)rng.NextDouble()),
                    Mathf.Lerp(0.82f, 1.12f, (float)rng.NextDouble()));

                corners[i] = center + rotation * Vector3.Scale(sign, Vector3.Scale(extents, jitter));
            }

            // Six faces, each split into two triangles that point away from the grain centre.
            var faces = new[,] { { 0, 1, 2, 3 }, { 4, 5, 6, 7 }, { 3, 2, 6, 7 }, { 1, 0, 4, 5 }, { 2, 1, 5, 6 }, { 0, 3, 7, 4 } };
            for (var f = 0; f < 6; f++)
            {
                var a = corners[faces[f, 0]];
                var b = corners[faces[f, 1]];
                var c = corners[faces[f, 2]];
                var d = corners[faces[f, 3]];
                var outward = (a + b + c + d) * 0.25f - center;

                AddOutward(vertices, uvs, triangles, a, b, c, outward);
                AddOutward(vertices, uvs, triangles, a, c, d, outward);
            }
        }
    }
}
