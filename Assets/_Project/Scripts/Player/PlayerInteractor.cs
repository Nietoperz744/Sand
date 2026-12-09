using UnityEngine;
using UnityEngine.InputSystem;

namespace Sandglass.Player
{
    public interface IInteractable
    {
        string Prompt { get; }
        void Interact(GameObject interactor);
    }

    /// <summary>Looks forward from the camera, shows a prompt and presses E to interact.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Transform origin;
        [SerializeField] float range = 3f;
        [SerializeField] LayerMask mask = ~0;
        [SerializeField] InputActionAsset actions;

        static readonly RaycastHit[] Hits = new RaycastHit[16];

        InputAction _interactAction;
        IInteractable _current;

        public IInteractable Current => _current;

        void Awake()
        {
            if (origin == null && Camera.main != null) origin = Camera.main.transform;
        }

        void OnEnable()
        {
            if (actions == null) return;
            _interactAction = actions.FindActionMap("Player", true).FindAction("Interact", true);
            _interactAction.performed += OnInteract;
        }

        void OnDisable()
        {
            if (_interactAction != null) _interactAction.performed -= OnInteract;
        }

        void OnInteract(InputAction.CallbackContext _)
        {
            if (_current != null) _current.Interact(gameObject);
        }

        void Update()
        {
            _current = Probe();
        }

        IInteractable Probe()
        {
            if (origin == null) return null;

            var ray = new Ray(origin.position, origin.forward);

            // Skip the player's own body: the eye sits inside its CharacterController.
            var found = false;
            var best = default(RaycastHit);

            var count = Physics.RaycastNonAlloc(ray, Hits, range, mask, QueryTriggerInteraction.Collide);
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.distance < 0.05f) continue;
                if (hit.collider != null && hit.collider.transform.IsChildOf(transform)) continue;
                if (found && hit.distance >= best.distance) continue;

                best = hit;
                found = true;
            }

            return found ? best.collider.GetComponentInParent<IInteractable>() : null;
        }
    }
}
