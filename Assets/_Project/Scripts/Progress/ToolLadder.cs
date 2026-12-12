using Sandglass.Economy;
using Sandglass.Player;
using Sandglass.Sand;
using Sandglass.UI;
using UnityEngine;

namespace Sandglass.Progress
{
    /// <summary>
    /// The tool ladder of the sand tier: hand shovel, wide blade, long handled scoop.
    /// Each tier changes the shape of a trip (bigger grab, longer dig), not just a number.
    /// Buy the next one at the tool rack, and the shovel in your hands grows.
    /// </summary>
    public class ToolLadder : MonoBehaviour, IInteractable
    {
        public static readonly string[] TierNames = { "Hand shovel", "Wide blade", "Long handled scoop" };
        public static readonly float[] Capacities = { 0.25f, 0.70f, 1.60f };
        public static readonly float[] DigRadii = { 0.34f, 0.44f, 0.58f };
        public static readonly float[] DigDepths = { 0.26f, 0.35f, 0.44f };
        public static readonly int[] Prices = { 0, 120, 420 };

        SandTool _tool;
        Wallet _wallet;
        GameHud _hud;
        Transform _shovel;
        Transform _blade;

        public int Tier { get; private set; }

        public void Init(SandTool tool, Wallet wallet, GameHud hud)
        {
            _tool = tool;
            _wallet = wallet;
            _hud = hud;

            if (tool != null)
            {
                foreach (var child in tool.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "Shovel") _shovel = child;
                    if (child.name == "ShovelBlade") _blade = child;
                }
            }

            Apply();
        }

        public string Prompt
        {
            get
            {
                if (Tier >= TierNames.Length - 1) return "Scoop: fully upgraded";
                if (_wallet == null) return TierNames[Tier + 1];
                return $"Upgrade to {TierNames[Tier + 1]} · {Prices[Tier + 1]} coins";
            }
        }

        public void Interact(GameObject interactor)
        {
            if (Tier >= TierNames.Length - 1) return;

            var next = Tier + 1;
            if (_wallet == null || !_wallet.TrySpend(Prices[next]))
            {
                _hud?.Toast($"Need {Prices[next]} coins for the {TierNames[next]}", 2.4f);
                return;
            }

            SetTier(next);
            _hud?.Toast($"New tool: {TierNames[next]} · holds {Capacities[next]:0.00} m³", 3.5f);
        }

        /// <summary>Used by a save load. Does not charge coins.</summary>
        public void SetTier(int tier)
        {
            Tier = Mathf.Clamp(tier, 0, TierNames.Length - 1);
            Apply();
        }

        void Apply()
        {
            if (_tool == null) return;

            _tool.ApplyStats(Capacities[Tier], DigRadii[Tier], DigDepths[Tier]);

            // A bigger tool in the hands, not only a bigger number in the HUD.
            if (_shovel != null) _shovel.localScale = Vector3.one * (1f + Tier * 0.12f);
            if (_blade != null) _blade.localScale = Vector3.one * (1f + Tier * 0.18f);
        }
    }
}
