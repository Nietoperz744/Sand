using Sandglass.Sand;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sandglass.Player
{
    /// <summary>
    /// The two hands verbs: hold the left mouse button to scoop sand into the held tool,
    /// hold the right mouse button to brush a thin layer away. Press E with empty air in
    /// front of you to tip the sand out again.
    ///
    /// It only talks to SandTool, so a shovel, a bucket or any custom model works the same.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController))]
    public class PlayerScoop : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] InputActionAsset actions;
        [SerializeField] Transform origin;

        [Header("Tool")]
        [Tooltip("The tool in hand. Any SandTool works: shovel, bucket, custom model.")]
        [SerializeField] SandTool tool;
        [SerializeField] SandGrainPhysics grains;

        [Header("Scoop")]
        [SerializeField] SandField sandField;
        [Tooltip("How far in front of the eye sand can be scooped, in metres. Raise this to reach higher up the pile.")]
        [SerializeField] float reach = 4.4f;

        [Header("Brush")]
        [Tooltip("Radius of the soft brush, in metres.")]
        [SerializeField] float brushRadius = 0.3f;
        [Tooltip("Metres of sand depth removed per second by the brush.")]
        [SerializeField] float brushRate = 0.35f;

        [Header("Feel")]
        [Tooltip("Metres the eye drops while the tool is full.")]
        [SerializeField] float scoopDip = 0.1f;
        [SerializeField] bool showHud = true;

        InputAction _scoopAction;
        InputAction _brushAction;
        InputAction _interactAction;

        FirstPersonController _controller;
        PlayerInteractor _interactor;

        static readonly RaycastHit[] Hits = new RaycastHit[16];

        Vector3 _aimPoint;
        bool _aimValid;
        float _charge;
        float _tipPour;
        float _tipRate;
        Vector3 _tipSpot;

        /// <summary>Cubic metres of sand in the tool right now.</summary>
        public float Carried => tool != null ? tool.Carry : 0f;

        /// <summary>True when the tool can hold no more sand.</summary>
        public bool ToolFull => tool != null ? tool.IsFull : true;

        /// <summary>The tool in hand, for the upgrade shop and the furnace.</summary>
        public SandTool Tool => tool;

        /// <summary>How far the scoop can reach, in metres. Read by the HUD and by tests.</summary>
        public float Reach => reach;

        /// <summary>Hides this script's small debug box when the game HUD is on.</summary>
        public bool HudVisible
        {
            get => showHud;
            set => showHud = value;
        }

        /// <summary>Takes sand out of the tool, for selling. Returns how much came out.</summary>
        public float TakeCarried(float volume)
        {
            return tool != null ? tool.TakeSand(volume) : 0f;
        }

        /// <summary>Plays the tip animation without pouring sand on the ground.</summary>
        public void PlayTipAnimation()
        {
            if (tool != null) tool.PlayTip();
        }

        void Awake()
        {
            _controller = GetComponent<FirstPersonController>();
            _interactor = GetComponent<PlayerInteractor>();
            if (origin == null && Camera.main != null) origin = Camera.main.transform;
            if (sandField == null) sandField = FindAnyObjectByType<SandField>();
            if (tool == null) tool = FindAnyObjectByType<SandTool>();
        }

        void OnEnable()
        {
            if (actions == null) return;

            var map = actions.FindActionMap("Player", true);
            _scoopAction = map.FindAction("Scoop", true);
            _brushAction = map.FindAction("Brush", true);
            _interactAction = map.FindAction("Interact", true);
            _interactAction.performed += OnInteractPerformed;
        }

        void OnDisable()
        {
            if (_interactAction != null) _interactAction.performed -= OnInteractPerformed;
        }

        void Update()
        {
            if (actions == null || sandField == null || origin == null || tool == null) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (Time.time < _controller.CursorLockGraceUntil) return;

            _aimValid = TryAimSand(out _aimPoint);

            var scooping = ScoopHeld();
            var brushing = BrushHeld();

            // One scoop per animation. Holding the button starts the next one when it ends.
            if (scooping) tool.TryPlayScoop();
            if (tool.ConsumeDig()) Dig();

            if (!scooping && !brushing)
                _charge = Mathf.MoveTowards(_charge, 0f, Time.deltaTime * 2f);

            // Sand runs off the tool while it tips over, so the fill drains and a mound grows.
            if (_tipPour > 0f)
            {
                var dt = Time.deltaTime;
                _tipPour -= dt;

                var taken = tool.TakeSand(_tipRate * dt);
                if (taken > 0f) sandField.Deposit(_tipSpot, 0.5f, taken);

                if (grains != null)
                {
                    grains.Pour(tool.TipPoint);
                    grains.Pour(tool.TipPoint);
                }

                if (_tipPour <= 0f)
                {
                    var left = tool.TakeAll();
                    if (left > 0f) sandField.Deposit(_tipSpot, 0.5f, left);
                }
            }

            if (brushing) Brush(Time.deltaTime);

            // The eye drops with the weight of the sand and rises again as it leaves the tool.
            _controller.SetCameraDip(tool.Fill01 * scoopDip);
        }

        /// <summary>
        /// Left mouse, read from the action or straight from the mouse. The direct check is a
        /// safety net, so a broken action map or a lost focus never stops the scoop.
        /// </summary>
        bool ScoopHeld()
        {
            if (_scoopAction != null && _scoopAction.IsPressed()) return true;
            if (Mouse.current != null && Mouse.current.leftButton.isPressed) return true;
            return Gamepad.current != null && Gamepad.current.rightTrigger.isPressed;
        }

        bool BrushHeld()
        {
            if (_brushAction != null && _brushAction.IsPressed()) return true;
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) return true;
            return Gamepad.current != null && Gamepad.current.leftTrigger.isPressed;
        }

        /// <summary>One dig, called on the frame the tool reaches the sand.</summary>
        void Dig()
        {
            if (!_aimValid || ToolFull) return;

            // The grab grows with each scoop in a row, so digging feels like it bites deeper.
            _charge = Mathf.MoveTowards(_charge, 1f, 0.25f);

            var radius = tool.DigRadius * (0.8f + 0.2f * _charge);
            var depth = tool.DigDepth * (0.75f + 0.25f * _charge);
            var removed = sandField.Scoop(_aimPoint, radius, depth);
            tool.AddSand(removed);

            // Grains spray up out of the hole and land again on the sand.
            if (grains != null && removed > 0f)
                grains.Burst(_aimPoint + Vector3.up * 0.04f, -origin.forward + Vector3.up * 0.8f, 90, 1.7f, 1.1f);
        }

        void Brush(float dt)
        {
            _charge = Mathf.MoveTowards(_charge, 0f, dt * 2f);
            if (!_aimValid || ToolFull) return;

            var removed = sandField.Scoop(_aimPoint, brushRadius, brushRate * dt);
            tool.AddSand(removed);
        }

        void OnInteractPerformed(InputAction.CallbackContext _)
        {
            // E belongs to the interactor first. Only tip the sand when nothing is in reach.
            if (tool == null || tool.Carry <= 0f) return;
            if (_interactor != null && _interactor.Current != null) return;

            var spot = transform.position + transform.forward * 0.9f;
            if (!sandField.Contains(spot.x, spot.z)) spot = transform.position;

            tool.PlayTip();
            _tipSpot = spot;
            _tipPour = 0.55f;
            _tipRate = tool.Carry / 0.55f;
            _charge = 0f;
        }

        /// <summary>
        /// Walks the aim ray until it passes under the sand surface. The sand field has no
        /// collider, so a normal raycast cannot find it. Solid objects block the scoop.
        /// </summary>
        bool TryAimSand(out Vector3 point)
        {
            var ray = new Ray(origin.position, origin.forward);

            // Solid objects block the scoop. The player's own body does not: the eye sits
            // inside the CharacterController, which would otherwise report a hit at 0 m and
            // stop the scoop before it starts.
            var limit = reach;
            var count = Physics.RaycastNonAlloc(ray, Hits, reach, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.distance < 0.05f) continue;
                if (hit.collider != null && hit.collider.transform.IsChildOf(transform)) continue;

                limit = Mathf.Min(limit, hit.distance + 0.05f);
            }

            const float step = 0.06f;
            for (var d = 0.15f; d <= limit; d += step)
            {
                var p = ray.GetPoint(d);
                if (!sandField.Contains(p.x, p.z)) continue;

                var surface = sandField.SampleHeight(p.x, p.z);
                if (p.y > surface) continue;

                point = new Vector3(p.x, surface, p.z);
                return true;
            }

            // Fall back to the spot under the crosshair, so a near miss does not block the dig.
            var probe = ray.GetPoint(Mathf.Min(limit, reach * 0.65f));
            if (sandField.Contains(probe.x, probe.z))
            {
                var surface = sandField.SampleHeight(probe.x, probe.z);
                if (probe.y < surface + 0.9f)
                {
                    point = new Vector3(probe.x, surface, probe.z);
                    return true;
                }
            }

            point = ray.GetPoint(limit);
            return false;
        }

        void OnGUI()
        {
            if (!showHud || tool == null) return;

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.12f, 0.1f, 0.08f) }
            };

            var box = new Rect(12f, 12f, 280f, 74f);
            GUI.color = new Color(1f, 0.97f, 0.9f, 0.82f);
            GUI.Box(box, GUIContent.none);
            GUI.color = Color.white;

            GUI.Label(new Rect(24f, 18f, 260f, 20f), $"Sand in tool: {tool.Carry:0.000} / {tool.Capacity:0.000} m³", style);
            GUI.Label(new Rect(24f, 40f, 260f, 20f), ToolFull ? "Tool full — press E to tip" : "LMB scoop · RMB brush", style);
            GUI.Label(new Rect(24f, 60f, 300f, 20f), $"{(_aimValid ? "aim ok" : "aim miss")} · {tool.GetType().Name}", style);
        }
    }
}
