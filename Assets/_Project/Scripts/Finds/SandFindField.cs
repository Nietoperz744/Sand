using System.Collections.Generic;
using Sandglass.Economy;
using Sandglass.Game;
using Sandglass.Progress;
using Sandglass.Sand;
using Sandglass.UI;
using UnityEngine;

namespace Sandglass.Finds
{
    /// <summary>One buried object: where it sits, what it is worth and how careful you were.</summary>
    [System.Serializable]
    public class SandFind
    {
        public string id;
        public string name;
        public int stratum;
        public float value;
        public Vector3 position;
        public float quality = 1f;
        public int chips;
        public bool revealed;
        public bool collected;
    }

    /// <summary>
    /// The haystack. It hides finds under the beach with a small dome on the surface,
    /// lets the sand surface uncover them, shows a glint when one is close, and pays
    /// out when the player takes it. Digging on top of a find chips it; brushing does not.
    /// </summary>
    public class SandFindField : MonoBehaviour
    {
        [SerializeField] SandField sandField;
        [SerializeField] int seed = 7717;
        [SerializeField] int findCount = 26;

        readonly List<SandFind> _finds = new List<SandFind>();
        readonly Dictionary<string, GameObject> _views = new Dictionary<string, GameObject>();

        Wallet _wallet;
        GameHud _hud;
        float _nextScan;
        float _pulse;

        public event System.Action Changed;

        public IReadOnlyList<SandFind> Finds => _finds;
        public int CollectedCount
        {
            get
            {
                var n = 0;
                foreach (var f in _finds) if (f.collected) n++;
                return n;
            }
        }

        /// <summary>Builds the find table. Call once after the drop is created.</summary>
        public void Init(SandField field, Wallet wallet, GameHud hud, int worldSeed, bool addDomes)
        {
            sandField = field;
            _wallet = wallet;
            _hud = hud;
            seed = worldSeed;

            if (sandField == null) return;
            sandField.Dug -= OnDug;
            sandField.Dug += OnDug;

            _finds.Clear();
            var rng = new System.Random(seed);
            var tries = 0;

            // The pile is the only dig site, so every find sits inside the heap.
            var digCenter = sandField.DigCenter;
            var digRadius = sandField.DigRadius > 0.1f ? sandField.DigRadius : 4f;
            var baseHeight = sandField.BaseHeight;

            // One shell low on the side that faces the player, so the first find comes fast.
            var towardsSpawn = new Vector2(-4.8f, -11f).normalized;
            var starterX = digCenter.x + towardsSpawn.x * digRadius * 0.62f;
            var starterZ = digCenter.y + towardsSpawn.y * digRadius * 0.62f;
            var starterSurface = sandField.SampleHeight(starterX, starterZ);

            if (starterSurface > baseHeight + 0.1f)
            {
                _finds.Add(new SandFind
                {
                    id = "f0",
                    name = "Shell",
                    stratum = 0,
                    value = ValueFor("Shell"),
                    position = new Vector3(starterX, starterSurface - 0.14f, starterZ)
                });
                if (addDomes) sandField.RaiseAt(starterX, starterZ, 0.06f, 0.60f);
            }

            while (_finds.Count < findCount && tries < findCount * 60)
            {
                tries++;

                var angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                var radius = Mathf.Sqrt((float)rng.NextDouble()) * digRadius * 0.86f;
                var x = digCenter.x + Mathf.Cos(angle) * radius;
                var z = digCenter.y + Mathf.Sin(angle) * radius;

                var surface = sandField.SampleHeight(x, z);
                var thickness = surface - baseHeight;
                if (thickness < 0.2f) continue;
                if ((x - starterX) * (x - starterX) + (z - starterZ) * (z - starterZ) < 1.3f * 1.3f) continue;

                var depth = 0.12f + (float)rng.NextDouble() * 2.2f;
                depth = Mathf.Min(depth, thickness - 0.08f);
                if (depth < 0.12f) continue;

                var stratum = StratumLadder.IndexFor(depth);
                var table = StratumLadder.At(stratum).Finds;
                var name = table[rng.Next(table.Length)];

                _finds.Add(new SandFind
                {
                    id = "f" + _finds.Count,
                    name = name,
                    stratum = stratum,
                    value = ValueFor(name),
                    position = new Vector3(x, surface - depth, z)
                });

                if (addDomes) sandField.RaiseAt(x, z, 0.05f, 0.58f);
            }
        }

