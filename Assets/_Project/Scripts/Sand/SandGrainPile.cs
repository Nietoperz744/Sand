using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sandglass.Sand
{
    /// <summary>
    /// Draws the sand pile as grains. The pile holds millions of grains on paper: they are
    /// generated per spatial chunk from a seed, and only the chunks near the camera and
    /// inside its view are built and drawn. Each grain is a camera-facing quad that the
    /// shader shades as a small glossy ball, so a grain costs two triangles.
    /// </summary>
    public class SandGrainPile : MonoBehaviour
    {
        [Header("Pile shape")]
        [SerializeField] float radius = 4f;
        [SerializeField] float height = 2.8f;
        [Tooltip("How deep below the surface grains are filled, in metres.")]
        [SerializeField] float shellDepth = 0.12f;
        [SerializeField] int seed = 4242;

        [Header("Grains")]
        [SerializeField] float minGrainRadius = 0.009f;
        [SerializeField] float maxGrainRadius = 0.020f;
        [Tooltip("Grains per cubic metre of pile shell. This is what makes the pile count huge.")]
        [SerializeField] float grainsPerCubicMeter = 220000f;
        [SerializeField] Color lightSand = new Color(0.88f, 0.71f, 0.45f);
        [SerializeField] Color darkSand = new Color(0.60f, 0.42f, 0.22f);

        [Header("Streaming")]
        [Tooltip("Chunk side in metres. Smaller chunks cull better but cost more bookkeeping.")]
        [SerializeField] float chunkSize = 0.4f;
        [SerializeField] float maxDistance = 25f;
        [Tooltip("Most grains drawn in one frame.")]
        [SerializeField] int maxGrainsPerFrame = 500000;
        [SerializeField] int maxCachedChunks = 520;
        [SerializeField] int maxChunkBuildsPerFrame = 3;

        [Header("Ground")]
        [Tooltip("When set, grains follow this sand field instead of a fixed dome. The pile can then be dug.")]
        [SerializeField] SandField ground;

        [Header("Rendering")]
        [SerializeField] Material grainMaterial;
        [SerializeField] Color lightColor = new Color(1f, 0.92f, 0.76f);

        const int BatchSize = 1023;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int LightDirId = Shader.PropertyToID("_LightDirView");
        static readonly int LightColorId = Shader.PropertyToID("_LightColor");

        class Chunk
        {
            public Vector2Int coord;
            public Vector3 localOrigin;
            public Matrix4x4[] matrices;
            public Vector4[] colors;
            public int count;
            public float distance;
            public int lastUsedFrame;
        }

        readonly Dictionary<Vector2Int, Chunk> _built = new Dictionary<Vector2Int, Chunk>();
        readonly List<Chunk> _visible = new List<Chunk>();
        readonly Plane[] _planes = new Plane[6];
        readonly Matrix4x4[] _batchMatrices = new Matrix4x4[BatchSize];
        readonly Vector4[] _batchColors = new Vector4[BatchSize];

        Vector2Int[] _coords;
        Bounds[] _bounds;
        Vector3[] _localOrigins;
        int _gridSize;
        Mesh _quad;
        MaterialPropertyBlock _block;

        int _grainsDrawn;

        /// <summary>Grains drawn in the last frame. Useful to watch the streaming work.</summary>
        public int GrainsDrawn => _grainsDrawn;

        /// <summary>Pile radius in metres.</summary>
        public float Radius => radius;

        /// <summary>Pile height in metres.</summary>
        public float Height => height;

        /// <summary>How many chunks may be rebuilt in one frame while the sand changes.</summary>
        public int MaxChunkBuildsPerFrame
        {
            set => maxChunkBuildsPerFrame = Mathf.Max(1, value);
        }

        /// <summary>Makes the grains follow a sand field, so digging moves them.</summary>
        public void SetGround(SandField field)
        {
            if (ground != null) ground.Brushed -= OnGroundBrushed;
            ground = field;
            if (ground != null) ground.Brushed += OnGroundBrushed;

            _built.Clear();
        }

        void OnDestroy()
        {
            if (ground != null) ground.Brushed -= OnGroundBrushed;
        }

        void OnGroundBrushed(Vector3 worldPoint, float volume) => InvalidateNear(worldPoint);

        void InvalidateNear(Vector3 worldPoint)
        {
            if (_built.Count == 0) return;

            List<Vector2Int> drop = null;
            var radius = chunkSize * 4f;
            var radiusSquared = radius * radius;

            foreach (var pair in _built)
            {
                var origin = pair.Value.localOrigin;
                var center = transform.TransformPoint(origin + new Vector3(chunkSize * 0.5f, 0f, chunkSize * 0.5f));
                if ((center - worldPoint).sqrMagnitude > radiusSquared) continue;

                if (drop == null) drop = new List<Vector2Int>();
                drop.Add(pair.Key);
            }

            if (drop == null) return;
            foreach (var key in drop) _built.Remove(key);
        }

        void Awake()
        {
            BuildGrid();
            _quad = CreateQuad();
            _block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            Draw();
        }

        /// <summary>Builds the visible chunks and draws the grains for the current frame.</summary>
        public void Draw()
        {
            var camera = Camera.main;
            if (camera == null || grainMaterial == null) return;
            if (_quad == null) Awake();

            UpdateLighting(camera);
            GeometryUtility.CalculateFrustumPlanes(camera, _planes);

            var cameraPosition = camera.transform.position;
            var frame = Time.frameCount;
            var builds = 0;

            _visible.Clear();

            for (var i = 0; i < _bounds.Length; i++)
            {
                var bounds = _bounds[i];
                var distance = (bounds.center - cameraPosition).magnitude;
                if (distance > maxDistance + bounds.extents.magnitude) continue;
                if (!GeometryUtility.TestPlanesAABB(_planes, bounds)) continue;

                if (!_built.TryGetValue(_coords[i], out var chunk))
                {
                    if (builds >= maxChunkBuildsPerFrame) continue;
                    chunk = BuildChunk(i);
                    builds++;
                }

                chunk.distance = distance;
                chunk.lastUsedFrame = frame;
                _visible.Add(chunk);
            }

            _visible.Sort((a, b) => a.distance.CompareTo(b.distance));

            var budget = maxGrainsPerFrame;
            var used = 0;
            _grainsDrawn = 0;

            foreach (var chunk in _visible)
            {
                if (_grainsDrawn >= budget) break;

                var index = 0;
                while (index < chunk.count && _grainsDrawn < budget)
                {
                    var take = Mathf.Min(chunk.count - index,
                        Mathf.Min(BatchSize - used, budget - _grainsDrawn));

                    for (var k = 0; k < take; k++)
                    {
                        _batchMatrices[used + k] = chunk.matrices[index + k];
                        _batchColors[used + k] = chunk.colors[index + k];
                    }

                    used += take;
                    index += take;
                    _grainsDrawn += take;

                    if (used >= BatchSize)
                    {
                        Flush(used);
                        used = 0;
                    }
                }
            }

            if (used > 0) Flush(used);
        }

        void Flush(int count)
        {
            _block.SetVectorArray(ColorId, _batchColors);
            Graphics.DrawMeshInstanced(_quad, 0, grainMaterial, _batchMatrices, count, _block,
                ShadowCastingMode.Off, false, gameObject.layer);
        }

        void UpdateLighting(Camera camera)
        {
            var sun = RenderSettings.sun;
            var direction = sun != null ? -sun.transform.forward : Vector3.down;
            var viewDirection = camera.worldToCameraMatrix.MultiplyVector(direction).normalized;

            grainMaterial.SetVector(LightDirId, viewDirection);
            var strength = sun != null ? Mathf.Clamp(sun.intensity, 0f, 1.2f) : 1f;
            var tint = (Color)lightColor * strength;
            grainMaterial.SetVector(LightColorId, new Vector4(tint.r, tint.g, tint.b, 1f));
        }

        void BuildGrid()
        {
            var half = radius + chunkSize;
            _gridSize = Mathf.Max(1, Mathf.CeilToInt(half * 2f / chunkSize));

            var count = _gridSize * _gridSize;
            _coords = new Vector2Int[count];
            _bounds = new Bounds[count];
            _localOrigins = new Vector3[count];

            // Transform local chunk extents into a conservative world-space AABB.
            // Rotating the extents vector directly underestimates bounds on some axes,
            // which makes frustum culling drop visible grains on a rotated pile.
            var localToWorld = transform.localToWorldMatrix;
            var axisX = localToWorld.MultiplyVector(Vector3.right);
            var axisY = localToWorld.MultiplyVector(Vector3.up);
            var axisZ = localToWorld.MultiplyVector(Vector3.forward);

            for (var z = 0; z < _gridSize; z++)
            {
                for (var x = 0; x < _gridSize; x++)
                {
                    var i = z * _gridSize + x;
                    var origin = new Vector3(-half + x * chunkSize, 0f, -half + z * chunkSize);

                    _coords[i] = new Vector2Int(x, z);
                    _localOrigins[i] = origin;

                    var localCenter = origin + new Vector3(chunkSize * 0.5f, height * 0.45f, chunkSize * 0.5f);
                    var localExtents = new Vector3(chunkSize * 0.8f, height * 0.6f, chunkSize * 0.8f);
                    var worldExtents = new Vector3(
                        Mathf.Abs(axisX.x) * localExtents.x + Mathf.Abs(axisY.x) * localExtents.y + Mathf.Abs(axisZ.x) * localExtents.z,
                        Mathf.Abs(axisX.y) * localExtents.x + Mathf.Abs(axisY.y) * localExtents.y + Mathf.Abs(axisZ.y) * localExtents.z,
                        Mathf.Abs(axisX.z) * localExtents.x + Mathf.Abs(axisY.z) * localExtents.y + Mathf.Abs(axisZ.z) * localExtents.z);

                    _bounds[i] = new Bounds(transform.TransformPoint(localCenter), worldExtents * 2f);
                }
            }
        }

        Chunk BuildChunk(int index)
        {
            var coord = _coords[index];
            var rng = new Rng(Hash(coord.x, coord.y, seed));

            var capacity = Mathf.Max(1,
                Mathf.RoundToInt(grainsPerCubicMeter * chunkSize * chunkSize * shellDepth));

            var chunk = new Chunk
            {
                coord = coord,
                localOrigin = _localOrigins[index],
                matrices = new Matrix4x4[capacity],
                colors = new Vector4[capacity]
            };

            var localToWorld = transform.localToWorldMatrix;
            var filled = 0;

            for (var i = 0; i < capacity; i++)
            {
                var x = chunk.localOrigin.x + (float)rng.Next() * chunkSize;
                var z = chunk.localOrigin.z + (float)rng.Next() * chunkSize;

                float surface;
                if (ground != null)
                {
                    // Follow the dug sand field: when the pile is scooped, the grains sink with it.
                    var worldPoint = transform.TransformPoint(new Vector3(x, 0f, z));
                    var worldSurface = ground.SampleHeight(worldPoint.x, worldPoint.z);
                    if (worldSurface < transform.position.y + 0.10f) continue;

                    surface = transform.InverseTransformPoint(new Vector3(worldPoint.x, worldSurface, worldPoint.z)).y;
                }
                else
                {
                    surface = SandPileMesh.SurfaceHeight(x, z, radius, height);
                    if (surface < 0.04f) continue;
                }

                // Most grains sit on the skin, a few sink a little, so no gap shows.
                var depth = shellDepth * Mathf.Pow((float)rng.Next(), 1.8f);
                var grainRadius = Mathf.Lerp(minGrainRadius, maxGrainRadius, (float)rng.Next());
                var y = surface + grainRadius * 0.55f - depth;
                var shade = Color.Lerp(darkSand, lightSand, (float)rng.Next());

                // A few darker and a few paler grains, so the heap is not one flat colour.
                var pick = (float)rng.Next();
                if (pick < 0.14f) shade = Color.Lerp(shade, new Color(0.40f, 0.29f, 0.19f), 0.75f);
                else if (pick > 0.94f) shade = Color.Lerp(shade, new Color(0.95f, 0.88f, 0.72f), 0.35f);

                chunk.matrices[filled] = localToWorld * Matrix4x4.Translate(new Vector3(x, y, z));
                chunk.colors[filled] = new Vector4(shade.r, shade.g, shade.b, grainRadius);
                filled++;
            }

            chunk.count = filled;
            chunk.lastUsedFrame = Time.frameCount;

            // Drop the least recently used chunk when the cache is full.
            if (_built.Count >= maxCachedChunks && _built.Count > 0)
            {
                Chunk oldest = null;
                foreach (var other in _built.Values)
                    if (oldest == null || other.lastUsedFrame < oldest.lastUsedFrame) oldest = other;

                if (oldest != null) _built.Remove(oldest.coord);
            }

            _built[coord] = chunk;
            return chunk;
        }

        static Mesh CreateQuad()
        {
            var mesh = new Mesh { name = "GrainQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-1f, -1f, 0f),
                new Vector3(1f, -1f, 0f),
                new Vector3(1f, 1f, 0f),
                new Vector3(-1f, 1f, 0f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        static uint Hash(int x, int y, int s)
        {
            var h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(s * 83492791);
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            return h == 0u ? 1u : h;
        }

        struct Rng
        {
            uint _state;

            public Rng(uint seed)
            {
                _state = seed == 0u ? 1u : seed;
            }

            public float Next()
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                return (_state & 0xFFFFFFu) / 16777216f;
            }
        }
    }
}
