using System.Collections.Generic;
using Sandglass.Audio;
using Sandglass.Economy;
using Sandglass.Factory;
using Sandglass.Finds;
using Sandglass.Orders;
using Sandglass.Persistence;
using Sandglass.Player;
using Sandglass.Progress;
using Sandglass.Sand;
using Sandglass.UI;
using Sandglass.World;
using UnityEngine;

namespace Sandglass.Game
{
    /// <summary>
    /// Starts the beach game on its own, without a rebuild of the scene: the selling stand,
    /// the finds in the sand, the tool rack, the noticeboard, the furnace, the weigh hut,
    /// the mood, the sound, the save and the HUD. It also keeps the depth of the hole, which
    /// decides the stratum and the sand colour.
    /// </summary>
    public class BeachGame : MonoBehaviour
    {
        public static BeachGame Instance { get; private set; }

        SandField _sand;
        PlayerScoop _scoop;
        SandTool _tool;
        Wallet _wallet;
        GameHud _hud;
        SandFindField _finds;
        ToolLadder _tools;
        OrderBoard _orders;
        SandFurnace _furnace;
        SandSellStand _stand;
        SaveSystem _save;
        BeachMood _mood;
        BeachAudio _audio;
        SandStratumTint _sandTint;

        readonly Dictionary<SandRole.Kind, SandRole> _roles = new Dictionary<SandRole.Kind, SandRole>();

        float _nextDepthCheck;
        int _stratumIndex = -1;

        /// <summary>Deepest point dug below the old beach surface, in metres.</summary>
        public float MaxDepth { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<SandField>() == null) return;
            if (FindAnyObjectByType<BeachGame>() != null) return;

            var go = new GameObject("BeachGame");
            go.AddComponent<BeachGame>();
        }

        void Awake()
        {
            Instance = this;

            _sand = FindAnyObjectByType<SandField>();
            if (_sand == null)
            {
                enabled = false;
                return;
            }

            _scoop = FindAnyObjectByType<PlayerScoop>();
            _tool = _scoop != null ? _scoop.Tool : FindAnyObjectByType<SandTool>();

            CollectRoles();
            ApplyArtRoles();
            SetupPile();

            _wallet = gameObject.AddComponent<Wallet>();
            _hud = gameObject.AddComponent<GameHud>();
            _hud.Init(_wallet, _tool, FindAnyObjectByType<PlayerInteractor>());
            if (_scoop != null) _scoop.HudVisible = false;

            _save = gameObject.AddComponent<SaveSystem>();
            var data = _save.LoadFile();

            if (data != null)
            {
                if (!string.IsNullOrEmpty(data.heights))
                {
                    try
                    {
                        var savedHeights = System.Convert.FromBase64String(data.heights);
                        // Version 2 stored a fixed 0-3 m range. Version 3 stores the
                        // range used by the active pile, so taller custom piles survive reloads.
                        if (data.version >= 3)
                            _sand.ImportHeights(savedHeights, data.heightMin, data.heightRange);
                        else
                            _sand.ImportHeights(savedHeights, 0f, 3f);
                    }
                    catch (System.Exception e) { Debug.LogWarning($"[Sandglass] Heights in save were unreadable: {e.Message}"); }
                }

                _wallet.Restore(data.coins, data.glass);
                // Version 2's global-minimum depth metric was invalid for a pile on a larger flat field.
                MaxDepth = data.version >= 3
                    ? Mathf.Max(0f, data.maxDepth)
                    : _sand.DeepestExcavationDepth();
            }

            _stand = UseRole<SandSellStand>(RoleFor(SandRole.Kind.Shop));
            if (_stand == null) _stand = BuildSellStand();
            _stand.Init(_wallet, _hud);
            if (data != null) _stand.SetPriceLevel(data.priceLevel);

            _finds = gameObject.AddComponent<SandFindField>();
            _finds.Init(_sand, _wallet, _hud, 7717, data == null);
            if (data != null) _finds.ApplyStates(data.finds);
            else _sand.CaptureBaseline();
            _finds.Changed += () => _save.MarkDirty();

            // The detector is a hint system layered over the existing buried-find data.
            if (_scoop != null)
            {
                var detector = gameObject.AddComponent<FindDetector>();
                detector.Init(_scoop.transform, _finds, _hud);
            }

            _tools = UseRole<ToolLadder>(RoleFor(SandRole.Kind.ToolRack));
            if (_tools == null) _tools = BuildToolRack();
            _tools.Init(_tool, _wallet, _hud);
            if (data != null) _tools.SetTier(data.toolTier);

            _orders = UseRole<OrderBoard>(RoleFor(SandRole.Kind.OrderBoard));
            if (_orders == null) _orders = BuildOrderBoard();
            _orders.Init(_wallet, _scoop, _hud);
            if (data != null) _orders.SetProgress(data.orderIndex, data.orderDelivered);

            _furnace = UseRole<SandFurnace>(RoleFor(SandRole.Kind.Furnace));
            if (_furnace == null) _furnace = BuildFurnace();

            var glow = _furnace.GetComponentInChildren<Light>();
            if (glow == null) glow = AddGlow(_furnace.gameObject);
            _furnace.Init(_wallet, _scoop, _hud, glow);

            BuildWeighHut();

            _stratumIndex = StratumLadder.IndexFor(MaxDepth);
            _sandTint = gameObject.AddComponent<SandStratumTint>();
            _sandTint.Init(_sand.GetComponent<MeshRenderer>().material, MaxDepth);

            var sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (var candidate in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (candidate.type != LightType.Directional) continue;
                    sun = candidate;
                    break;
                }
            }