        /// <summary>Finds the nearest uncollected object within a horizontal search radius.</summary>
        public bool TryGetNearestUncollected(Vector3 from, float maxDistance, out Vector3 position, out float distance)
        {
            position = Vector3.zero;
            distance = maxDistance;
            var bestSqr = maxDistance * maxDistance;
            var found = false;

            foreach (var find in _finds)
            {
                if (find.collected) continue;

                var dx = find.position.x - from.x;
                var dz = find.position.z - from.z;
                var sqr = dx * dx + dz * dz;
                if (sqr >= bestSqr) continue;

                bestSqr = sqr;
                position = find.position;
                found = true;
            }

            if (found) distance = Mathf.Sqrt(bestSqr);
            return found;
        }

        /// <summary>Copies saved state back after a load. Finds keep the same ids.</summary>
        public void ApplyStates(List<SandFind> saved)
        {
            if (saved == null) return;

            foreach (var old in saved)
            {
                var find = _finds.Find(f => f.id == old.id);
                if (find == null) continue;

                find.quality = old.quality;
                find.chips = old.chips;
                find.revealed = old.revealed;
                find.collected = old.collected;
            }

            Scan();
        }

        void Update()
        {
            _pulse += Time.deltaTime;

            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + 0.12f;
                Scan();
            }

            AnimateGlints();
        }

        void Scan()
        {
            if (sandField == null) return;

            foreach (var find in _finds)
            {
                if (find.collected)
                {
                    if (_views.TryGetValue(find.id, out var hidden) && hidden != null) hidden.SetActive(false);
                    continue;
                }

                var view = EnsureView(find);
                if (!view.activeSelf) view.SetActive(true);

                // How much sand still sits over the object. It stays where it was buried,
                // so the sand mesh hides it until the surface drops past it.
                var above = sandField.SampleHeight(find.position.x, find.position.z) - find.position.y;

                var glint = view.transform.Find("Glint");
                if (glint != null) glint.gameObject.SetActive(above < 0.30f);

                var nowRevealed = above <= 0.04f;
                if (nowRevealed && !find.revealed)
                {
                    find.revealed = true;
                    _hud?.Toast($"Something in the sand: {find.name}", 2.5f);
                    Changed?.Invoke();
                }
            }
        }

        void AnimateGlints()
        {
            foreach (var find in _finds)
            {
                if (!_views.TryGetValue(find.id, out var view) || view == null || !view.activeSelf) continue;
                var glint = view.transform.Find("Glint");
                if (glint == null || !glint.gameObject.activeSelf) continue;

                var size = 0.035f + Mathf.Sin(_pulse * 3.4f + find.position.x) * 0.012f;
                glint.localScale = Vector3.one * Mathf.Max(0.012f, size);
                glint.localRotation = Quaternion.Euler(0f, _pulse * 60f, 0f);
            }
        }

        GameObject EnsureView(SandFind find)
        {
            if (_views.TryGetValue(find.id, out var existing) && existing != null) return existing;

            var go = new GameObject("Find_" + find.name);
            go.transform.SetParent(transform, false);
            go.transform.position = find.position;
            go.transform.localRotation = Quaternion.Euler(0f, Hash(find.id) % 360, 0f);

            var mesh = GameMeshes.Blob(Hash(find.id), MeshScaleFor(find.name));
            var body = GameMeshes.Prop("Body", go.transform, mesh, FindMaterial(find.name), Vector3.zero, Quaternion.identity, Vector3.one);

            // A small collider so the look ray can find the object to pick up.
            var collider = go.AddComponent<SphereCollider>();
            collider.radius = 0.24f;
            collider.isTrigger = true;

            var glint = GameMeshes.Prop("Glint", go.transform, GameMeshes.Blob(3, Vector3.one * 0.05f, 6, 4, 0.05f),
                GameMeshes.Glow(new Color(1f, 0.86f, 0.55f), 3.2f), new Vector3(0.02f, 0.14f, 0.02f), Quaternion.identity, Vector3.one);
            glint.SetActive(false);

            var pickup = go.AddComponent<SandFindPickup>();
            pickup.Bind(this, find, body);

            _views[find.id] = go;
            return go;
        }

        public void Collect(SandFind find)
        {
            if (find == null || find.collected) return;

            find.collected = true;
            var coins = Mathf.Max(1, Mathf.RoundToInt(find.value * find.quality));
            _wallet?.Add(coins);
            _hud?.Toast($"Found {find.name}  ·  +{coins} coins", 3.5f);

            if (_views.TryGetValue(find.id, out var view) && view != null) view.SetActive(false);
            Changed?.Invoke();
        }

