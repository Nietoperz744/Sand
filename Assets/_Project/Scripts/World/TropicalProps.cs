using System.Collections.Generic;
using UnityEngine;

namespace Sandglass.World
{
    /// <summary>
    /// Low poly tropical props built from code: a thatched selling stand with cloth
    /// banners, crates and clay pots. Flat shaded, so it needs no textures.
    /// All meshes have their pivot on the ground at the stand centre, front faces +Z.
    /// </summary>
    public static class TropicalProps
    {
        /// <summary>Four tapered posts, counter slab, shelf and braces. Origin at the feet.</summary>
        public static Mesh StandFrame()
        {
            var b = new Builder();
            var xs = new[] { -1.2f, 1.2f };
            var zs = new[] { -0.42f, 0.42f };

            foreach (var x in xs)
            foreach (var z in zs)
                b.Frustum(new Vector3(x, 0f, z), 0.16f, 0.10f, 2.62f);

            // Counter top with a hanging front lip.
            b.Box(new Vector3(0f, 1.05f, 0f), new Vector3(2.62f, 0.10f, 1.00f));
            b.Box(new Vector3(0f, 0.95f, 0.50f), new Vector3(2.62f, 0.20f, 0.06f));

            // Low shelf for crates.
            b.Box(new Vector3(0f, 0.34f, 0f), new Vector3(2.46f, 0.06f, 0.84f));

            // Crossed side braces.
            foreach (var x in xs)
            {
                b.Box(new Vector3(x, 0.70f, 0f), new Vector3(0.06f, 0.92f, 0.09f), Quaternion.Euler(0f, 0f, 24f));
                b.Box(new Vector3(x, 0.70f, 0f), new Vector3(0.06f, 0.92f, 0.09f), Quaternion.Euler(0f, 0f, -24f));
            }

            // Head beams that carry the roof.
            b.Box(new Vector3(0f, 2.60f, -0.42f), new Vector3(2.44f, 0.10f, 0.10f));
            b.Box(new Vector3(0f, 2.60f, 0.42f), new Vector3(2.44f, 0.10f, 0.10f));

            return b.Build("StandFrame");
        }

        /// <summary>Layered palm thatch: three overlapping rows a side, fringe and ridge cap.</summary>
        public static Mesh ThatchRoof()
        {
            var b = new Builder();

            const float ridgeY = 2.98f;
            const float eaveY = 2.50f;
            const float eaveZ = 1.18f;
            const float halfWidth = 1.78f;

            var slope = Mathf.Atan2(ridgeY - eaveY, eaveZ) * Mathf.Rad2Deg;

            for (var s = 0; s < 2; s++)
            {
                var sign = s == 0 ? 1f : -1f;

                for (var row = 0; row < 3; row++)
                {
                    var u0 = row / 3f - 0.02f;
                    var u1 = (row + 1) / 3f + 0.10f;

                    var y = Mathf.Lerp(ridgeY, eaveY, (u0 + u1) * 0.5f) + row * 0.03f;
                    var z = sign * Mathf.Lerp(0.02f, eaveZ, (u0 + u1) * 0.5f);
                    var length = Mathf.Sqrt(Mathf.Pow(eaveZ, 2f) + Mathf.Pow(ridgeY - eaveY, 2f)) * (u1 - u0);

                    b.Box(new Vector3(0f, y, z), new Vector3(halfWidth * 2f, 0.055f, length),
                        Quaternion.Euler(sign * slope, 0f, 0f));
                }

                // Ragged fringe along the eave.
                for (var i = 0; i < 18; i++)
                {
                    var x = -halfWidth + 0.10f + i * (halfWidth * 2f - 0.2f) / 17f;
                    var y = eaveY - 0.02f;
                    var z = sign * (eaveZ + 0.04f);

                    b.Triangle(new Vector3(x - 0.09f, y, z), new Vector3(x + 0.09f, y, z),
                        new Vector3(x, y - 0.15f, z), new Vector3(0f, 0f, sign));
                }

                // Gable edge boards, so the roof does not end in mid air.
                b.Box(new Vector3(-halfWidth + 0.03f, (ridgeY + eaveY) * 0.5f, sign * eaveZ * 0.5f),
                    new Vector3(0.07f, 0.08f, eaveZ), Quaternion.Euler(0f, sign * 24f, 0f));
                b.Box(new Vector3(halfWidth - 0.03f, (ridgeY + eaveY) * 0.5f, sign * eaveZ * 0.5f),
                    new Vector3(0.07f, 0.08f, eaveZ), Quaternion.Euler(0f, -sign * 24f, 0f));
            }

            // Ridge cap.
            b.Box(new Vector3(0f, 3.01f, 0f), new Vector3(halfWidth * 2f + 0.06f, 0.09f, 0.30f));
            b.Frustum(new Vector3(0f, 3.05f, 0f), 0.26f, 0.10f, 0.10f);

            return b.Build("ThatchRoof");
        }

