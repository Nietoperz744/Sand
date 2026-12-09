using UnityEngine;
using UnityEngine.Rendering;

namespace Sandglass.Sand
{
    /// <summary>
    /// Draws the sand inside a tool as real grains, so a bucket fills up as you dig.
    /// The fill box is a child transform: its scale is the box size and its local +Y is up.
    /// Grains rise from the bottom of the box, lag behind when the tool moves, and slosh
    /// while the player walks, so the sand feels loose and not painted on.
    /// </summary>
    public class SandToolFill : MonoBehaviour
    {
        [Header("Shape")]
        [Tooltip("Child transform that marks the sand area. Its scale is the box size.")]
        [SerializeField] Transform volume;
        [Tooltip("Most grains drawn when the tool is full.")]
        [SerializeField] int maxGrains = 420;

        [Header("Grains")]
        [SerializeField] Material grainMaterial;
        [SerializeField] float minRadius = 0.005f;
        [SerializeField] float maxRadius = 0.011f;
        [SerializeField] Color lightSand = new Color(0.88f, 0.71f, 0.45f);
        [SerializeField] Color darkSand = new Color(0.60f, 0.42f, 0.22f);

        [Header("Shake")]
        [Tooltip("How quickly the grains catch up with the tool. Lower is looser.")]
        [SerializeField] float followSpeed = 14f;
        [Tooltip("Furthest the grains lag behind the tool, in metres.")]
        [SerializeField] float maxLag = 0.04f;
        [Tooltip("Speed at which the grains start to jitter, in metres per second.")]
        [SerializeField] float jitterSpeed = 0.6f;
        [SerializeField] float jitterAmount = 0.008f;

        const int BatchSize = 1023;
        static readonly int ColorId = Shader.PropertyToID("_Color");

        Vector3[] _points;
        Vector4[] _colors;
        float _fill;
        Vector3 _lag;
        Vector3 _lastWorld;
        float _phase;

        readonly Matrix4x4[] _matrices = new Matrix4x4[BatchSize];
        readonly Vector4[] _batchColors = new Vector4[BatchSize];
        MaterialPropertyBlock _block;
        Mesh _quad;

        /// <summary>Fill from 0 (empty) to 1 (full).</summary>
        public float Fill => _fill;

        /// <summary>Grains drawn at the current fill.</summary>
        public int VisibleGrains => _points != null ? Mathf.RoundToInt(_fill * _points.Length) : 0;

        void Awake()
        {
            if (volume == null) volume = transform;
            _lastWorld = volume.position;
            _block = new MaterialPropertyBlock();
            _quad = CreateQuad();
            BuildGrains();
        }

        /// <summary>Sets how full the tool is, 0 to 1.</summary>
        public void SetFill(float value)
        {
            _fill = Mathf.Clamp01(value);
        }

        void BuildGrains()
        {
            var rng = new System.Random(9973);
            _points = new Vector3[maxGrains];
            _colors = new Vector4[maxGrains];

            for (var i = 0; i < maxGrains; i++)
            {
                // Unit space inside the box, so the fill level is just a height cut.
                _points[i] = new Vector3(
                    (float)rng.NextDouble() - 0.5f,
                    (float)rng.NextDouble() - 0.5f,
                    (float)rng.NextDouble() - 0.5f);

                var shade = Color.Lerp(darkSand, lightSand, (float)rng.NextDouble());
                var radius = Mathf.Lerp(minRadius, maxRadius, (float)rng.NextDouble());
                _colors[i] = new Vector4(shade.r, shade.g, shade.b, radius);
            }

            // Bottom grains first, so a rising fill shows the topmost grains appear last.
            // Sort through an index list, so each grain keeps its own colour and size.
            var order = new int[maxGrains];
            for (var i = 0; i < maxGrains; i++) order[i] = i;
            System.Array.Sort(order, (a, b) => _points[a].y.CompareTo(_points[b].y));

            var sortedPoints = new Vector3[maxGrains];
            var sortedColors = new Vector4[maxGrains];
            for (var i = 0; i < maxGrains; i++)
            {
                sortedPoints[i] = _points[order[i]];
                sortedColors[i] = _colors[order[i]];
            }

            _points = sortedPoints;
            _colors = sortedColors;
        }

        void LateUpdate()
        {
            if (volume == null || _points == null) return;

            var dt = Time.deltaTime;
            UpdateShake(dt);
            Draw();
        }

        /// <summary>Grains trail the tool and jitter more the faster it moves.</summary>
        void UpdateShake(float dt)
        {
            var world = volume.position;
            var velocity = dt > 0f ? (world - _lastWorld) / dt : Vector3.zero;
            _lastWorld = world;

            var target = Vector3.ClampMagnitude(-velocity * 0.03f, maxLag);
            _lag = Vector3.Lerp(_lag, target, 1f - Mathf.Exp(-followSpeed * dt));

            _phase += (jitterSpeed + velocity.magnitude) * dt * 9f;
        }

        void Draw()
        {
            if (grainMaterial == null || _quad == null || _fill <= 0.01f) return;

            var visible = Mathf.RoundToInt(_fill * maxGrains);
            if (visible <= 0) return;

            var matrix = volume.localToWorldMatrix;
            var localLag = volume.InverseTransformDirection(_lag);
            var used = 0;

            for (var i = 0; i < visible; i++)
            {
                var point = _points[i];

                // A little sideways wobble, so the surface is not a flat cut.
                var wobble = Mathf.Sin(_phase + i * 1.7f) * jitterAmount;

                _matrices[used] = matrix * Matrix4x4.Translate(new Vector3(
                    point.x + localLag.x + wobble,
                    point.y,
                    point.z + localLag.z + wobble * 0.7f));

                var color = _colors[i];
                _batchColors[used] = new Vector4(color.x, color.y, color.z, color.w);
                used++;

                if (used >= BatchSize)
                {
                    Flush(used);
                    used = 0;
                }
            }

            if (used > 0) Flush(used);
        }

        void Flush(int count)
        {
            _block.SetVectorArray(ColorId, _batchColors);
            Graphics.DrawMeshInstanced(_quad, 0, grainMaterial, _matrices, count, _block,
                ShadowCastingMode.Off, false, gameObject.layer);
        }

        static Mesh CreateQuad()
        {
            var mesh = new Mesh { name = "ToolGrainQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-1f, -1f, 0f),
                new Vector3(1f, -1f, 0f),
                new Vector3(1f, 1f, 0f),
                new Vector3(-1f, 1f, 0f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
