using System;
using UnityEngine;

namespace Sandglass.Economy
{
    /// <summary>
    /// The one place money lives: coins from sand and finds, glass from the furnace,
    /// and the balance that the stand and the shops read. Every system may add and
    /// spend through this, so the number on screen is always the real number.
    /// </summary>
    public class Wallet : MonoBehaviour
    {
        [SerializeField] int startingCoins;

        public event Action Changed;

        public int Coins { get; private set; }
        public int Glass { get; private set; }
        public int Earned { get; private set; }

        public bool Has(int coins) => coins <= Coins;

        void Awake()
        {
            Coins = Mathf.Max(0, startingCoins);
        }

        public void Add(int coins)
        {
            if (coins <= 0) return;
            Coins += coins;
            Earned += coins;
            Changed?.Invoke();
        }

        public bool TrySpend(int coins)
        {
            if (coins < 0 || Coins < coins) return false;
            Coins -= coins;
            Changed?.Invoke();
            return true;
        }

        public void AddGlass(int ingots)
        {
            if (ingots <= 0) return;
            Glass += ingots;
            Changed?.Invoke();
        }

        public bool TryTakeGlass(int ingots)
        {
            if (ingots <= 0 || Glass < ingots) return false;
            Glass -= ingots;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Sets the balance when a save loads. Does not count as earnings.</summary>
        public void Restore(int coins, int glass)
        {
            Coins = Mathf.Max(0, coins);
            Glass = Mathf.Max(0, glass);
            Changed?.Invoke();
        }
    }
}
