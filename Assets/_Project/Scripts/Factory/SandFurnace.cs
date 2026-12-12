using Sandglass.Economy;
using Sandglass.Player;
using Sandglass.UI;
using UnityEngine;

namespace Sandglass.Factory
{
    /// <summary>
    /// The first machine of the glass tier: feed it sand and it pours glass ingots.
    /// It is slow on purpose, so the hands stay busy, and it glows like a small fire
    /// at the edge of the beach at blue hour.
    /// </summary>
    public class SandFurnace : MonoBehaviour, IInteractable
    {
        [SerializeField] float sandPerIngot = 0.35f;
        [SerializeField] float secondsPerIngot = 5f;
        [SerializeField] float maxSand = 2f;

        Wallet _wallet;
        PlayerScoop _scoop;
        GameHud _hud;
        Light _glow;
        float _flicker;

        float _sand;
        int _ingots;
        float _timer;

        public float SandStore => _sand;
        public int Ingots => _ingots;

        public void Init(Wallet wallet, PlayerScoop scoop, GameHud hud, Light glow)
        {
            _wallet = wallet;
            _scoop = scoop;
            _hud = hud;
            _glow = glow;
            _flicker = Random.value * 10f;
        }

        public string Prompt
        {
            get
            {
                var carry = _scoop != null ? _scoop.Carried : 0f;

                if (carry > 0.005f && _sand < maxSand)
                    return $"Feed the furnace · {carry:0.00} m³";
                if (_ingots > 0)
                    return $"Take {_ingots} glass";
                if (_sand >= sandPerIngot)
                    return $"Furnace is pouring glass · {_sand:0.00} m³ in";
                return "Furnace · bring sand";
            }
        }

        public void Interact(GameObject interactor)
        {
            var carry = _scoop != null ? _scoop.Carried : 0f;

            if (carry > 0.005f && _sand < maxSand)
            {
                var room = Mathf.Max(0f, maxSand - _sand);
                var given = _scoop.TakeCarried(Mathf.Min(carry, room));
                _sand += given;
                _hud?.Toast($"Furnace fed · {given:0.00} m³", 2.2f);
                return;
            }

            if (_ingots > 0)
            {
                _wallet?.AddGlass(_ingots);
                _hud?.Toast($"+{_ingots} glass  ·  sell it at the stand or the noticeboard", 3.2f);
                _ingots = 0;
            }
        }

        void Update()
        {
            if (_glow != null)
            {
                _flicker += Time.deltaTime * 6f;
                var burning = _sand >= sandPerIngot ? 1f : 0.45f;
                _glow.intensity = burning * (1.6f + Mathf.PerlinNoise(_flicker, 0.3f) * 0.9f);
            }

            if (_sand < sandPerIngot) return;

            _timer += Time.deltaTime;
            if (_timer < secondsPerIngot) return;

            _timer = 0f;
            _sand = Mathf.Max(0f, _sand - sandPerIngot);
            _ingots++;
        }
    }
}