        /// <summary>Wavy cloth banner that hangs from its top edge, with a notched hem.</summary>
        public static Mesh BannerCloth()
        {
            var b = new Builder();

            var xs = new[] { -0.24f, -0.08f, 0.08f, 0.24f };
            var wave = new[] { -0.035f, 0.035f, -0.035f, 0.035f };
            var rows = new[] { 0f, -0.30f, -0.58f };
            var hem = new[] { -0.96f, -0.80f, -0.80f, -0.96f };

            for (var c = 0; c < xs.Length - 1; c++)
            {
                for (var r = 0; r < rows.Length; r++)
                {
                    var y0 = rows[r];
                    var y1 = r == rows.Length - 1 ? hem[c] : rows[r + 1];
                    var y1b = r == rows.Length - 1 ? hem[c + 1] : rows[r + 1];

                    var p00 = new Vector3(xs[c], y0, wave[c]);
                    var p10 = new Vector3(xs[c + 1], y0, wave[c + 1]);
                    var p01 = new Vector3(xs[c], y1, wave[c]);
                    var p11 = new Vector3(xs[c + 1], y1b, wave[c + 1]);

                    b.Both(p00, p10, p11);
                    b.Both(p00, p11, p01);
                }
            }

            // Small cloth loop at the top edge.
            b.Both(new Vector3(-0.05f, 0.04f, 0f), new Vector3(0.05f, 0.04f, 0f), new Vector3(0.05f, -0.02f, 0f));
            b.Both(new Vector3(-0.05f, 0.04f, 0f), new Vector3(0.05f, -0.02f, 0f), new Vector3(-0.05f, -0.02f, 0f));

            return b.Build("BannerCloth");
        }

        /// <summary>Hand painted board on two short legs. Origin at the foot of the legs.</summary>
        public static Mesh SignBoard()
        {
            var b = new Builder();
            var tilt = Quaternion.Euler(-14f, 0f, 0f);

            b.Box(new Vector3(0f, 0.34f, 0f), new Vector3(0.92f, 0.40f, 0.045f), tilt);

            // Frame strips.
            b.Box(new Vector3(0f, 0.55f, 0f), new Vector3(0.98f, 0.055f, 0.07f), tilt);
            b.Box(new Vector3(0f, 0.13f, 0f), new Vector3(0.98f, 0.055f, 0.07f), tilt);
            b.Box(new Vector3(-0.47f, 0.34f, 0f), new Vector3(0.055f, 0.42f, 0.07f), tilt);
            b.Box(new Vector3(0.47f, 0.34f, 0f), new Vector3(0.055f, 0.42f, 0.07f), tilt);

            // Legs.
            b.Frustum(new Vector3(-0.34f, 0f, 0.02f), 0.06f, 0.045f, 0.16f);
            b.Frustum(new Vector3(0.34f, 0f, 0.02f), 0.06f, 0.045f, 0.16f);

            return b.Build("SignBoard");
        }

        /// <summary>Open slatted crate.</summary>
        public static Mesh Crate()
        {
            var b = new Builder();
            const float w = 0.46f;
            const float h = 0.40f;
            const float t = 0.045f;

            b.Box(new Vector3(0f, t * 0.5f, 0f), new Vector3(w, t, w));

            // Corner posts.
            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
                b.Box(new Vector3(x * (w * 0.5f - t * 0.5f), h * 0.5f, z * (w * 0.5f - t * 0.5f)),
                    new Vector3(t, h, t));

            // Slats with gaps, so light passes through.
            foreach (var y in new[] { 0.12f, 0.28f })
            {
                b.Box(new Vector3(0f, y, w * 0.5f - t * 0.5f), new Vector3(w - t * 2f, 0.09f, t));
                b.Box(new Vector3(0f, y, -w * 0.5f + t * 0.5f), new Vector3(w - t * 2f, 0.09f, t));
                b.Box(new Vector3(w * 0.5f - t * 0.5f, y, 0f), new Vector3(t, 0.09f, w - t * 2f));
                b.Box(new Vector3(-w * 0.5f + t * 0.5f, y, 0f), new Vector3(t, 0.09f, w - t * 2f));
            }

            // Top rim.
            b.Box(new Vector3(0f, h, w * 0.5f - t * 0.5f), new Vector3(w, 0.05f, t));
            b.Box(new Vector3(0f, h, -w * 0.5f + t * 0.5f), new Vector3(w, 0.05f, t));
            b.Box(new Vector3(w * 0.5f - t * 0.5f, h, 0f), new Vector3(t, 0.05f, w));
            b.Box(new Vector3(-w * 0.5f + t * 0.5f, h, 0f), new Vector3(t, 0.05f, w));

            return b.Build("Crate");
        }

        /// <summary>Clay pot for the sand sample. Origin at its foot.</summary>
        public static Mesh SandPot()
        {
            var b = new Builder();
            b.Lathe(new[]
            {
                new Vector2(0.11f, 0f),
                new Vector2(0.17f, 0.025f),
                new Vector2(0.21f, 0.09f),
                new Vector2(0.215f, 0.19f),
                new Vector2(0.18f, 0.27f),
                new Vector2(0.145f, 0.31f),
                new Vector2(0.155f, 0.335f),
            }, 10);

            return b.Build("SandPot");
        }

