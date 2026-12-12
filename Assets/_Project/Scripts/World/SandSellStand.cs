using Sandglass.Economy;
using Sandglass.Game;
using Sandglass.Player;
using Sandglass.UI;
using UnityEngine;

namespace Sandglass.World
{
    /// <summary>
    /// The counter that buys your sand and glass. It reads only PlayerScoop and the
    /// Wallet, so any tool model works. Sand pays per cubic metre, glass pays per ingot,
    /// and a counter upgrade raises both. Coins jump out of the tray when you sell.
    /// </summary>
    public class SandSellStand : MonoBehaviour, IInteractable
    {
        [Header("Prices")]
        [Tooltip("Coins paid for one cubic metre of sand at counter level 1.")]
        [SerializeField] float pricePerCubicMeter = 40f;
        [SerializeField] int glassPrice = 90;

        [Header("Feel")]
        [SerializeField] float noticeRange = 4.5f;
        [SerializeField] bool showHud = true;

        Wallet _wallet;
        GameHud _hud;
        PlayerScoop _player;
        Transform _dressing;
        float _flash;
        int _lastCoins;
        bool _inReach;

        public int PriceLevel { get; private set; } = 1;

        public float SoldVolume { get; private set; }

        public int Coins => _wallet != null ? _wallet.Coins : 0;

        public float PricePerCubicMeter => pricePerCubicMeter * (1f + 0.35f * (PriceLevel - 1));

        public int GlassPrice => glassPrice * PriceLevel;

        public int UpgradeCost => 180 * PriceLevel;

        public event System.Action<int> Sold;

        public string Prompt
        {
            get
            {
                var sand = _player != null ? _player.Carried : 0f;
                if (sand > 0.001f) return $"Sell {sand:0.00} m³ sand for {CoinsFor(sand)} coins";

                var glass = _wallet != null ? _wallet.Glass : 0;
                if (glass > 0) return $"Sell {glass} glass for {glass * GlassPrice} coins";

                return "Bring sand or glass to sell";
            }
        }

        public void Init(Wallet wallet, GameHud hud)
        {
            _wallet = wallet;
            _hud = hud;
            showHud = false;
            BuildDressing();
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
            if (sand > 0.001f)
            {
                var sold = scoop.TakeCarried(sand);
                if (sold <= 0f) return;

                _lastCoins = CoinsFor(sold);
                _wallet?.Add(_lastCoins);
                SoldVolume += sold;
                _flash = 1.6f;

                scoop.PlayTipAnimation();
                CoinBurst.Play(transform.position + transform.up * 1.15f + transform.forward * 0.35f, _lastCoins);
                _hud?.Toast($"Sold {sold:0.00} m³  ·  +{_lastCoins} coins", 2.6f);
                Sold?.Invoke(_lastCoins);
                return;
            }

            var glass = _wallet != null ? _wallet.Glass : 0;
            if (glass > 0 && _wallet.TryTakeGlass(glass))
            {
                _lastCoins = glass * GlassPrice;
                _wallet.Add(_lastCoins);
                _flash = 1.6f;

                CoinBurst.Play(transform.position + transform.up * 1.15f + transform.forward * 0.35f, _lastCoins);
                _hud?.Toast($"Sold {glass} glass  ·  +{_lastCoins} coins", 2.6f);
                Sold?.Invoke(_lastCoins);
            }
        }

        int CoinsFor(float volume) => Mathf.Max(1, Mathf.RoundToInt(volume * PricePerCubicMeter));

        public void SetPriceLevel(int level)
        {
            PriceLevel = Mathf.Clamp(level, 1, 3);
            BuildDressing();
        }

        /// <summary>The counter visibly changes: a brass scale plate and a stack of coins.</summary>
        void BuildDressing()
        {
            if (_dressing != null) Destroy(_dressing.gameObject);

            var root = new GameObject("CounterDressing");
            root.transform.SetParent(transform, false);
            _dressing = root.transform;

            var brass = GameMeshes.Solid(new Color(0.82f, 0.65f, 0.30f), 0.7f);
            GameMeshes.Prop("ScalePlate", root.transform, GameMeshes.Box(new Vector3(0.52f, 0.035f, 0.30f)), brass,
                new Vector3(-0.55f, 1.10f + 0.02f, 0.28f), Quaternion.identity, Vector3.one);

            if (PriceLevel < 2) return;

            GameMeshes.Prop("ScalePost", root.transform, GameMeshes.Post(0.26f, 0.05f), brass,
                new Vector3(-0.55f, 1.12f, 0.28f), Quaternion.identity, Vector3.one);

            for (var level = 1; level < PriceLevel; level++)
            {
                for (var i = 0; i < 4; i++)
                {
                    var coin = GameMeshes.Prop($"Coin_{level}_{i}", root.transform, GameMeshes.Disc(0.045f, 0.012f, 10), brass,
                        new Vector3(-0.12f + level * 0.10f, 1.10f + i * 0.014f, 0.30f), Quaternion.identity, Vector3.one);
                    coin.transform.localRotation = Quaternion.Euler(0f, i * 21f, 0f);
                }
            }
        }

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

            var prompt = new Rect(Screen.width * 0.5f - 190f, Screen.height - 96f, 380f, 34f);
            GUI.color = new Color(1f, 0.97f, 0.9f, 0.85f);
            GUI.Box(prompt, GUIContent.none);
            GUI.color = Color.white;

            var text = _player != null && _player.Carried > 0.001f ? $"E  {Prompt}" : Prompt;
            GUI.Label(new Rect(prompt.x + 14f, prompt.y + 8f, prompt.width - 28f, 22f), text, style);
        }
    }
}
