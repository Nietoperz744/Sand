using System.Collections.Generic;
using UnityEngine;

namespace Sandglass.Game
{
    /// <summary>
    /// Small flat-shaded meshes and materials made at runtime: coins, finds, signs,
    /// the furnace and the hut. No imported art, so the whole beach game works from code.
    /// </summary>
    public static class GameMeshes
    {
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        /// <summary>A flat colour material, cached so props share one.</summary>
        public static Material Solid(Color color, float smoothness = 0.08f)
        {
            var key = "s" + ColorUtility.ToHtmlStringRGB(color) + "_" + smoothness.ToString("F2");
            if (Materials.TryGetValue(key, out var cached) && cached != null) return cached;

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Solid_" + key };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            Materials[key] = mat;
            return mat;
        }

        /// <summary>A material that shines on its own, for glints and furnace mouths.</summary>
        public static Material Glow(Color color, float strength = 2.5f)
        {
            var key = "g" + ColorUtility.ToHtmlStringRGB(color) + "_" + strength.ToString("F2");
            if (Materials.TryGetValue(key, out var cached) && cached != null) return cached;

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Glow_" + key };
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_EmissionColor", color * strength);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetFloat("_Smoothness", 0.6f);
            Materials[key] = mat;
            return mat;
        }

        /// <summary>Creates a prop object with one mesh and one material.</summary>
        public static GameObject Prop(string name, Transform parent, Mesh mesh, Material material,
            Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go;
        }

        public static Mesh Box(Vector3 size)
        {
            var b = new Builder();
            b.Box(Vector3.zero, size, Quaternion.identity);
            return b.Build("Box");
        }

        public static Mesh Post(float height, float width)
        {
            var b = new Builder();
            b.Box(new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, width), Quaternion.identity);
            return b.Build("Post");
        }

        public static Mesh Disc(float radius, float thickness, int sides = 12)
        {
            var b = new Builder();
            b.Lathe(new[]
            {
                new Vector2(0.001f, 0f),
                new Vector2(radius, 0f),
                new Vector2(radius, thickness),
                new Vector2(0.001f, thickness)
            }, sides, Vector3.zero, Vector3.one);
            return b.Build("Disc");
        }

        /// <summary>Faceted ball, squashed and jittered. Used for finds and stone.</summary>
        public static Mesh Blob(int seed, Vector3 scale, int sides = 8, int rings = 5, float jitter = 0.12f)
        {
            var rng = new System.Random(seed);
            var b = new Builder();
            b.Sphere(scale, sides, rings, jitter, rng);
            return b.Build("Blob");
        }

        public static Mesh Bucket()
        {
            var b = new Builder();
            b.Lathe(new[]
            {
                new Vector2(0.060f, 0.00f),
                new Vector2(0.100f, 0.010f),
                new Vector2(0.128f, 0.030f),
                new Vector2(0.160f, 0.230f),
                new Vector2(0.170f, 0.245f),
                new Vector2(0.158f, 0.245f),
                new Vector2(0.148f, 0.040f),
                new Vector2(0.090f, 0.024f),
            }, 10, Vector3.zero, Vector3.one);
            return b.Build("Bucket");
        }

        /// <summary>Round stone kiln with a flat back, used by the furnace.</summary>
        public static Mesh Kiln()
        {
            var b = new Builder();
            b.Lathe(new[]
            {
                new Vector2(0.80f, 0.00f),
                new Vector2(0.86f, 0.20f),
                new Vector2(0.78f, 0.75f),
                new Vector2(0.62f, 1.10f),
                new Vector2(0.40f, 1.32f),
                new Vector2(0.16f, 1.40f),
                new Vector2(0.34f, 1.46f),
                new Vector2(0.30f, 1.52f),
            }, 12, Vector3.zero, Vector3.one);
            return b.Build("Kiln");
        }

        /// <summary>Thatched hut: walls and a layered roof.</summary>
        public static Mesh HutWalls(Vector3 size)
        {
            var b = new Builder();
            b.Box(new Vector3(0f, size.y * 0.5f, 0f), size, Quaternion.identity);
            return b.Build("HutWalls");
        }

        public static Mesh HutRoof(float radius, float height)
        {
            var b = new Builder();
            b.Lathe(new[]
            {
                new Vector2(radius, 0f),
                new Vector2(radius * 0.96f, 0.10f),
                new Vector2(radius * 0.66f, 0.10f + height * 0.45f),
                new Vector2(radius * 0.32f, 0.10f + height * 0.80f),
                new Vector2(0.001f, height + 0.10f),
            }, 12, Vector3.zero, Vector3.one);
            return b.Build("HutRoof");
        }

