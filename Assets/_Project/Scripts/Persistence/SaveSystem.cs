using Sandglass.Economy;
using Sandglass.Finds;
using Sandglass.Game;
using Sandglass.Orders;
using Sandglass.Progress;
using Sandglass.Sand;
using Sandglass.UI;
using Sandglass.World;
using UnityEngine;

namespace Sandglass.Persistence
{
    /// <summary>
    /// One versioned JSON save in the player data folder. It stores the sand heights,
    /// the finds, the money, the tool tier and the counter level, so coming back to
    /// the beach gives the same beach.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        [System.Serializable]
        public class SaveData
        {
            public int version = 3;
            public float heightMin;
            public float heightRange;
            public int coins;
            public int glass;
            public int toolTier;
            public int priceLevel;
            public int orderIndex;
            public float orderDelivered;
            public int mood;
            public float soldVolume;
            public float maxDepth;
            public float playTime;
            public string heights;
            public System.Collections.Generic.List<SandFind> finds = new System.Collections.Generic.List<SandFind>();
        }

        SandField _sand;
        Wallet _wallet;
        SandFindField _finds;
        ToolLadder _tools;
        SandSellStand _stand;
        OrderBoard _orders;
        BeachMood _mood;
        GameHud _hud;

        float _nextAutoSave;
        float _startTime;

        public bool Dirty { get; private set; }
        public string FilePath => System.IO.Path.Combine(Application.persistentDataPath, "Sandglass", "save.json");

        public void Init(SandField sand, Wallet wallet, SandFindField finds, ToolLadder tools,
            SandSellStand stand, OrderBoard orders, BeachMood mood, GameHud hud)
        {
            _sand = sand;
            _wallet = wallet;
            _finds = finds;
            _tools = tools;
            _stand = stand;
            _orders = orders;
            _mood = mood;
            _hud = hud;
            _startTime = Time.time;

            _nextAutoSave = Time.time + 25f;
            if (wallet != null) wallet.Changed += MarkDirty;
        }

        public void MarkDirty() => Dirty = true;

        public SaveData LoadFile()
        {
            try
            {
                if (!System.IO.File.Exists(FilePath)) return null;
                var json = System.IO.File.ReadAllText(FilePath);
                var data = JsonUtility.FromJson<SaveData>(json);

                // Version 2 changed the beach into a pile-only dig site. Old saves do not fit.
                if (data == null || data.version < 2)
                {
                    Debug.Log("[Sandglass] Old save ignored, the beach shape changed.");
                    return null;
                }

                return data;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Sandglass] Save load failed: {e.Message}");
                return null;
            }
        }

        public void Save(bool quiet = false)
        {
            if (_sand == null || _wallet == null) return;

            try
            {
                var data = new SaveData
                {
                    coins = _wallet.Coins,
                    glass = _wallet.Glass,
                    toolTier = _tools != null ? _tools.Tier : 0,
                    priceLevel = _stand != null ? _stand.PriceLevel : 1,
                    orderIndex = _orders != null ? _orders.Index : 0,
                    orderDelivered = _orders != null ? _orders.Delivered : 0f,
                    mood = _mood != null ? _mood.Index : 0,
                    soldVolume = _stand != null ? _stand.SoldVolume : 0f,
                    maxDepth = BeachGame.Instance != null ? BeachGame.Instance.MaxDepth : 0f,
                    playTime = _startTime > 0f ? Time.time - _startTime : 0f,
                    heightMin = Mathf.Min(0f, _sand.BaseHeight),
                    heightRange = Mathf.Max(0.01f, _sand.BaseHeight + _sand.PeakHeight * 1.05f - Mathf.Min(0f, _sand.BaseHeight)),
                    heights = System.Convert.ToBase64String(_sand.ExportHeights(
                        Mathf.Min(0f, _sand.BaseHeight),
                        Mathf.Max(0.01f, _sand.BaseHeight + _sand.PeakHeight * 1.05f - Mathf.Min(0f, _sand.BaseHeight)))),
                    finds = new System.Collections.Generic.List<SandFind>(_finds != null ? _finds.Finds : new SandFind[0])
                };

                var folder = System.IO.Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(folder)) System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllText(FilePath, JsonUtility.ToJson(data));

                Dirty = false;
                if (!quiet) _hud?.Toast("Saved");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Sandglass] Save failed: {e.Message}");
            }
        }

        void Update()
        {
            if (Dirty && Time.time >= _nextAutoSave)
            {
                _nextAutoSave = Time.time + 25f;
                Save(true);
            }

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.f5Key.wasPressedThisFrame) Save();
        }

        void OnApplicationQuit()
        {
            if (Dirty) Save(true);
        }

        /// <summary>Erases the save. Not bound to a key, so it cannot happen by accident.</summary>
        public void Delete()
        {
            try
            {
                if (System.IO.File.Exists(FilePath)) System.IO.File.Delete(FilePath);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Sandglass] Save delete failed: {e.Message}");
            }
        }
    }
}
