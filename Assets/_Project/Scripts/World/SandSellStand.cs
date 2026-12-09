using Sandglass.Player;
using UnityEngine;

namespace Sandglass.World
{
    /// <summary>
    /// A beach stall that buys the sand in your tool. Walk up and press E to sell
    /// everything the tool holds. It only reads the tool through PlayerScoop, so any
    /// scoop or bucket model works.
    /// </summary>
    public class SandSellStand : MonoBehaviour, IInteractable
    {
        [Header("Money")]
        [Tooltip("Coins paid for one cubic metre of sand.")]
        [SerializeField] float pricePerCubicMeter = 40f;

        [Header("Feel")]
        [Tooltip("Metres at which the sell prompt shows. E works a little closer.")]
        [SerializeField] float noticeRange = 4.5f;
        [SerializeField] bool showHud = true;

        float _flash;
        int _lastCoins;
        bool _inReach;
        PlayerScoop _player;

        /// <summary>Coins the stand has paid out so far.</summary>
        public int Coins { get; private set; }

        /// <summary>Cubic metres sold so far.</summary>
        public float SoldVolume { get; private set; }

        public string Prompt
        {
            get
            {
                var sand = _player != null ? _player.Carried : 0f;
                if (sand < 0.001f) return "Sell sand: bring some in your tool";

                return $"Sell {sand:0.00} m³ for {CoinsFor(sand)} coins";
            }
        }

        void Update()
        {
            if (_flash > 0f) _flash -= Time.deltaTime;

            if (_player == null) _player = FindAnyObjectByType<PlayerScoop>();
            if (_player == null) return;

            _inReach = Vector3.Distance(_player.transform.position, transform.position) < noticeRange;
        }

        public void Interact(GameObject interactor)
        {
            var scoop = interactor != null ? interactor.GetComponent<PlayerScoop>() : _player;
            if (scoop == null) return;

            var sand = scoop.Carried;
            if (sand < 0.001f) return;

            var sold = scoop.TakeCarried(sand);
            if (sold <= 0f) return;

            _lastCoins = CoinsFor(sold);
            Coins += _lastCoins;
            SoldVolume += sold;
            _flash = 1.6f;

            // The same tip animation as tipping on the ground, but the sand is sold.
            scoop.PlayTipAnimation();
        }

        int CoinsFor(float volume) => Mathf.Max(1, Mathf.RoundToInt(volume * pricePerCubicMeter));

        void OnGUI()
        {
            if (!showHud) return;

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.12f, 0.1f, 0.08f) }
            };

            var big = new GUIStyle(style) { fontSize = 18, fontStyle = FontStyle.Bold };

            // Coins, top right.
            var box = new Rect(Screen.width - 172f, 12f, 160f, 34f);
            GUI.color = new Color(1f, 0.97f, 0.9f, 0.82f);
            GUI.Box(box, GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 12f, box.y + 8f, 140f, 24f), $"{Coins} coins", big);

            if (_flash > 0f)
            {
                GUI.Label(new Rect(box.x - 60f, box.y + 40f, 200f, 24f), $"+{_lastCoins}", big);
            }

            if (!_inReach) return;

            // Prompt, bottom centre.
            var prompt = new Rect(Screen.width * 0.5f - 190f, Screen.height - 96f, 380f, 34f);
            GUI.color = new Color(1f, 0.97f, 0.9f, 0.85f);
            GUI.Box(prompt, GUIContent.none);
            GUI.color = Color.white;

            var text = _player != null && _player.Carried > 0.001f ? $"E  {Prompt}" : Prompt;
            GUI.Label(new Rect(prompt.x + 14f, prompt.y + 8f, prompt.width - 28f, 22f), text, style);
        }
    }
}
