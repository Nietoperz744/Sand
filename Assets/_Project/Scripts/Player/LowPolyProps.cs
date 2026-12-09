using System.Collections.Generic;
using UnityEngine;

namespace Sandglass.Player
{
    /// <summary>
    /// Builds the low-poly first person hand and shovel from code, out of boxes and
    /// cylinders. Flat shading, so they read like simulator props without any textures.
    /// </summary>
    public static class LowPolyProps
    {
        /// <summary>
        /// Right hand: palm, four curled fingers, thumb and a wrist stub. The fingers point
        /// +Z (away from the eye), the palm faces down, so the fist wraps a shaft in front.
        /// </summary>
        public static Mesh Hand()
        {
            var b = new Builder();

            b.Box(new Vector3(0f, 0f, 0.060f), new Vector3(0.100f, 0.050f, 0.110f));
            b.Box(new Vector3(0f, 0f, -0.018f), new Vector3(0.074f, 0.050f, 0.050f));
            // Forearm, so the hand is not a floating block at the screen edge.
            b.Box(new Vector3(0f, -0.016f, -0.150f), new Vector3(0.062f, 0.068f, 0.220f),
                Quaternion.Euler(7f, 0f, 0f));

            for (var i = 0; i < 4; i++)
            {
                var x = -0.036f + i * 0.024f;
                var length = i == 0 ? 0.070f : i == 1 ? 0.078f : i == 2 ? 0.074f : 0.060f;

                // Knuckles reach forward, then curl down around the handle.
                b.Box(new Vector3(x, 0.002f, 0.115f + length * 0.30f),
                    new Vector3(0.020f, 0.034f, length * 0.60f));

                b.Box(new Vector3(x, -0.024f, 0.118f + length * 0.60f),
                    new Vector3(0.020f, 0.034f, length * 0.34f), Quaternion.Euler(-42f, 0f, 0f));
            }

            // Thumb comes in from the side, over the fingers.
            b.Box(new Vector3(-0.056f, -0.010f, 0.085f), new Vector3(0.026f, 0.030f, 0.080f),
                Quaternion.Euler(0f, 36f, 0f));

            return b.Build("Hand");
        }

        /// <summary>Shovel shaft with a grip at the top. Shaft runs down -Y from the fist.</summary>
        public static Mesh ShovelShaft()
        {
            var b = new Builder();
            b.Cylinder(new Vector3(0f, -0.12f, 0f), 0.014f, 0.56f, 8);
            b.Cylinder(new Vector3(0f, 0.19f, 0f), 0.021f, 0.12f, 8);
            return b.Build("ShovelShaft");
        }

        /// <summary>Small flat scoop blade at the end of the shaft.</summary>
        public static Mesh ShovelBlade()
        {
            var b = new Builder();

            // Bottom plate, tilted slightly up at the front so sand stays in.
            b.Box(new Vector3(0f, -0.40f, 0.10f), new Vector3(0.19f, 0.014f, 0.20f), Quaternion.Euler(-8f, 0f, 0f));
            b.Box(new Vector3(0f, -0.34f, 0.02f), new Vector3(0.19f, 0.10f, 0.014f));
            b.Box(new Vector3(-0.088f, -0.355f, 0.10f), new Vector3(0.014f, 0.075f, 0.20f));
            b.Box(new Vector3(0.088f, -0.355f, 0.10f), new Vector3(0.014f, 0.075f, 0.20f));

            return b.Build("ShovelBlade");
        }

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

            public void Cylinder(Vector3 baseCenter, float radius, float height, int sides)
            {
                for (var i = 0; i < sides; i++)
                {
                    var a0 = i / (float)sides * Mathf.PI * 2f;
                    var a1 = (i + 1) / (float)sides * Mathf.PI * 2f;

                    var b0 = baseCenter + new Vector3(Mathf.Cos(a0) * radius, -height * 0.5f, Mathf.Sin(a0) * radius);
                    var b1 = baseCenter + new Vector3(Mathf.Cos(a1) * radius, -height * 0.5f, Mathf.Sin(a1) * radius);
                    var t0 = baseCenter + new Vector3(Mathf.Cos(a0) * radius, height * 0.5f, Mathf.Sin(a0) * radius);
                    var t1 = baseCenter + new Vector3(Mathf.Cos(a1) * radius, height * 0.5f, Mathf.Sin(a1) * radius);

                    var outward = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), 0f, Mathf.Sin((a0 + a1) * 0.5f));
                    Quad(b0, b1, t1, t0, outward);

                    Triangle(baseCenter + Vector3.down * (height * 0.5f), b0, b1, Vector3.down);
                    Triangle(baseCenter + Vector3.up * (height * 0.5f), t0, t1, Vector3.up);
                }
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Triangle(a, b, c, outward);
                Triangle(a, c, d, outward);
            }

            void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                // Unity's front face is the side where cross(b - a, c - a) points.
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