        /// <summary>Shallow dome of sand that sits in the pot rim.</summary>
        public static Mesh SandDome()
        {
            var b = new Builder();
            b.Lathe(new[]
            {
                new Vector2(0.152f, 0f),
                new Vector2(0.150f, 0.03f),
                new Vector2(0.115f, 0.055f),
                new Vector2(0.055f, 0.068f),
                new Vector2(0f, 0.072f),
            }, 10);

            return b.Build("SandDome");
        }

        /// <summary>Curved palm frond: a spine with leaflets down each side.</summary>
        public static Mesh PalmFrond()
        {
            var b = new Builder();

            const int steps = 9;
            for (var i = 0; i < steps; i++)
            {
                var t0 = i / (float)steps;
                var t1 = (i + 1) / (float)steps;

                var p0 = Spine(t0);
                var p1 = Spine(t1);

                var width = Mathf.Sin(t0 * Mathf.PI) * 0.30f;
                var next = Mathf.Sin(t1 * Mathf.PI) * 0.30f;

                var left0 = p0 + new Vector3(-width, -width * 0.35f, 0f);
                var left1 = p1 + new Vector3(-next, -next * 0.35f, 0f);
                var right0 = p0 + new Vector3(width, -width * 0.35f, 0f);
                var right1 = p1 + new Vector3(next, -next * 0.35f, 0f);

                b.Both(p0, left0, left1);
                b.Both(p0, left1, p1);
                b.Both(p0, p1, right1);
                b.Both(p0, right1, right0);
            }

            return b.Build("PalmFrond");
        }

        static Vector3 Spine(float t) => new Vector3(0f, Mathf.Sin(t * Mathf.PI * 0.8f) * 0.22f - t * 0.35f - 0.60f, t * 1.15f);

        class Builder
        {
            readonly List<Vector3> _vertices = new List<Vector3>();
            readonly List<Vector2> _uvs = new List<Vector2>();
            readonly List<int> _triangles = new List<int>();

            public void Box(Vector3 center, Vector3 size, Quaternion rotation = default)
            {
                if (rotation == default) rotation = Quaternion.identity;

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

            /// <summary>Square post that narrows toward the top.</summary>
            public void Frustum(Vector3 baseCenter, float bottom, float top, float height,
                Quaternion rotation = default)
            {
                if (rotation == default) rotation = Quaternion.identity;

                var signs = new[]
                {
                    new Vector2(-1f, -1f), new Vector2(1f, -1f),
                    new Vector2(1f, 1f), new Vector2(-1f, 1f)
                };

                var b = new Vector3[4];
                var t = new Vector3[4];

                for (var i = 0; i < 4; i++)
                {
                    b[i] = baseCenter + rotation * new Vector3(signs[i].x * bottom * 0.5f, 0f, signs[i].y * bottom * 0.5f);
                    t[i] = baseCenter + rotation * new Vector3(signs[i].x * top * 0.5f, height, signs[i].y * top * 0.5f);
                }

                for (var i = 0; i < 4; i++)
                {
                    var j = (i + 1) % 4;
                    var outward = rotation * new Vector3(
                        (signs[i].x + signs[j].x) * 0.5f, 0f, (signs[i].y + signs[j].y) * 0.5f);
                    Quad(b[i], b[j], t[j], t[i], outward);
                }

                Quad(b[0], b[1], b[2], b[3], rotation * Vector3.down);
                Quad(t[0], t[1], t[2], t[3], rotation * Vector3.up);
            }

            /// <summary>Surface of revolution around Y. Profile points are (radius, height).</summary>
            public void Lathe(Vector2[] profile, int sides)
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

                        var v00 = new Vector3(Mathf.Cos(a0) * p0.x, p0.y, Mathf.Sin(a0) * p0.x);
                        var v10 = new Vector3(Mathf.Cos(a1) * p0.x, p0.y, Mathf.Sin(a1) * p0.x);
                        var v11 = new Vector3(Mathf.Cos(a1) * p1.x, p1.y, Mathf.Sin(a1) * p1.x);
                        var v01 = new Vector3(Mathf.Cos(a0) * p1.x, p1.y, Mathf.Sin(a0) * p1.x);

                        Quad(v00, v10, v11, v01, outward);
                    }

                    var foot = new Vector3(0f, profile[0].y, 0f);
                    var f0 = new Vector3(Mathf.Cos(a0) * profile[0].x, profile[0].y, Mathf.Sin(a0) * profile[0].x);
                    var f1 = new Vector3(Mathf.Cos(a1) * profile[0].x, profile[0].y, Mathf.Sin(a1) * profile[0].x);
                    Triangle(foot, f0, f1, Vector3.down);
                }
            }

            /// <summary>Adds the triangle with both windings, for thin cloth seen from both sides.</summary>
            public void Both(Vector3 a, Vector3 b, Vector3 c)
            {
                Push(a, b, c);
                Push(a, c, b);
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Triangle(a, b, c, outward);
                Triangle(a, c, d, outward);
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                // Unity's front face is the side where cross(b - a, c - a) points.
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) (b, c) = (c, b);
                Push(a, b, c);
            }

            void Push(Vector3 a, Vector3 b, Vector3 c)
            {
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