            _mood = gameObject.AddComponent<BeachMood>();
            _mood.Init(sun, _hud, data != null ? data.mood : 0);

            _audio = gameObject.AddComponent<BeachAudio>();
            _audio.Init();
            _hud.Audio = _audio;

            _hud.StatusLine = () => _orders.Status;
            _save.Init(_sand, _wallet, _finds, _tools, _stand, _orders, _mood, _hud);
            _orders.Changed += _save.MarkDirty;
            _mood.Changed += _save.MarkDirty;

            // Digging changes the beach, so it must reach the save even with no coins in it.
            _sand.Brushed += (_, __) => _save.MarkDirty();

            if (data == null)
            {
                _hud.Story(StratumLadder.At(0).Line, 7f);
                _hud.Toast("Dig the pile only. Hold LMB to scoop, RMB to brush. Sell at the stand.", 6f);
            }
            else
            {
                _hud.Toast($"Welcome back. {_finds.CollectedCount} finds recovered.", 4f);
            }
        }

        void Update()
        {
            if (Time.time < _nextDepthCheck) return;
            _nextDepthCheck = Time.time + 0.5f;

            // Compare against the original surface at each cell. The field extends well
            // beyond the pile, so its global minimum is not a meaningful dig-depth measure.
            var deepest = _sand.DeepestExcavationDepth();
            if (deepest > MaxDepth + 0.001f)
            {
                MaxDepth = deepest;
                _save?.MarkDirty();
            }

            var index = StratumLadder.IndexFor(MaxDepth);
            if (index > _stratumIndex)
            {
                _stratumIndex = index;
                _hud.Story(StratumLadder.At(index).Line, 8f);
            }

            _sandTint?.SetDepth(MaxDepth);
        }

        // ----- props -------------------------------------------------------

        static Material Mat(float r, float g, float b, float smoothness = 0.08f)
            => GameMeshes.Solid(new Color(r, g, b), smoothness);

        static GameObject Prop(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot)
        {
            var go = GameMeshes.Prop(name, parent, mesh, mat, pos, rot, Vector3.one);
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            return go;
        }

        static GameObject SolidBox(Transform parent, string name, Vector3 size, Vector3 center, Material mat)
        {
            var go = Prop(parent, name, GameMeshes.Box(size), mat, center, Quaternion.identity);
            var collider = go.AddComponent<BoxCollider>();
            collider.size = size;
            return go;
        }

        SandSellStand BuildSellStand()
        {
            var go = new GameObject("SellStand");
            var y = _sand.SampleHeight(-7f, -19.5f);
            go.transform.position = new Vector3(-7f, y, -19.5f);
            go.transform.rotation = Quaternion.Euler(0f, 133f, 0f);

            var timber = Mat(0.34f, 0.21f, 0.13f, 0.1f);
            var thatch = Mat(0.62f, 0.50f, 0.29f, 0.02f);
            var coral = Mat(0.84f, 0.29f, 0.23f);
            var sun = Mat(0.93f, 0.71f, 0.22f);
            var teal = Mat(0.13f, 0.50f, 0.50f);
            var clay = Mat(0.60f, 0.32f, 0.21f);
            var leaf = Mat(0.26f, 0.43f, 0.20f);
            var sand = Mat(0.90f, 0.82f, 0.66f);

            Prop(go.transform, "Frame", TropicalProps.StandFrame(), timber, Vector3.zero, Quaternion.identity);
            Prop(go.transform, "Thatch", TropicalProps.ThatchRoof(), thatch, Vector3.zero, Quaternion.identity);

            var cloth = TropicalProps.BannerCloth();
            var banners = new[] { coral, sun, teal };
            for (var i = 0; i < 3; i++)
                Prop(go.transform, $"Banner_{i + 1}", cloth, banners[i],
                    new Vector3(-0.9f + i * 0.9f, 2.52f, 0.45f), Quaternion.identity);

            Prop(go.transform, "Sign", TropicalProps.SignBoard(), timber,
                new Vector3(-0.55f, 1.10f, 0.18f), Quaternion.Euler(-8f, 0f, 0f));

            var crate = TropicalProps.Crate();
            Prop(go.transform, "Crate_A", crate, timber, new Vector3(-0.75f, 0.37f, 0f), Quaternion.Euler(0f, 18f, 0f));
            Prop(go.transform, "Crate_B", crate, timber, new Vector3(0.78f, 0.37f, 0.05f), Quaternion.Euler(0f, -22f, 0f));

            var pot = TropicalProps.SandPot();
            var dome = TropicalProps.SandDome();
            Prop(go.transform, "Pot_A", pot, clay, new Vector3(0.42f, 1.10f, 0.30f), Quaternion.identity);
            Prop(go.transform, "Pot_A_Sand", dome, sand, new Vector3(0.42f, 1.435f, 0.30f), Quaternion.identity);
            Prop(go.transform, "Pot_B", pot, clay, new Vector3(0.86f, 1.10f, 0.22f), Quaternion.identity);
            Prop(go.transform, "Pot_B_Sand", dome, sand, new Vector3(0.86f, 1.435f, 0.22f), Quaternion.identity);

            var frond = TropicalProps.PalmFrond();
            Prop(go.transform, "Frond_Left", frond, leaf, new Vector3(-1.55f, 2.86f, 0.75f), Quaternion.Euler(-18f, 38f, 0f));
            Prop(go.transform, "Frond_Right", frond, leaf, new Vector3(1.55f, 2.86f, 0.75f), Quaternion.Euler(-18f, -140f, 0f));

            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.95f, 0f);
            box.size = new Vector3(2.8f, 1.9f, 1.1f);

            go.AddComponent<SandRole>().Set(SandRole.Kind.Shop, true);
            return go.AddComponent<SandSellStand>();
        }

        ToolLadder BuildToolRack()
        {
            var go = new GameObject("ToolRack");
            var y = _sand.SampleHeight(-4.4f, -21.6f);
            go.transform.position = new Vector3(-4.4f, y, -21.6f);
            go.transform.rotation = Quaternion.Euler(0f, 120f, 0f);

            var wood = Mat(0.38f, 0.25f, 0.15f);
            var metal = Mat(0.34f, 0.36f, 0.38f, 0.45f);

            Prop(go.transform, "Post_L", GameMeshes.Post(1.55f, 0.10f), wood, new Vector3(-0.6f, 0f, 0f), Quaternion.identity);
            Prop(go.transform, "Post_R", GameMeshes.Post(1.55f, 0.10f), wood, new Vector3(0.6f, 0f, 0f), Quaternion.identity);
            Prop(go.transform, "Shelf", GameMeshes.Box(new Vector3(1.5f, 0.08f, 0.38f)), wood, new Vector3(0f, 1.12f, 0f), Quaternion.identity);
            Prop(go.transform, "Shovel", GameMeshes.Post(1.1f, 0.05f), wood, new Vector3(-0.25f, 1.16f, 0f), Quaternion.Euler(0f, 0f, 12f));
            Prop(go.transform, "Bucket", GameMeshes.Bucket(), metal, new Vector3(0.32f, 1.16f, 0.02f), Quaternion.Euler(0f, 28f, 0f));

            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.85f, 0f);
            collider.size = new Vector3(1.55f, 1.7f, 0.6f);

            go.AddComponent<SandRole>().Set(SandRole.Kind.ToolRack, true);
            return go.AddComponent<ToolLadder>();
        }

        OrderBoard BuildOrderBoard()
        {
            var go = new GameObject("OrderBoard");
            var y = _sand.SampleHeight(3.2f, -27.4f);
            go.transform.position = new Vector3(3.2f, y, -27.4f);
            go.transform.rotation = Quaternion.Euler(0f, -69f, 0f);

            var wood = Mat(0.36f, 0.23f, 0.14f);
            var paper = Mat(0.94f, 0.90f, 0.80f);

            Prop(go.transform, "Board", GameMeshes.NoticeBoard(), wood, Vector3.zero, Quaternion.identity);
            Prop(go.transform, "Paper_A", GameMeshes.Box(new Vector3(0.58f, 0.62f, 0.02f)), paper,
                new Vector3(-0.36f, 1.16f, 0.055f), Quaternion.Euler(0f, 0f, 2f));
            Prop(go.transform, "Paper_B", GameMeshes.Box(new Vector3(0.52f, 0.50f, 0.02f)), paper,
                new Vector3(0.36f, 1.12f, 0.055f), Quaternion.Euler(0f, 0f, -3f));
            Prop(go.transform, "Roof", GameMeshes.Box(new Vector3(1.9f, 0.08f, 0.5f)), wood,
                new Vector3(0f, 1.62f, 0.05f), Quaternion.identity);

            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1.05f, 0f);
            collider.size = new Vector3(1.8f, 2.1f, 0.4f);

            go.AddComponent<SandRole>().Set(SandRole.Kind.OrderBoard, true);
            return go.AddComponent<OrderBoard>();
        }

        SandFurnace BuildFurnace()
        {
            var go = new GameObject("Furnace");
            var y = _sand.SampleHeight(-9.8f, -17.0f);
            go.transform.position = new Vector3(-9.8f, y, -17.0f);
            go.transform.rotation = Quaternion.Euler(0f, -35f, 0f);

            var stone = Mat(0.46f, 0.42f, 0.38f, 0.05f);
            var dark = Mat(0.22f, 0.20f, 0.19f);

            Prop(go.transform, "Body", GameMeshes.Kiln(), stone, Vector3.zero, Quaternion.identity);
            Prop(go.transform, "Chimney", GameMeshes.Box(new Vector3(0.30f, 0.95f, 0.30f)), stone,
                new Vector3(0.30f, 1.55f, -0.20f), Quaternion.Euler(0f, 12f, 0f));
            Prop(go.transform, "Mouth", GameMeshes.Box(new Vector3(0.50f, 0.42f, 0.10f)),
                GameMeshes.Glow(new Color(1f, 0.52f, 0.20f), 3.2f),
                new Vector3(0f, 0.50f, 0.74f), Quaternion.identity);

            var lightGo = new GameObject("Glow");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.75f, 0.95f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.58f, 0.26f);
            light.range = 9f;
            light.intensity = 2f;
            light.shadows = LightShadows.None;

            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.85f, 0.15f);
            collider.size = new Vector3(1.7f, 1.6f, 1.5f);

            go.AddComponent<SandRole>().Set(SandRole.Kind.Furnace, true);
            return go.AddComponent<SandFurnace>();
        }

        void BuildWeighHut()
        {
            var old = GameObject.Find("WeighHut_Greybox");
            if (old != null) Destroy(old);

            var hutRole = RoleFor(SandRole.Kind.WeighHut);
            var root = hutRole != null ? hutRole.transform : BuildHutShell().transform;

            var scaleRole = RoleFor(SandRole.Kind.CounterScale);
            if (scaleRole != null)
            {
                UseRole<WeighHutStation>(scaleRole).Init(WeighHutStation.Mode.CounterUpgrade, _stand, _wallet, _scoop, _hud);
            }
            else
            {
                BuildCounterScale(root);
            }

            var binRole = RoleFor(SandRole.Kind.TailingsBin);
            if (binRole != null)
            {
                UseRole<WeighHutStation>(binRole).Init(WeighHutStation.Mode.Tailings, _stand, _wallet, _scoop, _hud);
            }
            else
            {
                BuildTailingsBin(root);
            }
        }

        GameObject BuildHutShell()
        {
            var y = _sand.SampleHeight(-13f, -18f);
            var root = new GameObject("WeighHut");
            root.transform.position = new Vector3(-13f, y, -18f);
            root.AddComponent<SandRole>().Set(SandRole.Kind.WeighHut, true);

            var wall = Mat(0.44f, 0.31f, 0.20f);
            var wood = Mat(0.34f, 0.22f, 0.13f);
            var thatch = Mat(0.60f, 0.48f, 0.28f, 0.02f);
            var stone = Mat(0.52f, 0.48f, 0.40f, 0.05f);

            SolidBox(root.transform, "StoneBase", new Vector3(4.3f, 0.24f, 3.7f), new Vector3(0f, 0.12f, 0f), stone);
            SolidBox(root.transform, "BackWall", new Vector3(4.0f, 2.3f, 0.18f), new Vector3(0f, 1.35f, 1.7f), wall);
            SolidBox(root.transform, "SideWall_L", new Vector3(0.18f, 2.3f, 3.4f), new Vector3(-1.95f, 1.35f, 0f), wall);
            SolidBox(root.transform, "SideWall_R", new Vector3(0.18f, 2.3f, 3.4f), new Vector3(1.95f, 1.35f, 0f), wall);

            Prop(root.transform, "Roof", GameMeshes.HutRoof(3.05f, 1.55f), thatch, new Vector3(0f, 2.45f, 0f), Quaternion.identity);
            Prop(root.transform, "RoofCap", GameMeshes.Box(new Vector3(0.45f, 0.10f, 0.45f)), wood, new Vector3(0f, 4.06f, 0f), Quaternion.identity);

            foreach (var x in new[] { -1.95f, 1.95f })
                Prop(root.transform, "FrontPost", GameMeshes.Post(2.5f, 0.16f), wood, new Vector3(x, 0.24f, -1.7f), Quaternion.identity);

            SolidBox(root.transform, "Counter", new Vector3(2.5f, 0.10f, 0.75f), new Vector3(0f, 1.05f, -1.05f), wood);
            Prop(root.transform, "CounterFront", GameMeshes.Box(new Vector3(2.5f, 0.9f, 0.08f)), wood,
                new Vector3(0f, 0.60f, -1.38f), Quaternion.identity);

            return root;
        }

        void BuildCounterScale(Transform root)
        {
            var brass = Mat(0.82f, 0.65f, 0.30f, 0.7f);

            Prop(root, "ScalePlate", GameMeshes.Box(new Vector3(0.55f, 0.04f, 0.40f)), brass,
                new Vector3(0.55f, 1.13f, -1.05f), Quaternion.identity);
            Prop(root, "ScalePost", GameMeshes.Post(0.24f, 0.045f), brass,
                new Vector3(0.55f, 1.15f, -0.85f), Quaternion.identity);

            var scaleGo = new GameObject("CounterScale");
            scaleGo.transform.SetParent(root, false);
            scaleGo.transform.localPosition = new Vector3(0.55f, 1.10f, -1.05f);
            var scaleCollider = scaleGo.AddComponent<BoxCollider>();
            scaleCollider.center = new Vector3(0f, 0.25f, 0f);
            scaleCollider.size = new Vector3(0.85f, 0.7f, 0.6f);
            scaleGo.AddComponent<SandRole>().Set(SandRole.Kind.CounterScale, true);

            var station = scaleGo.AddComponent<WeighHutStation>();
            station.Init(WeighHutStation.Mode.CounterUpgrade, _stand, _wallet, _scoop, _hud);
        }

        void BuildTailingsBin(Transform root)
        {
            var wood = Mat(0.34f, 0.22f, 0.13f);
            var stone = Mat(0.52f, 0.48f, 0.40f, 0.05f);

            var binGo = new GameObject("TailingsBin");
            binGo.transform.SetParent(root, false);
            binGo.transform.localPosition = new Vector3(-1.45f, 0.24f, -2.15f);
            SolidBox(binGo.transform, "Bin", new Vector3(0.75f, 0.70f, 0.75f), new Vector3(0f, 0.35f, 0f), wood);
            SolidBox(binGo.transform, "BinRim", new Vector3(0.85f, 0.10f, 0.85f), new Vector3(0f, 0.70f, 0f), stone);

            var binCollider = binGo.AddComponent<BoxCollider>();
            binCollider.center = new Vector3(0f, 0.4f, 0f);
            binCollider.size = new Vector3(0.95f, 0.95f, 0.95f);
            binGo.AddComponent<SandRole>().Set(SandRole.Kind.TailingsBin, true);

            var station = binGo.AddComponent<WeighHutStation>();
            station.Init(WeighHutStation.Mode.Tailings, _stand, _wallet, _scoop, _hud);
        }

        // ----- models and roles -------------------------------------------

        /// <summary>Finds every SandRole in the scene. Your own models win over placeholders.</summary>
        void CollectRoles()
        {
            _roles.Clear();
            var roles = FindObjectsByType<SandRole>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            foreach (var role in roles)
                if (!role.IsPlaceholder && !_roles.ContainsKey(role.Role))
                    _roles[role.Role] = role;

            foreach (var role in roles)
                if (role.IsPlaceholder && !_roles.ContainsKey(role.Role))
                    _roles[role.Role] = role;

            // An own model replaces the template prop of the same kind.
            foreach (var role in roles)
            {
                if (!role.IsPlaceholder) continue;
                if (_roles.TryGetValue(role.Role, out var chosen) && chosen != role)
                    role.gameObject.SetActive(false);
            }
        }

        SandRole RoleFor(SandRole.Kind kind)
            => _roles.TryGetValue(kind, out var role) ? role : null;

        /// <summary>Adds the gameplay component and a collider to your model when needed.</summary>
        T UseRole<T>(SandRole role) where T : Component
        {
            if (role == null) return null;

            var component = role.GetComponent<T>();
            if (component == null) component = role.gameObject.AddComponent<T>();

            EnsureCollider(role.gameObject);
            return component;
        }

        static void EnsureCollider(GameObject go)
        {
            if (go.GetComponentInChildren<Collider>() != null) return;

            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                var sphere = go.AddComponent<SphereCollider>();
                sphere.radius = 1f;
                sphere.isTrigger = true;
                return;
            }

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            var scale = go.transform.lossyScale;
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(bounds.center);
            box.size = new Vector3(SafeDivide(bounds.size.x, scale.x),
                SafeDivide(bounds.size.y, scale.y), SafeDivide(bounds.size.z, scale.z));
        }

        static float SafeDivide(float value, float by)
            => Mathf.Abs(by) < 0.0001f ? value : value / by;

        static Light AddGlow(GameObject go)
        {
            var lightGo = new GameObject("Glow");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.75f, 0.95f);

            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.58f, 0.26f);
            light.range = 9f;
            light.intensity = 2f;
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>
        /// The pile is the dig site. The sand field takes the pile's own radius and height,
        /// the template mound mesh and its collider are switched off, and the grains follow
        /// the field so a scoop changes the heap. No other ground can be dug.
        /// </summary>
        void SetupPile()
        {
            // A custom SandPile role hides the template object before this runs, so
            // prefer the selected role and derive its footprint when it has no grain renderer.
            var pileRole = RoleFor(SandRole.Kind.SandPile);
            var pile = pileRole != null
                ? pileRole.GetComponent<SandGrainPile>()
                : FindAnyObjectByType<SandGrainPile>();

            Vector3 center;
            float radius;
            float height;

            if (pile != null)
            {
                center = pile.transform.position;
                radius = Mathf.Max(1f, pile.Radius);
                height = Mathf.Max(0.5f, pile.Height);
            }
            else if (pileRole != null)
            {
                var renderers = pileRole.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0)
                {
                    Debug.LogWarning("[Sandglass] SandPile role has no Renderer; using the flat beach.");
                    return;
                }

                var bounds = renderers[0].bounds;
                for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                center = bounds.center;
                radius = Mathf.Max(1f, bounds.extents.x, bounds.extents.z);
                height = Mathf.Max(0.5f, bounds.size.y);
            }
            else
            {
                return;
            }

            _sand.BuildPileMound(center.x, center.z, radius, height);
            _sand.SetDigArea(new Vector2(center.x, center.z), radius + 0.15f);

            if (pile != null)
            {
                // The heightfield is the pile now, so the fixed mound mesh must go.
                var core = pile.GetComponent<MeshRenderer>();
                if (core != null) core.enabled = false;

                var hull = pile.GetComponent<Collider>();
                if (hull != null) hull.enabled = false;

                pile.SetGround(_sand);
                pile.MaxChunkBuildsPerFrame = 8;
            }
        }

        /// <summary>Your own pile, beach or water replaces the template mesh. Spawn moves the player.</summary>
        void ApplyArtRoles()
        {
            if (RoleFor(SandRole.Kind.SandPile) != null) HideTemplate("Sand_GrainPile");
            if (RoleFor(SandRole.Kind.Beach) != null) HideTemplate("Beach_Ground");
            if (RoleFor(SandRole.Kind.Water) != null) HideTemplate("Water");

            var spawn = RoleFor(SandRole.Kind.PlayerSpawn);
            if (spawn != null && _scoop != null)
            {
                var player = _scoop.transform;
                player.position = spawn.transform.position + Vector3.up * 0.1f;
                player.rotation = Quaternion.Euler(0f, spawn.transform.eulerAngles.y, 0f);
            }
        }

        static void HideTemplate(string objectName)
        {
            var go = GameObject.Find(objectName);
            if (go != null) go.SetActive(false);
        }
    }
}
