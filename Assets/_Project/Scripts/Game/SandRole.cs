using UnityEngine;

namespace Sandglass.Game
{
    /// <summary>
    /// Drop this on any model and pick what it is. The game then uses your model in place
    /// of its own placeholder: the shop, the furnace, the tool rack, the order board,
    /// the weigh hut, the pile, the beach, the water or the player start.
    ///
    /// The game adds the matching gameplay component and a collider if your model has
    /// none, so a plain imported mesh works.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Sandglass/Sand Role")]
    public class SandRole : MonoBehaviour
    {
        public enum Kind
        {
            Shop,
            Furnace,
            ToolRack,
            OrderBoard,
            WeighHut,
            CounterScale,
            TailingsBin,
            SandPile,
            Beach,
            Water,
            PlayerSpawn
        }

        [Tooltip("What this model is. The game drops its placeholder and uses this model.\n\n" +
                 "Shop: sells sand and glass.\n" +
                 "Furnace: turns sand into glass.\n" +
                 "ToolRack: sells tool upgrades.\n" +
                 "OrderBoard: town orders.\n" +
                 "WeighHut: the hut shell only.\n" +
                 "CounterScale: the counter upgrade.\n" +
                 "TailingsBin: gives sand back.\n" +
                 "SandPile: hides the template pile.\n" +
                 "Beach: hides the template ground.\n" +
                 "Water: hides the template water.\n" +
                 "PlayerSpawn: the player starts here.")]
        [SerializeField] Kind role = Kind.Shop;

        [Tooltip("Set by the template on its own props. Leave this off on your models.")]
        [SerializeField] bool placeholder;

        public Kind Role => role;

        public bool IsPlaceholder => placeholder;

        /// <summary>Used by the template builder and the runtime props.</summary>
        public void Set(Kind kind, bool isPlaceholder = false)
        {
            role = kind;
            placeholder = isPlaceholder;
        }
    }
}
