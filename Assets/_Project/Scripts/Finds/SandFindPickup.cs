using Sandglass.Player;
using UnityEngine;

namespace Sandglass.Finds
{
    /// <summary>Lets the look ray pick a find up once the sand has uncovered it.</summary>
    public class SandFindPickup : MonoBehaviour, IInteractable
    {
        SandFindField _field;
        SandFind _find;
        GameObject _body;

        public void Bind(SandFindField field, SandFind find, GameObject body)
        {
            _field = field;
            _find = find;
            _body = body;
        }

        public string Prompt
        {
            get
            {
                if (_find == null) return string.Empty;
                var coins = Mathf.Max(1, Mathf.RoundToInt(_find.value * _find.quality));
                if (_find.quality < 0.999f) return $"Take {_find.name} (chipped) · {coins} coins";
                if (!_find.revealed) return $"Brush the sand off the {_find.name}";
                return $"Take {_find.name} · {coins} coins";
            }
        }

        public void Interact(GameObject interactor)
        {
            if (_find == null) return;

            if (!_find.revealed)
            {
                // Not out yet: brushing close to it is the way, not grabbing.
                return;
            }

            _field?.Collect(_find);
            if (_body != null) _body.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
