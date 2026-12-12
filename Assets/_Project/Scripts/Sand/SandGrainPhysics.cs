using Sandglass.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sandglass.Sand
{
    /// <summary>
    /// Loose grains that leave the pile and move on their own: thrown up by a scoop,
    /// poured from the shovel, kicked by feet and jumps. They fall, bounce off the sand
    /// surface, settle and fade. A fixed pool means the cost per frame never grows.
    /// </summary>
    public class SandGrainPhysics : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] SandField sandField;
        [SerializeField] SandGrainPile pile;
        [SerializeField] Material grainMaterial;

        [Header("Pool")]
        [SerializeField] int poolSize = 2000;
        [Tooltip("Thrown at the eye, in metres.")]
        [SerializeField] float cullDistance = 60f;

        [Header("Motion")]
        [SerializeField] float gravity = -11f;
        [Tooltip("Air drag per second. Small, so a grain keeps its speed.")]
        [SerializeField] float drag = 0.6f;
        [SerializeField] float bounce = 0.26f;
        [SerializeField] float groundFriction = 6f;
        [Tooltip("Seconds a settled grain stays on the ground before it fades.")]
        [SerializeField] float restLifetime = 3f;
        [SerializeField] float fadeTime = 0.5f;

        [Header("Grains")]
        [SerializeField] float minRadius = 0.008f;
        [SerializeField] float maxRadius = 0.018f;
        [SerializeField] Color lightSand = new Color(0.88f, 0.71f, 0.45f);
        [SerializeField] Color darkSand = new Color(0.60f, 0.42f, 0.22f);

        const int BatchSize = 1023;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int LightDirId = Shader.PropertyToID("_LightDirView");
        static readonly int LightColorId = Shader.PropertyToID("_LightColor");

        Vector3[] _positions;
        Vector3[] _velocities;
        float[] _radii;
        float[] _colours;
        float[] _restTime;
        float[] _life;
        int _count;

        readonly Matrix4x4[] _matrices = new Matrix4x4[BatchSize];
        readonly Vector4[] _batchColours = new Vector4[BatchSize];
        MaterialPropertyBlock _block;
        Mesh _quad;
        Camera _camera;
        FirstPersonController _player;

        /// <summary>Loose grains alive right now.</summary>
        public int GrainCount => _count;

        void Awake()
        {
            _positions = new Vector3[poolSize];
            _velocities = new Vector3[poolSize];
            _radii = new float[poolSize];
            _colours = new float[poolSize];
            _restTime = new float[poolSize];
            _life = new float[poolSize];

            if (sandField == null) sandField = FindAnyObjectByType<SandField>();
            if (pile == null) pile = FindAnyObjectByType<SandGrainPile>();
            _block = new MaterialPropertyBlock();
            _quad = CreateQuad();
        }

        void Start()
        {
            _camera = Camera.main;
            _player = FindAnyObjectByType<FirstPersonController>();
            if (_player == null) return;

            _player.Footstep += OnFootstep;
            _player.Landed += OnLanded;
        }

        void OnDestroy()
        {
            if (_player == null) return;
            _player.Footstep -= OnFootstep;
            _player.Landed -= OnLanded;
        }

        void LateUpdate()
        {
            var dt = Time.deltaTime;
            Simulate(dt);
            Draw();
        }

        /// <summary>Throws a handful of grains from a point. Used for scoops and landings.</summary>
        public void Burst(Vector3 origin, Vector3 direction, int count, float speed, float spread)
        {
            for (var i = 0; i < count; i++)
            {
                var scatter = Random.insideUnitSphere * spread;
                scatter.y = Mathf.Abs(scatter.y) * 0.6f;
                Spawn(origin, direction.normalized * speed * Random.Range(0.5f, 1.15f) + scatter);
            }
        }

        /// <summary>Lets a few grains run out of the shovel. Call every frame while tipping.</summary>
        public void Pour(Vector3 origin, float speed = 0.6f)
        {
            var jitter = Random.insideUnitSphere * 0.05f;
            var velocity = new Vector3(jitter.x * 2f, -speed, jitter.z * 2f);
            Spawn(origin + jitter, velocity);
        }

        /// <summary>Kicks sand up from under a foot.</summary>
        public void Kick(Vector3 foot, float strength)
        {
            var count = Mathf.Clamp(Mathf.RoundToInt(6f * strength), 2, 18);
            Burst(foot + Vector3.up * 0.03f, new Vector3(0f, 1f, 0f), count, 1.1f * strength, 0.45f);
        }

        /// <summary>Throws sand out where the player lands.</summary>
        public void Impact(Vector3 point, float fallSpeed)
        {
            var count = Mathf.Clamp(Mathf.RoundToInt(fallSpeed * 5f), 8, 90);
            Burst(point + Vector3.up * 0.03f, new Vector3(0f, 1f, 0f), count, 1.4f + fallSpeed * 0.25f, 0.7f);
        }

        void OnFootstep(Vector3 foot, float strength) => Kick(foot, Mathf.Clamp(strength, 0.35f, 1.6f));

        void OnLanded(Vector3 point, float fallSpeed) => Impact(point, fallSpeed);

        void Spawn(Vector3 position, Vector3 velocity)
        {
            if (_count >= _positions.Length) return;

            var radius = Random.Range(minRadius, maxRadius);
            var shade = Color.Lerp(darkSand, lightSand, Random.value);
            if (Random.value < 0.12f) shade = Color.Lerp(shade, new Color(0.40f, 0.29f, 0.19f), 0.6f);

            var index = _count++;
            _positions[index] = position;
            _velocities[index] = velocity;
            _radii[index] = radius;
            _colours[index] = Pack(shade);
            _restTime[index] = 0f;
            _life[index] = 0f;
        }

        void Simulate(float dt)
        {
            if (dt <= 0f) return;

            var damping = 1f - drag * dt;

            for (var i = 0; i < _count; i++)
            {
                var position = _positions[i];
                var velocity = _velocities[i];

                velocity.y += gravity * dt;
                velocity *= damping;

                position += velocity * dt;

                var surface = SurfaceHeight(position);
                var resting = false;

                if (surface > float.NegativeInfinity && position.y - _radii[i] <= surface)
                {
                    position.y = surface + _radii[i];

                    if (velocity.y < 0f) velocity.y = -velocity.y * bounce;
                    if (velocity.y < 0.35f) velocity.y = 0f;

                    velocity.x *= 1f - Mathf.Clamp01(groundFriction * dt);
                    velocity.z *= 1f - Mathf.Clamp01(groundFriction * dt);

                    resting = velocity.sqrMagnitude < 0.09f;
                }

                _positions[i] = position;
                _velocities[i] = velocity;

                if (position.y < -3f) resting = false;

                _restTime[i] = resting ? _restTime[i] + dt : 0f;
                if (_restTime[i] > restLifetime) _life[i] += dt;

                if (_life[i] > fadeTime || position.y < -3f) Remove(i--);
            }
        }

        /// <summary>Highest of the sand field and the pile at this spot, or -infinity.</summary>
        float SurfaceHeight(Vector3 worldPoint)
        {
            var height = float.NegativeInfinity;

            if (sandField != null && sandField.Contains(worldPoint.x, worldPoint.z))
            {
                // The sand field carries the pile shape now, so it is the one true ground.
                return sandField.SampleHeight(worldPoint.x, worldPoint.z);
            }

            if (pile != null)
            {
                var local = pile.transform.InverseTransformPoint(worldPoint);
                var surface = SandPileMesh.SurfaceHeight(local.x, local.z, pile.Radius, pile.Height);
                if (surface > 0.02f)
                    height = Mathf.Max(height, pile.transform.TransformPoint(new Vector3(local.x, surface, local.z)).y);
            }

            return height;
        }

        void Remove(int index)
        {
            var last = --_count;
            if (index == last) return;

            _positions[index] = _positions[last];
            _velocities[index] = _velocities[last];
            _radii[index] = _radii[last];
            _colours[index] = _colours[last];
            _restTime[index] = _restTime[last];
            _life[index] = _life[last];
        }

        void Draw()
        {
            if (grainMaterial == null || _quad == null || _count == 0) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            UpdateLighting();

            var eye = _camera.transform.position;
            var used = 0;

            for (var i = 0; i < _count; i++)
            {
                var position = _positions[i];
                if ((position - eye).sqrMagnitude > cullDistance * cullDistance) continue;

                var fade = 1f;
                if (_life[i] > 0f) fade = 1f - Mathf.Clamp01(_life[i] / fadeTime);
                if (fade <= 0.01f) continue;

                var colour = Unpack(_colours[i]);
                _matrices[used] = Matrix4x4.Translate(position);
                _batchColours[used] = new Vector4(colour.x, colour.y, colour.z, _radii[i] * fade);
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
            _block.SetVectorArray(ColorId, _batchColours);
            Graphics.DrawMeshInstanced(_quad, 0, grainMaterial, _matrices, count, _block,
                ShadowCastingMode.Off, false, gameObject.layer);
        }

        void UpdateLighting()
        {
            var sun = RenderSettings.sun;
            var direction = sun != null ? -sun.transform.forward : Vector3.down;
            grainMaterial.SetVector(LightDirId, _camera.worldToCameraMatrix.MultiplyVector(direction).normalized);

            var strength = sun != null ? Mathf.Clamp(sun.intensity, 0f, 1.2f) : 1f;
            var tint = new Color(1f, 0.92f, 0.76f) * strength;
            grainMaterial.SetVector(LightColorId, new Vector4(tint.r, tint.g, tint.b, 1f));
        }

        static float Pack(Color colour)
        {
            // 16 bit per channel is plenty for a grain, and saves pool memory.
            var r = Mathf.RoundToInt(Mathf.Clamp01(colour.r) * 15f);
            var g = Mathf.RoundToInt(Mathf.Clamp01(colour.g) * 15f);
            var b = Mathf.RoundToInt(Mathf.Clamp01(colour.b) * 15f);
            return (r << 8) | (g << 4) | b;
        }

        static Vector4 Unpack(float packed)
        {
            var value = Mathf.RoundToInt(packed);
            return new Vector4(
                ((value >> 8) & 15) / 15f,
                ((value >> 4) & 15) / 15f,
                (value & 15) / 15f,
                1f);
        }

        static Mesh CreateQuad()
        {
            var mesh = new Mesh { name = "LooseGrainQuad" };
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
