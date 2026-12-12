using Sandglass.Economy;
using Sandglass.Player;
using Sandglass.UI;
using UnityEngine;

namespace Sandglass.Orders
{
    /// <summary>
    /// The noticeboard at the beach edge. The town asks for sand or glass, and you walk
    /// the goods to the board and press E. One order at a time, one line of story per
    /// delivery, so the beach has a reason without a menu.
    /// </summary>
    public class OrderBoard : MonoBehaviour, IInteractable
    {
        public class Order
        {
            public string customer;
            public bool wantsGlass;
            public float sand;
            public int glass;
            public int paid;
            public string line;
        }

        static readonly string[] Customers =
        {
            "The cliff café", "The lighthouse keeper", "The little museum", "A kid with a jar",
            "The boat yard", "The Sunday market", "The glassworks guild", "The harbour office"
        };

        static readonly string[] SandLines =
        {
            "The café wants clean sand for its terrace. It pays in coins and lemonade.",
            "The keeper is repointing the lighthouse steps. Sand, and not too wet.",
            "The museum is rebuilding one old pier plank at a time.",
            "The kid is starting a bottle collection. Sand first, bottles later.",
            "The boat yard needs ballast. They never ask where it comes from.",
            "The market lays sand on the path so the stalls do not sink.",
            "The guild is testing a new mould. They need a floor of fine sand.",
            "The harbour office fills the flood sacks before the spring tide."
        };

        static readonly string[] GlassLines =
        {
            "The café orders two green glass jars. Local glass, they insist.",
            "The keeper wants a new lens blank. It has to be whole and clear.",
            "The museum takes any old glass you find in the sand and pays well.",
            "A jar of marbles, for a birthday. The whole town is invited.",
            "The boat yard takes glass floats for the nets.",
            "The market wants a dozen small bottles by Sunday.",
            "The guild buys anything the furnace can pour. They are rebuilding.",
            "The harbour office orders a storm lantern glass."
        };

        Wallet _wallet;
        PlayerScoop _scoop;
        GameHud _hud;

        Order _current;
        float _delivered;

        public event System.Action Changed;

        public int Index { get; private set; }
        public float Delivered => _delivered;

        public void Init(Wallet wallet, PlayerScoop scoop, GameHud hud)
        {
            _wallet = wallet;
            _scoop = scoop;
            _hud = hud;
            SetIndex(0);
        }

        public void SetIndex(int index)
        {
            Index = Mathf.Max(0, index);
            _current = Make(Index);
            _delivered = 0f;
        }

        /// <summary>Restores an order and its partial sand delivery from a save.</summary>
        public void SetProgress(int index, float delivered)
        {
            SetIndex(index);
            if (_current != null && !_current.wantsGlass)
                _delivered = Mathf.Clamp(delivered, 0f, _current.sand);
        }

        public string Status
        {
            get
            {
                if (_current == null) return string.Empty;

                if (_current.wantsGlass)
                    return $"Order · {_current.customer}: {_current.glass} glass";

                return $"Order · {_current.customer}: {_delivered:0.00} / {_current.sand:0.00} m³ sand";
            }
        }

        public string Prompt
        {
            get
            {
                if (_current == null) return string.Empty;

                if (_current.wantsGlass)
                    return _wallet != null && _wallet.Glass >= _current.glass
                        ? $"Deliver {_current.glass} glass · {_current.paid} coins"
                        : $"{_current.customer} needs {_current.glass} glass";

                var left = Mathf.Max(0f, _current.sand - _delivered);
                var carry = _scoop != null ? _scoop.Carried : 0f;
                return carry > 0.01f
                    ? $"Deliver sand · {left:0.00} m³ still needed"
                    : $"{_current.customer} needs {left:0.00} m³ more sand";
            }
        }

        public void Interact(GameObject interactor)
        {
            if (_current == null) return;

            if (_current.wantsGlass)
            {
                if (_wallet == null || !_wallet.TryTakeGlass(_current.glass))
                {
                    _hud?.Toast($"The furnace must pour {_current.glass} glass first", 2.6f);
                    return;
                }

                Complete();
                return;
            }

            if (_scoop == null) return;

            var left = Mathf.Max(0f, _current.sand - _delivered);
            if (left <= 0f)
            {
                Complete();
                return;
            }

            var carried = _scoop.Carried;
            if (carried < 0.005f)
            {
                _hud?.Toast("Bring sand from the beach in your tool", 2.6f);
                return;
            }

            var given = _scoop.TakeCarried(Mathf.Min(carried, left));
            _delivered += given;
            Changed?.Invoke();
            _hud?.Toast($"Delivered {given:0.00} m³");

            if (_delivered + 0.001f >= _current.sand) Complete();
        }

        void Complete()
        {
            _hud?.Story(_current.line, 6f);
            _wallet?.Add(_current.paid);
            _hud?.Toast($"Order done for {_current.customer}  ·  +{_current.paid} coins", 4f);

            Index++;
            _current = Make(Index);
            _delivered = 0f;
        }

        static Order Make(int index)
        {
            var customer = Customers[Mathf.Abs(index) % Customers.Length];
            var wantsGlass = index % 3 == 2;

            if (wantsGlass)
            {
                var count = 2 + index % 3;
                return new Order
                {
                    customer = customer,
                    wantsGlass = true,
                    glass = count,
                    paid = 110 * count + 40,
                    line = GlassLines[Mathf.Abs(index) % GlassLines.Length]
                };
            }

            var sand = 0.6f + 0.35f * Mathf.Abs(index % 4);
            return new Order
            {
                customer = customer,
                sand = sand,
                paid = Mathf.RoundToInt(sand * 70f),
                line = SandLines[Mathf.Abs(index) % SandLines.Length]
            };
        }
    }
}
