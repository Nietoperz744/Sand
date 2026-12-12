using Sandglass.Player;
using Sandglass.UI;
using Sandglass.World;
using UnityEngine;

namespace Sandglass.Economy
{
    /// <summary>
    /// Two things in the weigh hut. The scale upgrades the counter so sand pays more,
    /// and the tailings bin gives a little sand back, so a player who spent every coin
    /// can never be stuck with an empty beach and no tool.
    /// </summary>
    public class WeighHutStation : MonoBehaviour, IInteractable
    {
        public enum Mode
        {
            CounterUpgrade,
            Tailings
        }

        [SerializeField] Mode mode = Mode.CounterUpgrade;
        [SerializeField] float tailingsSeconds = 18f;
        [SerializeField] float tailingsVolume = 0.12f;

        SandSellStand _stand;
        Wallet _wallet;
        PlayerScoop _scoop;
        GameHud _hud;
        float _readyAt;

        public void Init(Mode stationMode, SandSellStand stand, Wallet wallet, PlayerScoop scoop, GameHud hud)
        {
            mode = stationMode;
            _stand = stand;
            _wallet = wallet;
            _scoop = scoop;
            _hud = hud;
            _readyAt = Time.time + 2f;
        }

        public string Prompt
        {
            get
            {
                if (mode == Mode.Tailings)
                {
                    var wait = _readyAt - Time.time;
                    if (wait > 0f) return $"Tailings settle in {Mathf.CeilToInt(wait)} s";
                    return $"Take recovered sand · {tailingsVolume:0.00} m³";
                }

                if (_stand == null) return "Counter scale";
                if (_stand.PriceLevel >= 3) return $"Counter maxed · {_stand.PricePerCubicMeter:0} coins per m³";
                return $"Upgrade counter · {_stand.UpgradeCost} coins · +35% price";
            }
        }

        public void Interact(GameObject interactor)
        {
            if (mode == Mode.Tailings)
            {
                if (Time.time < _readyAt)
                {
                    _hud?.Toast("The tailings are still settling", 2f);
                    return;
                }

                var tool = _scoop != null ? _scoop.Tool : null;
                if (tool == null) return;

                var space = tool.Capacity - tool.Carry;
                if (space < 0.001f)
                {
                    _hud?.Toast("Your tool is full", 2f);
                    return;
                }

                var given = tool.AddSand(Mathf.Min(tailingsVolume, space));
                _readyAt = Time.time + tailingsSeconds;
                _hud?.Toast($"Recovered {given:0.00} m³ from the tailings", 2.4f);
                return;
            }

            if (_stand == null || _wallet == null) return;

            if (_stand.PriceLevel >= 3)
            {
                _hud?.Toast("The counter cannot be upgraded more", 2f);
                return;
            }

            var cost = _stand.UpgradeCost;
            if (!_wallet.TrySpend(cost))
            {
                _hud?.Toast($"Need {cost} coins for the counter upgrade", 2.4f);
                return;
            }

            _stand.SetPriceLevel(_stand.PriceLevel + 1);
            _hud?.Toast($"Counter upgraded · sand now pays {_stand.PricePerCubicMeter:0} per m³", 3.4f);
        }
    }
}
