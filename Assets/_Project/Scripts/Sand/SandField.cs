using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sandglass.Sand
{
    /// <summary>
    /// A heightfield sand pile. Heights live in a square grid, one mesh is built from them,
    /// and a brush lowers cells under the cursor. No MeshCollider: the character samples
    /// the surface with SampleHeight instead.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SandField : MonoBehaviour
    {
        [Header("Shape")]
        [Tooltip("Side length in world units.")]
        [SerializeField] float size = 34f;
        [Tooltip("Vertices per side. 129 = 16,641 vertices.")]
        [SerializeField, Range(17, 257)] int resolution = 129;
        [Tooltip("Height of the centre of the pile in metres. 0 makes a flat beach.")]
        [SerializeField] float peakHeight = 6.5f;
        [Tooltip("Flat thickness of sand in metres. A flat beach needs some, so a scoop can dig.")]
        [SerializeField] float baseHeight = 0f;
        [Tooltip("Random seed for the pile shape. Same seed always gives the same pile.")]
        [SerializeField] int seed = 1337;

        [Header("Pile site")]
        [Tooltip("World XZ centre of the pile mound. Only used when the mound radius is above 0.")]
        [SerializeField] Vector2 moundCenter = new Vector2(4.8f, -15f);
        [Tooltip("Radius of the pile mound in metres. 0 uses the old whole-field dome.")]
        [SerializeField] float moundRadius;

        [Header("Dig area")]
        [Tooltip("Only this circle can be dug. World XZ. A radius of 0 allows the whole field.")]
        [SerializeField] Vector2 digCenter = new Vector2(4.8f, -15f);
        [Tooltip("Radius of the dig area in metres.")]
        [SerializeField] float digRadius;

        [Header("Deformation")]
        [Tooltip("Largest allowed height difference between two neighbouring cells.")]
        [SerializeField] float maxSlope = 0.75f;
        [Tooltip("Slope relaxation passes after each brush stroke.")]
        [SerializeField, Range(0, 8)] int relaxIterations = 3;

        [Header("Rebuild")]
        [Tooltip("How often the visual mesh is rebuilt while the sand changes, per second.")]
        [SerializeField] float meshRebuildRate = 15f;

        /// <summary>Raised after a brush stroke: the point and the volume of sand removed.</summary>
        public event Action<Vector3, float> Brushed;
        /// <summary>Raised by surface removal only, not by pouring sand back in.</summary>
        public event Action<Vector3, float> Dug;

        Vector3[] _vertices;
        Vector2[] _uvs;
        int[] _triangles;
        Mesh _mesh;

        float[] _heights;
        float[] _initialHeights;
        float[] _dirtyHeights;

        float _cellSize;
        float _originX;
        float _originZ;

        bool _dirty;
        float _nextRebuildTime;

        public float Size => size;
        public float CellSize => _cellSize;
        public int Resolution => resolution;
        public float BaseHeight => baseHeight;
        public float PeakHeight => peakHeight;
        public float MoundRadius => moundRadius;
        public Vector2 DigCenter => digCenter;
        public float DigRadius => digRadius;
        public Bounds WorldBounds => new Bounds(transform.position + Vector3.up * (peakHeight * 0.5f),
            new Vector3(size, peakHeight * 2f, size));

        void Awake()
        {
            if (_mesh == null) Generate();
        }

        void LateUpdate()
        {
            if (!_dirty || Time.time < _nextRebuildTime) return;
            _dirty = false;
            _nextRebuildTime = Time.time + 1f / Mathf.Max(1f, meshRebuildRate);
            RebuildMesh();
        }

        /// <summary>Builds the pile from scratch: heights, mesh, base plate.</summary>
        public void Generate()
        {
            ResolveGrid();

            var n = resolution;
            _heights = new float[n * n];
            _dirtyHeights = new float[n * n];

            var rng = new System.Random(seed);
            var offsetX = (float)rng.NextDouble() * 100f;
            var offsetZ = (float)rng.NextDouble() * 100f;

            for (var z = 0; z < n; z++)
            {
                for (var x = 0; x < n; x++)
                {
                    var u = (x / (float)(n - 1)) * 2f - 1f;
                    var v = (z / (float)(n - 1)) * 2f - 1f;

                    float mound;
                    var noiseScale = 0.10f;

                    if (moundRadius > 0f)
                    {
                        // A dune at the pile site: smooth foot, smooth top, steep in the middle.
                        var worldX = transform.position.x + _originX + x * _cellSize;
                        var worldZ = transform.position.z + _originZ + z * _cellSize;
                        var dx = worldX - moundCenter.x;
                        var dz = worldZ - moundCenter.y;
                        var t = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dz * dz) / moundRadius);
                        mound = t * t * (3f - 2f * t);
                        noiseScale = 0.05f;
                    }
                    else
                    {
                        // Big rounded mound over the whole field, flattened a little on top.
                        var d = Mathf.Sqrt(u * u + v * v);
                        mound = Mathf.Pow(Mathf.Clamp01(1f - d), 1.35f);
                        mound = Mathf.Pow(mound, 0.75f);
                    }

                    // Gentle noise so the silhouette is not a perfect dome.
                    var noise = Mathf.PerlinNoise(offsetX + u * 2.2f, offsetZ + v * 2.2f) - 0.5f;

                    var h = baseHeight + (mound + noise * noiseScale * mound) * peakHeight;
                    _heights[z * n + x] = Mathf.Max(baseHeight, h);
                }
            }

            // Keep the generated surface as the reference for measuring actual excavation.
            _initialHeights = (float[])_heights.Clone();

            if (_mesh == null)
            {
                _mesh = new Mesh { name = "SandHeightfield" };
                _mesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = _mesh;
            }

            BuildMeshData();
            RebuildMesh();
        }

        void ResolveGrid()
        {
            _cellSize = size / (resolution - 1);
            _originX = -size * 0.5f;
            _originZ = -size * 0.5f;
        }

        void BuildMeshData()
        {
            var n = resolution;
            var vertCount = n * n;
            _mesh.indexFormat = vertCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;

            _vertices = new Vector3[vertCount];
            _uvs = new Vector2[vertCount];

            for (var z = 0; z < n; z++)
            {
                for (var x = 0; x < n; x++)
                {
                    var i = z * n + x;
                    _vertices[i] = new Vector3(_originX + x * _cellSize, _heights[i], _originZ + z * _cellSize);
                    _uvs[i] = new Vector2(x / (float)(n - 1), z / (float)(n - 1));
                }
            }

            _triangles = new int[(n - 1) * (n - 1) * 6];
            var t = 0;
            for (var z = 0; z < n - 1; z++)
            {
                for (var x = 0; x < n - 1; x++)
                {
                    var i = z * n + x;
                    _triangles[t++] = i;
                    _triangles[t++] = i + n;
                    _triangles[t++] = i + 1;

                    _triangles[t++] = i + 1;
                    _triangles[t++] = i + n;
                    _triangles[t++] = i + n + 1;
                }
            }
        }

        void RebuildMesh()
        {
            var n = resolution;
            for (var i = 0; i < _vertices.Length; i++)
                _vertices[i].y = _heights[i];

            _mesh.Clear();
            _mesh.vertices = _vertices;
            _mesh.uv = _uvs;
            _mesh.triangles = _triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        /// <summary>Surface height at a world XZ position. Returns 0 outside the field.</summary>
        public float SampleHeight(float worldX, float worldZ)
        {
            if (_heights == null) return transform.position.y;

            var n = resolution;
            var lx = (worldX - transform.position.x - _originX) / _cellSize;
            var lz = (worldZ - transform.position.z - _originZ) / _cellSize;
            if (lx < 0f || lz < 0f || lx > n - 1.001f || lz > n - 1.001f) return 0f;

            var x0 = Mathf.FloorToInt(lx);
            var z0 = Mathf.FloorToInt(lz);
            var fx = lx - x0;
            var fz = lz - z0;

            var h00 = _heights[z0 * n + x0];
            var h10 = _heights[z0 * n + x0 + 1];
            var h01 = _heights[(z0 + 1) * n + x0];
            var h11 = _heights[(z0 + 1) * n + x0 + 1];

            var h0 = Mathf.Lerp(h00, h10, fx);
            var h1 = Mathf.Lerp(h01, h11, fx);
            return transform.position.y + Mathf.Lerp(h0, h1, fz);
        }

        /// <summary>True when the point is inside the field's footprint.</summary>
        public bool Contains(float worldX, float worldZ)
        {
            var local = new Vector3(worldX - transform.position.x, 0f, worldZ - transform.position.z);
            return Mathf.Abs(local.x) <= size * 0.5f && Mathf.Abs(local.z) <= size * 0.5f;
        }

        /// <summary>
        /// Removes sand in a circle around a world point. Falloff is smooth so the hole
        /// has soft edges. Returns the volume removed in cubic metres (approximate).
        /// </summary>
        public float Scoop(Vector3 worldPoint, float radius, float depth)
        {
            if (_heights == null) return 0f;
            if (!CanDig(worldPoint.x, worldPoint.z)) return 0f;

            ResolveGrid();
            var n = resolution;

            // Work in the field's local space, then convert to grid indices.
            var localX = worldPoint.x - transform.position.x;
            var localZ = worldPoint.z - transform.position.z;
            var gridX = (localX - _originX) / _cellSize;
            var gridZ = (localZ - _originZ) / _cellSize;

            var minX = Mathf.Max(0, Mathf.FloorToInt(gridX - radius / _cellSize));
            var maxX = Mathf.Min(n - 1, Mathf.CeilToInt(gridX + radius / _cellSize));
            var minZ = Mathf.Max(0, Mathf.FloorToInt(gridZ - radius / _cellSize));
            var maxZ = Mathf.Min(n - 1, Mathf.CeilToInt(gridZ + radius / _cellSize));
            if (minX > maxX || minZ > maxZ) return 0f;

            var removed = 0f;

            for (var z = minZ; z <= maxZ; z++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var i = z * n + x;
                    var dx = _originX + x * _cellSize - localX;
                    var dz = _originZ + z * _cellSize - localZ;
                    var dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist > radius) continue;

                    var falloff = Mathf.SmoothStep(0f, 1f, 1f - dist / radius);
                    var before = _heights[i];
                    var after = Mathf.Max(baseHeight, before - depth * falloff);
                    removed += (before - after) * _cellSize * _cellSize;
                    _heights[i] = after;
                }
            }

            Relax(minX, maxX, minZ, maxZ);
            _dirty = true;
            Brushed?.Invoke(worldPoint, removed);
            Dug?.Invoke(worldPoint, removed);
            return removed;
        }

        /// <summary>
        /// Pours sand back in a circle around a world point and lets it settle into a small
        /// mound. Returns the volume added in cubic metres.
        /// </summary>
        public float Deposit(Vector3 worldPoint, float radius, float volume)
        {
            if (_heights == null || volume <= 0f) return 0f;

            worldPoint = ClampToDigArea(worldPoint);
            ResolveGrid();
            var n = resolution;

            var localX = worldPoint.x - transform.position.x;
            var localZ = worldPoint.z - transform.position.z;
            var gridX = (localX - _originX) / _cellSize;
            var gridZ = (localZ - _originZ) / _cellSize;

            var minX = Mathf.Max(0, Mathf.FloorToInt(gridX - radius / _cellSize));
            var maxX = Mathf.Min(n - 1, Mathf.CeilToInt(gridX + radius / _cellSize));
            var minZ = Mathf.Max(0, Mathf.FloorToInt(gridZ - radius / _cellSize));
            var maxZ = Mathf.Min(n - 1, Mathf.CeilToInt(gridZ + radius / _cellSize));
            if (minX > maxX || minZ > maxZ) return 0f;

            var cellArea = _cellSize * _cellSize;

            // First pass: total weight, so the volume can be spread evenly over the cells.
            var weightSum = 0f;
            for (var z = minZ; z <= maxZ; z++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var dx = _originX + x * _cellSize - localX;
                    var dz = _originZ + z * _cellSize - localZ;
                    var dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist > radius) continue;
                    weightSum += Mathf.SmoothStep(0f, 1f, 1f - dist / radius) * cellArea;
                }
            }

            if (weightSum <= 0f) return 0f;

            var scale = volume / weightSum;
            for (var z = minZ; z <= maxZ; z++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var dx = _originX + x * _cellSize - localX;
                    var dz = _originZ + z * _cellSize - localZ;
                    var dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist > radius) continue;

                    var falloff = Mathf.SmoothStep(0f, 1f, 1f - dist / radius);
                    _heights[z * n + x] += falloff * scale;
                }
            }

            Relax(minX, maxX, minZ, maxZ);
            _dirty = true;
            Brushed?.Invoke(worldPoint, volume);
            return volume;
        }

        /// <summary>Builds the pile mound at a world spot, then rebuilds the mesh.</summary>
        public void BuildPileMound(float worldX, float worldZ, float radius, float height)
        {
            moundCenter = new Vector2(worldX, worldZ);
            moundRadius = Mathf.Max(0.5f, radius);
            peakHeight = Mathf.Max(0f, height);
            Generate();
        }

        /// <summary>Only this circle can be dug. A radius of 0 allows the whole field.</summary>
        public void SetDigArea(Vector2 worldCenter, float radius)
        {
            digCenter = worldCenter;
            digRadius = Mathf.Max(0f, radius);
        }

        /// <summary>True when the world point is inside the dig area.</summary>
        public bool CanDig(float worldX, float worldZ)
        {
            if (digRadius <= 0f) return true;
            var dx = worldX - digCenter.x;
            var dz = worldZ - digCenter.y;
            return dx * dx + dz * dz <= digRadius * digRadius;
        }

        /// <summary>Moves a world point to the nearest spot inside the dig area.</summary>
        public Vector3 ClampToDigArea(Vector3 worldPoint)
        {
            if (digRadius <= 0f) return worldPoint;

            var dx = worldPoint.x - digCenter.x;
            var dz = worldPoint.z - digCenter.y;
            var d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d <= digRadius) return worldPoint;

            var k = Mathf.Max(0f, digRadius - 0.05f) / d;
            return new Vector3(digCenter.x + dx * k, worldPoint.y, digCenter.y + dz * k);
        }

        /// <summary>Lifts the surface in a soft circle. Used for the dome over a buried find.</summary>
        public void RaiseAt(float worldX, float worldZ, float amount, float radius)
        {
            if (_heights == null || amount <= 0f) return;

            ResolveGrid();
            var n = resolution;
            var gridX = (worldX - transform.position.x - _originX) / _cellSize;
            var gridZ = (worldZ - transform.position.z - _originZ) / _cellSize;

            var minX = Mathf.Max(0, Mathf.FloorToInt(gridX - radius / _cellSize));
            var maxX = Mathf.Min(n - 1, Mathf.CeilToInt(gridX + radius / _cellSize));
            var minZ = Mathf.Max(0, Mathf.FloorToInt(gridZ - radius / _cellSize));
            var maxZ = Mathf.Min(n - 1, Mathf.CeilToInt(gridZ + radius / _cellSize));

            for (var z = minZ; z <= maxZ; z++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var dx = _originX + x * _cellSize - (worldX - transform.position.x);
                    var dz = _originZ + z * _cellSize - (worldZ - transform.position.z);
                    var dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist > radius) continue;

                    _heights[z * n + x] += amount * Mathf.SmoothStep(0f, 1f, 1f - dist / radius);
                }
            }

            _dirty = true;
        }

        /// <summary>Captures the current surface as the undug reference shape.</summary>
        public void CaptureBaseline()
        {
            if (_heights != null) _initialHeights = (float[])_heights.Clone();
        }

        /// <summary>Deepest current excavation below the original surface, in metres.</summary>
        public float DeepestExcavationDepth()
        {
            if (_heights == null || _initialHeights == null || _initialHeights.Length != _heights.Length)
                return 0f;

            var deepest = 0f;
            for (var i = 0; i < _heights.Length; i++)
                deepest = Mathf.Max(deepest, _initialHeights[i] - _heights[i]);
            return deepest;
        }

        /// <summary>Deepest point of the sand, in the same space as SampleHeight.</summary>
        public float LowestHeight()
        {
            if (_heights == null) return 0f;

            var low = float.MaxValue;
            for (var i = 0; i < _heights.Length; i++)
                if (_heights[i] < low) low = _heights[i];
            return transform.position.y + low;
        }

        /// <summary>Packs heights into bytes using the range supplied by the save format.</summary>
        public byte[] ExportHeights() => ExportHeights(0f, 3f);

        public byte[] ExportHeights(float minimumHeight, float heightRange)
        {
            if (_heights == null) return new byte[0];

            heightRange = Mathf.Max(0.01f, heightRange);
            var data = new byte[_heights.Length];
            for (var i = 0; i < _heights.Length; i++)
            {
                var normalized = (_heights[i] - minimumHeight) / heightRange;
                data[i] = (byte)Mathf.Clamp(Mathf.RoundToInt(normalized * 255f), 0, 255);
            }
            return data;
        }

        /// <summary>Puts saved heights back and rebuilds the mesh once.</summary>
        public void ImportHeights(byte[] data) => ImportHeights(data, 0f, 3f);

        public void ImportHeights(byte[] data, float minimumHeight, float heightRange)
        {
            if (_heights == null || data == null || data.Length != _heights.Length) return;

            heightRange = Mathf.Max(0.01f, heightRange);
            for (var i = 0; i < _heights.Length; i++)
                _heights[i] = minimumHeight + data[i] / 255f * heightRange;

            _dirty = true;
            RebuildMesh();
        }

        /// <summary>Forces the visual mesh to match the heights now.</summary>
        public void RefreshMesh()
        {
            if (_heights != null) RebuildMesh();
        }

        /// <summary>Lets sand slide into the hole so the pile keeps a natural angle.</summary>
        void Relax(int minX, int maxX, int minZ, int maxZ)
        {
            var n = resolution;
            var pad = 2;
            minX = Mathf.Max(0, minX - pad);
            maxX = Mathf.Min(n - 1, maxX + pad);
            minZ = Mathf.Max(0, minZ - pad);
            maxZ = Mathf.Min(n - 1, maxZ + pad);

            var maxDrop = maxSlope * _cellSize;

            for (var pass = 0; pass < relaxIterations; pass++)
            {
                Array.Copy(_heights, _dirtyHeights, _heights.Length);

                for (var z = minZ; z <= maxZ; z++)
                {
                    for (var x = minX; x <= maxX; x++)
                    {
                        var i = z * n + x;

                        if (x + 1 <= maxX) Transfer(i, i + 1, maxDrop);
                        if (z + 1 <= maxZ) Transfer(i, i + n, maxDrop);
                    }
                }

                Array.Copy(_dirtyHeights, _heights, _heights.Length);
            }

            void Transfer(int a, int b, float maxDiff)
            {
                var diff = _dirtyHeights[a] - _dirtyHeights[b];
                if (Mathf.Abs(diff) <= maxDiff) return;

                var excess = (Mathf.Abs(diff) - maxDiff) * 0.5f;
                if (diff > 0f)
                {
                    _dirtyHeights[a] -= excess;
                    _dirtyHeights[b] += excess;
                }
                else
                {
                    _dirtyHeights[a] += excess;
                    _dirtyHeights[b] -= excess;
                }
            }
        }

        void OnValidate()
        {
            if (Application.isPlaying && _heights != null) Generate();
        }
    }
}
