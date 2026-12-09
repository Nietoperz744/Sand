using Sandglass.Player;
using Sandglass.Sand;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sandglass.EditorTools
{
    /// <summary>
    /// Builds the flat beach template scene from code, so the scene never has to be
    /// hand-authored or merged by hand. Run from the menu Sandglass > Build Template Scene.
    /// </summary>
    public static class TemplateSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Beach_Template.unity";
        const string MaterialFolder = "Assets/_Project/Art/Materials";
        const string MeshFolder = "Assets/_Project/Art/Meshes";
        const string SettingsFolder = "Assets/_Project/Settings";
        const string ControlsPath = "Assets/_Project/Scripts/Player/PlayerControls.inputactions";

        [MenuItem("Sandglass/Build Template Scene")]
        public static void Build()
        {
            EnsureFolder("Assets/_Project/Scenes");
            EnsureFolder(MaterialFolder);
            EnsureFolder(MeshFolder);
            EnsureFolder(SettingsFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sandMat = GetOrCreateMaterial("Sand", new Color(0.90f, 0.82f, 0.66f), 0.05f);
            var pileCoreMat = GetOrCreateMaterial("SandPileCore", new Color(0.38f, 0.30f, 0.21f), 0f);
            var grainMat = GetOrCreateGrainMaterial();
            var groundMat = GetOrCreateMaterial("BeachGround", new Color(0.84f, 0.75f, 0.59f), 0.0f);
            var waterMat = GetOrCreateMaterial("Water", new Color(0.12f, 0.42f, 0.45f), 0.75f);
            var timberMat = GetOrCreateMaterial("Timber", new Color(0.34f, 0.21f, 0.13f), 0.1f);

            SetupLighting();
            SetupVolume();

            // Flat beach: the sand field sits on top of a flat ground plane. Water is at +Z.
            var ground = CreateBox("Beach_Ground", new Vector3(0f, -0.1f, -5f), new Vector3(240f, 0.2f, 240f), groundMat, true);
            ground.isStatic = true;

            var water = CreateBox("Water", new Vector3(0f, 0.05f, 90f), new Vector3(240f, 0.1f, 120f), waterMat, false);
            water.isStatic = true;

            var sand = CreateSandField(sandMat, 70f, 0.8f, 0f);
            var pile = CreateSandPile(pileCoreMat, grainMat);

            CreateBox("WeighHut_Greybox", new Vector3(-13f, 1.2f, -18f), new Vector3(4f, 2.4f, 3.5f), timberMat, true);

            // Low dune ridge behind the player, so the inland edge is not an empty line.
            CreateBox("Dune_Ridge", new Vector3(0f, 1.2f, -46f), new Vector3(90f, 2.4f, 18f), sandMat, false);

            var grains = CreateLooseGrains(sand, pile, grainMat);

            CreatePlayer(sand, grains);
            CreateBeachMarkers(timberMat);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Sandglass] Template scene built at {ScenePath}");
        }

        static void SetupLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.84f, 0.64f);
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            // A low sun over a faceted mound needs a little bias, or the surface self-shadows.
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;
            // Low warm sun at the player's right shoulder, so the beach and the pile face the light.
            sunGo.transform.rotation = Quaternion.Euler(28f, 340f, 0f);

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.60f, 0.68f);   // cool sea light from above
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.55f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.27f, 0.22f);
            RenderSettings.ambientIntensity = 1.2f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.75f, 0.66f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 220f;
        }

        static void SetupVolume()
        {
            var profilePath = $"{SettingsFolder}/Beach_GlobalVolume.asset";
            AssetDatabase.DeleteAsset(profilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);

            AddOverride<Bloom>(profile, b =>
            {
                b.intensity.Override(0.45f);
                b.threshold.Override(1.1f);
                b.scatter.Override(0.6f);
            });

            AddOverride<Tonemapping>(profile, t => t.mode.Override(TonemappingMode.ACES));

            AddOverride<ColorAdjustments>(profile, c =>
            {
                c.postExposure.Override(0.1f);
                c.contrast.Override(8f);
                c.saturation.Override(10f);
                c.colorFilter.Override(new Color(1f, 0.98f, 0.94f));
            });

            AddOverride<Vignette>(profile, v =>
            {
                v.intensity.Override(0.18f);
                v.smoothness.Override(0.45f);
            });

            AssetDatabase.SaveAssets();

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.sharedProfile = profile;
        }

        static void AddOverride<T>(VolumeProfile profile, System.Action<T> configure) where T : VolumeComponent
        {
            var component = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(component, profile);
            configure(component);
            EditorUtility.SetDirty(component);
        }

        static SandField CreateSandField(Material sandMat, float size, float baseHeight, float peakHeight)
        {
            var go = new GameObject("Sand_Beach");
            go.transform.position = new Vector3(0f, 0.02f, -5f);

            go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = sandMat;
            renderer.shadowCastingMode = ShadowCastingMode.On;

            var field = go.AddComponent<SandField>();
            SetFloat(field, "size", size);
            SetFloat(field, "baseHeight", baseHeight);
            SetFloat(field, "peakHeight", peakHeight);
            field.Generate();

            // Save the generated mesh so the beach is visible in the Editor before Play.
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            var oldMeshPath = $"{MeshFolder}/SandPile_Template.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(oldMeshPath) != null) AssetDatabase.DeleteAsset(oldMeshPath);

            var meshPath = $"{MeshFolder}/SandField_Template.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            return field;
        }

        static SandGrainPhysics CreateLooseGrains(SandField sand, SandGrainPile pile, Material grainMat)
        {
            var go = new GameObject("LooseGrains");
            var physics = go.AddComponent<SandGrainPhysics>();
            SetReference(physics, "sandField", sand);
            SetReference(physics, "pile", pile);
            SetReference(physics, "grainMaterial", grainMat);
            return physics;
        }

        static void CreatePlayer(SandField sand, SandGrainPhysics grains)
        {
            var player = new GameObject("Player");
            // Spawn on the sand, facing the sea (+Z).
            player.transform.position = new Vector3(0f, 1f, -26f);

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 50f;
            controller.stepOffset = 0.45f;

            var cameraGo = new GameObject("PlayerCamera");
            cameraGo.transform.SetParent(player.transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            var cam = cameraGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            cam.tag = "MainCamera";
            cameraGo.AddComponent<AudioListener>();

            var tool = CreateHands(cameraGo.transform);

            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            if (actions == null) Debug.LogError($"[Sandglass] Missing input actions at {ControlsPath}");

            var fps = player.AddComponent<FirstPersonController>();
            SetReference(fps, "actions", actions);
            SetReference(fps, "cameraPivot", cameraGo.transform);
            SetReference(fps, "sandField", sand);

            var interactor = player.AddComponent<PlayerInteractor>();
            SetReference(interactor, "origin", cameraGo.transform);
            SetReference(interactor, "actions", actions);

            var scoop = player.AddComponent<PlayerScoop>();
            SetReference(scoop, "actions", actions);
            SetReference(scoop, "origin", cameraGo.transform);
            SetReference(scoop, "sandField", sand);
            SetReference(scoop, "tool", tool);
            SetReference(scoop, "grains", grains);
        }

        /// <summary>
        /// The sand pile. A dark, slightly smaller mound fills the gaps, and SandGrainPile
        /// streams the grains that cover it, so the pile reads as millions of small balls.
        /// </summary>
        static SandGrainPile CreateSandPile(Material coreMat, Material grainMat)
        {
            var go = new GameObject("Sand_GrainPile");
            // The sand field surface sits at y = 0.82, so the pile rests on the beach, not in it.
            go.transform.position = new Vector3(4.8f, 0.82f, -15f);
            go.transform.rotation = Quaternion.Euler(0f, 34f, 0f);

            // The core is a smooth, slightly smaller mound, so the grain skin always sits outside it.
            var core = SandPileMesh.Generate(3.86f, 2.70f, 34, 12, 0, 4242, 0.1f);
            core.name = "SandPile_Core";

            var corePath = $"{MeshFolder}/SandPile_Core.asset";
            AssetDatabase.DeleteAsset(corePath);
            AssetDatabase.CreateAsset(core, corePath);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = core;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = coreMat;
            renderer.shadowCastingMode = ShadowCastingMode.On;

            // Convex colliders are limited to 255 polygons, so the collider gets its own
            // coarse hull. The detailed mesh stays visual only.
            var hull = SandPileMesh.Generate(3.8f, 2.66f, 18, 3, 0, 4242, 0.05f);
            hull.name = "SandPile_Collider";

            var hullPath = $"{MeshFolder}/SandPile_Collider.asset";
            AssetDatabase.DeleteAsset(hullPath);
            AssetDatabase.CreateAsset(hull, hullPath);

            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = hull;
            collider.convex = true;

            var grains = go.AddComponent<SandGrainPile>();
            SetFloat(grains, "radius", 4f);
            SetFloat(grains, "height", 2.8f);
            SetFloat(grains, "shellDepth", 0.045f);
            SetFloat(grains, "chunkSize", 0.4f);
            SetFloat(grains, "grainsPerCubicMeter", 220000f);
            SetFloat(grains, "minGrainRadius", 0.009f);
            SetFloat(grains, "maxGrainRadius", 0.02f);
            SetInt(grains, "maxGrainsPerFrame", 500000);
            SetInt(grains, "maxCachedChunks", 520);
            SetReference(grains, "grainMaterial", grainMat);
            return grains;
        }

        static Material GetOrCreateGrainMaterial()
        {
            var path = $"{MaterialFolder}/GrainImpostor.mat";
            var shader = Shader.Find("Sandglass/GrainImpostor");
            if (shader == null)
            {
                Debug.LogError("[Sandglass] GrainImpostor shader not found");
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The demo tool: hands that hold a shovel. Any SandTool can take its place.</summary>
        static SandTool CreateHands(Transform camera)
        {
            var skin = GetOrCreateMaterial("Skin", new Color(0.82f, 0.62f, 0.48f), 0.1f);
            var metal = GetOrCreateMaterial("Metal", new Color(0.30f, 0.32f, 0.35f), 0.4f);
            var wood = GetOrCreateMaterial("Timber", new Color(0.34f, 0.21f, 0.13f), 0.1f);

            var root = new GameObject("Hands");
            root.transform.SetParent(camera, false);

            var handMesh = SaveMesh(LowPolyProps.Hand(), "Hand");

            var right = CreateProp("Hand_Right", root.transform, handMesh, skin,
                new Vector3(0.27f, -0.33f, 0.60f), Quaternion.Euler(-4f, -12f, 6f), 1.2f);

            var left = CreateProp("Hand_Left", root.transform, handMesh, skin,
                new Vector3(-0.31f, -0.40f, 0.60f), Quaternion.Euler(2f, 16f, -8f), 1.2f);

            var shovel = CreateProp("Shovel", right, SaveMesh(LowPolyProps.ShovelShaft(), "ShovelShaft"), wood,
                new Vector3(0f, -0.03f, 0.10f), Quaternion.Euler(-48f, 0f, 0f), 1f);

            CreateProp("ShovelBlade", shovel, SaveMesh(LowPolyProps.ShovelBlade(), "ShovelBlade"), metal,
                Vector3.zero, Quaternion.identity, 1f);

            // The sand area on the blade. Its scale is the box the grains fill.
            var fillVolume = new GameObject("FillVolume");
            fillVolume.transform.SetParent(shovel, false);
            fillVolume.transform.localPosition = new Vector3(0f, -0.368f, 0.11f);
            fillVolume.transform.localScale = new Vector3(0.135f, 0.06f, 0.15f);

            var toolFill = fillVolume.AddComponent<SandToolFill>();
            SetReference(toolFill, "volume", fillVolume.transform);
            SetReference(toolFill, "grainMaterial", GetOrCreateGrainMaterial());

            var hands = root.AddComponent<PlayerHands>();
            SetReference(hands, "rightHand", right);
            SetReference(hands, "leftHand", left);

            var tool = root.AddComponent<HandShovelTool>();
            SetFloat(tool, "capacity", 0.25f);
            SetFloat(tool, "digRadius", 0.34f);
            SetFloat(tool, "digDepth", 0.26f);
            SetFloat(tool, "scoopDuration", 0.85f);
            SetFloat(tool, "digNormalizedTime", 0.46f);
            SetReference(tool, "tipPoint", fillVolume.transform);
            SetReference(tool, "fill", toolFill);
            SetReference(tool, "hands", hands);
            return tool;
        }

        static Transform CreateProp(string name, Transform parent, Mesh mesh, Material material,
            Vector3 position, Quaternion rotation, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = Vector3.one * scale;

            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        static Mesh SaveMesh(Mesh mesh, string fileName)
        {
            var path = $"{MeshFolder}/{fileName}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void CreateBeachMarkers(Material timberMat)
        {
            // Two posts mark the path inland, so the eye has a way out of the frame.
            CreateBox("PathPost_A", new Vector3(-6f, 1.9f, -34f), new Vector3(0.25f, 2.2f, 0.25f), timberMat, true);
            CreateBox("PathPost_B", new Vector3(6f, 1.9f, -34f), new Vector3(0.25f, 2.2f, 0.25f), timberMat, true);
        }

        static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            var go = GameObject.CreatePrimitive(collider ? PrimitiveType.Cube : PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;

            if (!collider)
            {
                var existing = go.GetComponent<Collider>();
                if (existing != null) Object.DestroyImmediate(existing);
            }

            return go;
        }

        static Material GetOrCreateMaterial(string name, Color color, float smoothness)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void SetInt(Component component, string fieldName, int value)
        {
            var so = new SerializedObject(component);
            var property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogWarning($"[Sandglass] Field '{fieldName}' not found on {component.GetType().Name}");
                return;
            }

            property.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloat(Component component, string fieldName, float value)
        {
            var so = new SerializedObject(component);
            var property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogWarning($"[Sandglass] Field '{fieldName}' not found on {component.GetType().Name}");
                return;
            }

            property.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetReference(Component component, string fieldName, Object value)
        {
            var so = new SerializedObject(component);
            var property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogWarning($"[Sandglass] Field '{fieldName}' not found on {component.GetType().Name}");
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            var leaf = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