        /// <summary>A yard sign: two legs and a board. Origin on the ground.</summary>
        public static Mesh NoticeBoard()
        {
            var b = new Builder();
            b.Box(new Vector3(0f, 0.55f, 0f), new Vector3(0.10f, 1.10f, 0.10f), Quaternion.identity);
            b.Box(new Vector3(0f, 1.10f, 0f), new Vector3(1.50f, 0.85f, 0.08f), Quaternion.identity);
            b.Box(new Vector3(0f, 1.55f, 0f), new Vector3(1.66f, 0.09f, 0.16f), Quaternion.identity);
            b.Box(new Vector3(0f, 0.65f, 0f), new Vector3(1.66f, 0.09f, 0.16f), Quaternion.identity);
            return b.Build("NoticeBoard");
        }

        sealed class Builder
        {
            readonly List<Vector3> _vertices = new List<Vector3>();
            readonly List<Vector2> _uvs = new List<Vector2>();
            readonly List<int> _triangles = new List<int>();

            public void Box(Vector3 center, Vector3 size, Quaternion rotation)
            {
                var half = size * 0.5f;
                var c = new Vector3[8];
                for (var i = 0; i < 8; i++)
                {
                    var sign = new Vector3(
                        (i & 1) == 0 ? -1f : 1f,
                        (i & 2) == 0 ? -1f : 1f,
                        (i & 4) == 0 ? -1f : 1f);
                    c[i] = center + rotation * Vector3.Scale(sign, half);
                }

                Quad(c[0], c[1], c[5], c[4], rotation * Vector3.down);
                Quad(c[2], c[3], c[7], c[6], rotation * Vector3.up);
                Quad(c[0], c[1], c[3], c[2], rotation * Vector3.back);
                Quad(c[4], c[5], c[7], c[6], rotation * Vector3.forward);
                Quad(c[0], c[2], c[6], c[4], rotation * Vector3.left);
                Quad(c[1], c[3], c[7], c[5], rotation * Vector3.right);
            }

            public void Sphere(Vector3 scale, int sides, int rings, float jitter, System.Random rng)
            {
                var grid = new Vector3[rings + 1][];
                for (var r = 0; r <= rings; r++)
                {
                    var phi = r / (float)rings * Mathf.PI;
                    grid[r] = new Vector3[sides];
                    for (var s = 0; s < sides; s++)
                    {
                        var theta = s / (float)sides * Mathf.PI * 2f;
                        var j = 1f + (float)(rng.NextDouble() * 2.0 - 1.0) * jitter;
                        var p = new Vector3(
                            Mathf.Sin(phi) * Mathf.Cos(theta) * scale.x,
                            Mathf.Cos(phi) * scale.y,
                            Mathf.Sin(phi) * Mathf.Sin(theta) * scale.z);
                        grid[r][s] = p * j;
                    }
                }

                for (var r = 0; r < rings; r++)
                {
                    for (var s = 0; s < sides; s++)
                    {
                        var next = (s + 1) % sides;
                        var a = grid[r][s];
                        var b = grid[r][next];
                        var c = grid[r + 1][s];
                        var d = grid[r + 1][next];
                        var outward = (a + b + c + d) * 0.25f;
                        Quad(a, b, c, d, outward);
                    }
                }
            }

            public void Lathe(Vector2[] profile, int sides, Vector3 center, Vector3 scale)
            {
                for (var s = 0; s < sides; s++)
                {
                    var a0 = s / (float)sides * Mathf.PI * 2f;
                    var a1 = (s + 1) / (float)sides * Mathf.PI * 2f;
                    var outward = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), 0f, Mathf.Sin((a0 + a1) * 0.5f));

                    for (var i = 0; i < profile.Length - 1; i++)
                    {
                        var p0 = profile[i];
                        var p1 = profile[i + 1];

                        var v00 = center + Vector3.Scale(new Vector3(Mathf.Cos(a0) * p0.x, p0.y, Mathf.Sin(a0) * p0.x), scale);
                        var v10 = center + Vector3.Scale(new Vector3(Mathf.Cos(a1) * p0.x, p0.y, Mathf.Sin(a1) * p0.x), scale);
                        var v11 = center + Vector3.Scale(new Vector3(Mathf.Cos(a1) * p1.x, p1.y, Mathf.Sin(a1) * p1.x), scale);
                        var v01 = center + Vector3.Scale(new Vector3(Mathf.Cos(a0) * p1.x, p1.y, Mathf.Sin(a0) * p1.x), scale);

                        Quad(v00, v10, v11, v01, outward);
                    }
                }
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Triangle(a, b, c, outward);
                Triangle(a, c, d, outward);
            }

            void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) (b, c) = (c, b);

                var start = _vertices.Count;
                _vertices.Add(a);
                _vertices.Add(b);
                _vertices.Add(c);

                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(1f, 0f));
                _uvs.Add(new Vector2(0f, 1f));

                _triangles.Add(start);
                _triangles.Add(start + 1);
                _triangles.Add(start + 2);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_vertices);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
