using Sandglass.Progress;
using Sandglass.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sandglass.World
{
    /// <summary>
    /// Three hand-set lights for the beach: golden hour, morning haze and blue hour.
    /// T cycles them, and the sand darkens as the strata ladder is dug through.
    /// </summary>
    public class BeachMood : MonoBehaviour
    {
        struct Preset
        {
            public string Name;
            public Vector3 SunEuler;
            public Color SunColor;
            public float SunIntensity;
            public Color FogColor;
            public Color Sky;
            public Color Equator;
            public Color Ground;
            public float Ambient;
        }

        static readonly Preset[] Presets =
        {
            new Preset
            {
                Name = "Golden hour",
                SunEuler = new Vector3(28f, 340f, 0f),
                SunColor = new Color(1f, 0.84f, 0.64f),
                SunIntensity = 2.1f,
                FogColor = new Color(0.78f, 0.75f, 0.66f),
                Sky = new Color(0.42f, 0.60f, 0.68f),
                Equator = new Color(0.55f, 0.55f, 0.52f),
                Ground = new Color(0.30f, 0.27f, 0.22f),
                Ambient = 1.2f
            },
            new Preset
            {
                Name = "Morning haze",
                SunEuler = new Vector3(40f, 320f, 0f),
                SunColor = new Color(1f, 0.94f, 0.84f),
                SunIntensity = 1.55f,
                FogColor = new Color(0.86f, 0.86f, 0.80f),
                Sky = new Color(0.58f, 0.70f, 0.76f),
                Equator = new Color(0.68f, 0.68f, 0.62f),
                Ground = new Color(0.42f, 0.38f, 0.30f),
                Ambient = 1.45f
            },
            new Preset
            {
                Name = "Blue hour",
                SunEuler = new Vector3(9f, 300f, 0f),
                SunColor = new Color(0.56f, 0.64f, 0.92f),
                SunIntensity = 0.55f,
                FogColor = new Color(0.28f, 0.34f, 0.46f),
                Sky = new Color(0.20f, 0.27f, 0.42f),
                Equator = new Color(0.24f, 0.26f, 0.32f),
                Ground = new Color(0.10f, 0.10f, 0.12f),
                Ambient = 0.8f
            }
        };

        Light _sun;
        GameHud _hud;

        Vector3 _sunEuler;
        Color _sunColor;
        float _sunIntensity;
        Color _fogColor;
        Color _sky;
        Color _equator;
        Color _ground;
        float _ambient;

        public event System.Action Changed;

        public int Index { get; private set; }

        public void Init(Light sun, GameHud hud, int index)
        {
            _sun = sun;
            _hud = hud;
            Index = Mathf.Clamp(index, 0, Presets.Length - 1);
            var p = Presets[Index];

            _sunEuler = p.SunEuler;
            _sunColor = p.SunColor;
            _sunIntensity = p.SunIntensity;
            _fogColor = p.FogColor;
            _sky = p.Sky;
            _equator = p.Equator;
            _ground = p.Ground;
            _ambient = p.Ambient;
            Apply();
        }

        public void SetIndex(int index)
        {
            Index = Mathf.Clamp(index, 0, Presets.Length - 1);
            Changed?.Invoke();
            _hud?.Toast($"Light: {Presets[Index].Name}", 2.2f);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tKey.wasPressedThisFrame)
                SetIndex((Index + 1) % Presets.Length);

            var p = Presets[Index];
            var k = 1f - Mathf.Exp(-Time.deltaTime * 1.6f);

            _sunEuler = Vector3.Lerp(_sunEuler, p.SunEuler, k);
            _sunColor = Color.Lerp(_sunColor, p.SunColor, k);
            _sunIntensity = Mathf.Lerp(_sunIntensity, p.SunIntensity, k);
            _fogColor = Color.Lerp(_fogColor, p.FogColor, k);
            _sky = Color.Lerp(_sky, p.Sky, k);
            _equator = Color.Lerp(_equator, p.Equator, k);
            _ground = Color.Lerp(_ground, p.Ground, k);
            _ambient = Mathf.Lerp(_ambient, p.Ambient, k);
            Apply();
        }

        void Apply()
        {
            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.Euler(_sunEuler);
                _sun.color = _sunColor;
                _sun.intensity = _sunIntensity;
            }

            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
            RenderSettings.ambientIntensity = _ambient;
            RenderSettings.fogColor = _fogColor;
        }
    }

    /// <summary>
    /// Darkens the sand material as the player digs into a deeper stratum. It only
    /// changes a shared colour, so it costs nothing per frame.
    /// </summary>
    public class SandStratumTint : MonoBehaviour
    {
        Material _material;
        Color _target;
        Color _from;

        public void Init(Material material, float depth)
        {
            _material = material;
            var stratum = StratumLadder.ForDepth(depth);
            _from = stratum.SandColor;
            _target = stratum.SandColor;
        }

        public void SetDepth(float depth)
        {
            var next = StratumLadder.ForDepth(depth).SandColor;
            if (next == _target) return;
            _from = _material != null ? _material.GetColor("_BaseColor") : next;
            _target = next;
        }

        void Update()
        {
            if (_material == null) return;
            var current = _material.GetColor("_BaseColor");
            if (Vector4.Distance(current, _target) < 0.002f) return;
            _material.SetColor("_BaseColor", Color.Lerp(current, _target, 1f - Mathf.Exp(-Time.deltaTime * 0.9f)));
        }
    }
}
