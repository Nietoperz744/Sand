using Sandglass.Finds;
using Sandglass.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sandglass.Player
{
    /// <summary>
    /// A handheld-style pulse that points toward the nearest buried find without
    /// revealing it. The short signal and cooldown keep it useful as a clue, not a wallhack.
    /// </summary>
    public class FindDetector : MonoBehaviour
    {
        [SerializeField] float range = 28f;
        [SerializeField] float cooldown = 6f;
        [SerializeField] float signalDuration = 3f;

        Transform _origin;
        SandFindField _finds;
        GameHud _hud;
        float _nextPulseTime;

        public float CooldownRemaining => Mathf.Max(0f, _nextPulseTime - Time.time);

        public void Init(Transform origin, SandFindField finds, GameHud hud)
        {
            _origin = origin;
            _finds = finds;
            _hud = hud;
        }

        void Update()
        {
            if (_origin == null || _finds == null || _hud == null) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;

            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.q.wasPressedThisFrame) return;

            if (Time.time < _nextPulseTime)
            {
                _hud.Toast($"Detector recharging · {CooldownRemaining:0.0}s", 1.5f);
                return;
            }

            _nextPulseTime = Time.time + cooldown;

            if (!_finds.TryGetNearestUncollected(_origin.position, range, out var target, out var distance))
            {
                _hud.Toast("No buried finds in detector range.", 2f);
                return;
            }

            var flatDirection = target - _origin.position;
            flatDirection.y = 0f;
            var bearing = Vector3.SignedAngle(_origin.forward, flatDirection, Vector3.up);

            _hud.ShowDetectorSignal(bearing, distance, signalDuration);
            _hud.Toast("Detector pulse · follow the signal.", 2f);
        }
    }
}
