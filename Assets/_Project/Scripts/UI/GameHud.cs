using Sandglass.Economy;
using Sandglass.Player;
using Sandglass.Sand;
using UnityEngine;

namespace Sandglass.UI
{
    /// <summary>
    /// One clean screen: coins, glass, the sand in the tool, the crosshair, the prompt
    /// for what E does, a find toast and the story line. It reads the other systems,
    /// it never changes them.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        Wallet _wallet;
        SandTool _tool;
        PlayerInteractor _interactor;

        string _toast;
        float _toastUntil;
        string _story;
        float _storyUntil;
        float _shownCoins;
        float _detectorBearing;
        float _detectorDistance;
        float _detectorUntil;

        static readonly string[] DetectorDirections = { "↑", "↗", "→", "↘", "↓", "↙", "←", "↖" };

        GUIStyle _label;
        GUIStyle _small;
        GUIStyle _big;
        GUIStyle _center;

        /// <summary>One line under the coins, set by the order board.</summary>
        public System.Func<string> StatusLine;

        /// <summary>The beach sound, for the corner mute button.</summary>
        public Sandglass.Audio.BeachAudio Audio;

        public void Init(Wallet wallet, SandTool tool, PlayerInteractor interactor)
        {
            _wallet = wallet;
            _tool = tool;
            _interactor = interactor;
            _shownCoins = wallet != null ? wallet.Coins : 0f;
        }

        public void Toast(string text, float seconds = 3f)
        {
            _toast = text;
            _toastUntil = Time.time + seconds;
        }

        public void Story(string text, float seconds = 6f)
        {
            _story = text;
            _storyUntil = Time.time + seconds;
        }

        /// <summary>Shows a short directional hint from the latest detector pulse.</summary>
        public void ShowDetectorSignal(float bearing, float distance, float seconds)
        {
            _detectorBearing = bearing;
            _detectorDistance = distance;
            _detectorUntil = Time.time + seconds;
        }

        public void Refresh() => BuildStyles();