        void OnDug(Vector3 point, float volume)
        {
            // A full dig near a find cracks it. Slow brushing never does.
            if (volume < 0.015f) return;

            foreach (var find in _finds)
            {
                if (find.collected || find.chips >= 3) continue;

                var dx = point.x - find.position.x;
                var dz = point.z - find.position.z;
                var dy = point.y - find.position.y;
                if (dx * dx + dz * dz > 0.8f * 0.8f || dy > 0.55f || dy < -0.2f) continue;

                find.chips++;
                find.quality = Mathf.Max(0.4f, 1f - find.chips * 0.2f);
                _hud?.Toast("Careful: the spade chipped it. Brush the sand away.", 2.5f);
                Changed?.Invoke();
                break;
            }
        }

        static float ValueFor(string name)
        {
            switch (name)
            {
                case "Shell": return 6f;
                case "Sunglasses": return 14f;
                case "Green bottle": return 18f;
                case "Lost coin": return 10f;
                case "Old shoe": return 5f;
                case "Sea glass": return 22f;
                case "Marble": return 16f;
                case "Brass key": return 28f;
                case "Toy soldier": return 20f;
                case "Earring": return 34f;
                case "Rope coil": return 18f;
                case "Brass fitting": return 40f;
                case "Ship nail": return 26f;
                case "Nameplate": return 70f;
                case "Glass cullet": return 24f;
                case "Clay mould": return 60f;
                case "Ledger": return 90f;
                default: return 12f;
            }
        }

        static Vector3 MeshScaleFor(string name)
        {
            switch (name)
            {
                case "Shell": return new Vector3(0.100f, 0.030f, 0.085f);
                case "Sunglasses": return new Vector3(0.120f, 0.022f, 0.055f);
                case "Green bottle": return new Vector3(0.045f, 0.130f, 0.045f);
                case "Lost coin": return new Vector3(0.065f, 0.010f, 0.065f);
                case "Old shoe": return new Vector3(0.120f, 0.055f, 0.060f);
                case "Sea glass": return new Vector3(0.075f, 0.030f, 0.070f);
                case "Marble": return new Vector3(0.045f, 0.045f, 0.045f);
                case "Brass key": return new Vector3(0.090f, 0.014f, 0.040f);
                case "Toy soldier": return new Vector3(0.040f, 0.090f, 0.035f);
                case "Earring": return new Vector3(0.050f, 0.050f, 0.014f);
                case "Rope coil": return new Vector3(0.100f, 0.045f, 0.100f);
                case "Brass fitting": return new Vector3(0.070f, 0.070f, 0.070f);
                case "Ship nail": return new Vector3(0.100f, 0.018f, 0.024f);
                case "Nameplate": return new Vector3(0.130f, 0.020f, 0.070f);
                case "Glass cullet": return new Vector3(0.085f, 0.060f, 0.080f);
                case "Clay mould": return new Vector3(0.090f, 0.075f, 0.090f);
                case "Ledger": return new Vector3(0.110f, 0.030f, 0.085f);
                default: return new Vector3(0.080f, 0.050f, 0.080f);
            }
        }

        static Material FindMaterial(string name)
        {
            switch (name)
            {
                case "Sea glass":
                case "Green bottle":
                case "Glass cullet":
                    return GameMeshes.Solid(new Color(0.32f, 0.68f, 0.58f), 0.55f);
                case "Lost coin":
                case "Earring":
                case "Brass key":
                case "Brass fitting":
                    return GameMeshes.Solid(new Color(0.80f, 0.62f, 0.24f), 0.6f);
                case "Sunglasses":
                    return GameMeshes.Solid(new Color(0.14f, 0.14f, 0.16f), 0.4f);
                case "Shell":
                    return GameMeshes.Solid(new Color(0.94f, 0.86f, 0.74f), 0.25f);
                case "Rope coil":
                case "Old shoe":
                    return GameMeshes.Solid(new Color(0.42f, 0.32f, 0.22f), 0.05f);
                default:
                    return GameMeshes.Solid(new Color(0.66f, 0.60f, 0.52f), 0.1f);
            }
        }

        static int Hash(string id)
        {
            var h = 17;
            foreach (var c in id) h = h * 31 + c;
            return Mathf.Abs(h);
        }
    }
}