        void BuildStyles()
        {
            _label = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                normal = { textColor = new Color(0.14f, 0.11f, 0.08f) }
            };
            _small = new GUIStyle(_label) { fontSize = 12 };
            _big = new GUIStyle(_label) { fontSize = 19, fontStyle = FontStyle.Bold };
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
        }

        void Update()
        {
            if (_wallet == null) return;

            // The counter rolls up, so money reads as a number that moves.
            _shownCoins = Mathf.MoveTowards(_shownCoins, _wallet.Coins, Mathf.Max(12f, Mathf.Abs(_wallet.Coins - _shownCoins)) * Time.unscaledDeltaTime * 3f);
        }

        void OnGUI()
        {
            if (_wallet == null) return;
            if (_label == null) BuildStyles();

            if (Audio != null)
            {
                var button = new Rect(14f, 12f, 116f, 26f);
                var style = new GUIStyle(GUI.skin.button) { fontSize = 12 };
                if (GUI.Button(button, Audio.Muted ? "Sound: off (M)" : "Sound: on (M)", style))
                    Audio.Toggle();
            }

            var top = new Rect(Screen.width - 208f, 12f, 196f, _wallet.Glass > 0 ? 74f : 52f);
            Fill(top, new Color(1f, 0.96f, 0.88f, 0.86f));
            GUI.Label(new Rect(top.x + 14f, top.y + 9f, 180f, 26f), $"{Mathf.RoundToInt(_shownCoins)} coins", _big);
            if (_wallet.Glass > 0)
                GUI.Label(new Rect(top.x + 14f, top.y + 42f, 180f, 20f), $"{_wallet.Glass} glass", _label);

            if (StatusLine != null)
            {
                var line = StatusLine();
                if (!string.IsNullOrEmpty(line))
                    GUI.Label(new Rect(top.x - 120f, top.y + top.height + 6f, 322f, 20f), line, new GUIStyle(_small) { alignment = TextAnchor.MiddleRight });
            }

            DrawTool();
            DrawCrosshair();
            DrawPrompt();
            DrawStory();
            DrawDetector();
            DrawToast();

            GUI.Label(new Rect(14f, Screen.height - 26f, 420f, 20f), "T  time of day   ·   F5  save   ·   E  use or tip", _small);
        }

        void DrawTool()
        {
            if (_tool == null) return;

            const float w = 232f;
            var x = 18f;
            var y = Screen.height - 78f;

            Fill(new Rect(x, y, w, 16f), new Color(0.16f, 0.13f, 0.10f, 0.55f));
            var fill = new Rect(x + 2f, y + 2f, (w - 4f) * _tool.Fill01, 12f);
            Fill(fill, new Color(0.93f, 0.80f, 0.52f, 0.95f));

            GUI.Label(new Rect(x, y - 22f, 340f, 20f),
                $"sand {_tool.Carry:0.00} / {_tool.Capacity:0.00} m³{(_tool.IsFull ? "  ·  full" : "")}", _label);
        }

        void DrawCrosshair()
        {
            Fill(new Rect(Screen.width * 0.5f - 2f, Screen.height * 0.5f - 2f, 4f, 4f), new Color(0.1f, 0.08f, 0.05f, 0.55f));
        }

        void DrawPrompt()
        {
            if (_interactor == null || _interactor.Current == null) return;

            var text = _interactor.Current.Prompt;
            if (string.IsNullOrEmpty(text)) return;

            var rect = new Rect(Screen.width * 0.5f - 220f, Screen.height - 118f, 440f, 34f);
            Fill(rect, new Color(1f, 0.96f, 0.88f, 0.9f));
            GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 22f), $"E   {text}", _center);
        }

        void DrawDetector()
        {
            if (Time.time > _detectorUntil) return;

            var index = Mathf.RoundToInt(_detectorBearing / 45f) % DetectorDirections.Length;
            if (index < 0) index += DetectorDirections.Length;
            var arrow = DetectorDirections[index];
            var remaining = Mathf.Clamp01((_detectorUntil - Time.time) / 0.45f);
            var rect = new Rect(Screen.width * 0.5f - 116f, 64f, 232f, 48f);
            Fill(rect, new Color(0.10f, 0.16f, 0.15f, 0.78f * remaining));

            var style = new GUIStyle(_center)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.88f, 0.95f, 0.79f, remaining) }
            };
            GUI.Label(new Rect(rect.x + 8f, rect.y + 3f, 216f, 40f),
                $"DETECTOR  {arrow}  {_detectorDistance:0} m", style);
        }

        void DrawToast()
        {
            if (Time.time > _toastUntil || string.IsNullOrEmpty(_toast)) return;

            var fade = Mathf.Clamp01((_toastUntil - Time.time) / 0.8f);
            var rect = new Rect(Screen.width * 0.5f - 190f, Screen.height * 0.5f + 46f, 380f, 30f);
            Fill(rect, new Color(0.12f, 0.10f, 0.07f, 0.7f * fade));
            var style = new GUIStyle(_center) { normal = { textColor = new Color(1f, 0.88f, 0.66f, fade) }, fontSize = 16 };
            GUI.Label(rect, _toast, style);
        }

        void DrawStory()
        {
            if (Time.time > _storyUntil || string.IsNullOrEmpty(_story)) return;

            var fade = Mathf.Clamp01((_storyUntil - Time.time) / 1.5f);
            var rect = new Rect(Screen.width * 0.5f - 320f, 24f, 640f, 30f);
            Fill(rect, new Color(0.12f, 0.10f, 0.07f, 0.6f * fade));
            var style = new GUIStyle(_center) { normal = { textColor = new Color(1f, 0.92f, 0.76f, fade) }, fontSize = 16, fontStyle = FontStyle.Italic };
            GUI.Label(rect, _story, style);
        }

        static void Fill(Rect rect, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
