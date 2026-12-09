using Sandglass.Sand;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sandglass.Player
{
    /// <summary>
    /// First person walk, sprint, jump, look and crouch, with grounding that samples the
    /// SandField instead of using a MeshCollider.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] InputActionAsset actions;

        [Header("Move")]
        [SerializeField] float walkSpeed = 3.2f;
        [SerializeField] float sprintSpeed = 5.6f;
        [SerializeField] float crouchSpeed = 1.4f;
        [SerializeField] float acceleration = 14f;
        [Tooltip("How fast the body changes direction in the air. Lower than on the ground.")]
        [SerializeField] float airAcceleration = 4f;
        [SerializeField] float gravity = -20f;
        [SerializeField] float standHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.1f;

        [Header("Jump")]
        [Tooltip("Peak height of a jump, in metres.")]
        [SerializeField] float jumpHeight = 1.05f;
        [Tooltip("Seconds after walking off an edge when a jump still counts.")]
        [SerializeField] float coyoteTime = 0.12f;
        [Tooltip("Seconds a jump press is remembered before the feet touch the ground.")]
        [SerializeField] float jumpBufferTime = 0.15f;

        [Header("Look")]
        [SerializeField] Transform cameraPivot;
        [SerializeField] float mouseSensitivity = 0.12f;
        [SerializeField] float maxPitch = 85f;

        [Header("Camera")]
        [Tooltip("How quickly the eye height follows crouch and sand.")]
        [SerializeField] float cameraFollowSpeed = 14f;
        [Tooltip("Up and down head bob in metres while walking. 0 turns it off.")]
        [SerializeField] float headBobAmount = 0.035f;
        [SerializeField] float headBobFrequency = 9f;
        [Tooltip("Metres per second the scoop camera dip recovers.")]
        [SerializeField] float dipRecoverySpeed = 0.35f;
        [Tooltip("Field of view added while sprinting, in degrees.")]
        [SerializeField] float sprintFovBoost = 5f;
        [SerializeField] float fovFollowSpeed = 6f;

        [Header("Ground")]
        [SerializeField] SandField sandField;
        [SerializeField] float groundOffset = 0.02f;

        [Header("Cursor")]
        [Tooltip("Seconds the scoop ignores the mouse after the cursor locks again.")]
        [SerializeField] float clickLockGrace = 0.2f;

        InputAction _moveAction;
        InputAction _lookAction;
        InputAction _crouchAction;
        InputAction _pauseAction;
        InputAction _jumpAction;
        InputAction _sprintAction;

        CharacterController _controller;
        Camera _camera;
        Vector3 _horizontalVelocity;
        float _verticalVelocity;
        float _pitch;
        float _cameraDip;
        float _bobPhase;
        float _baseFov = 70f;
        float _lastGroundedTime = -999f;
        float _jumpPressedTime = -999f;
        float _lastBobSign;
        bool _wasGrounded;
        bool _cursorLocked = true;

        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsGrounded { get; private set; }
        public float CursorLockGraceUntil { get; private set; }

        /// <summary>Raised on each footstep, with the foot point and how fast the player moves.</summary>
        public event System.Action<Vector3, float> Footstep;

        /// <summary>Raised when the player lands from a fall, with the point and the fall speed.</summary>
        public event System.Action<Vector3, float> Landed;

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
            if (cameraPivot != null)
            {
                _camera = cameraPivot.GetComponent<Camera>();
                if (_camera != null) _baseFov = _camera.fieldOfView;
            }

            if (sandField == null) sandField = FindAnyObjectByType<SandField>();
        }

        void OnEnable()
        {
            if (actions == null) return;
            var map = actions.FindActionMap("Player", true);
            _moveAction = map.FindAction("Move", true);
            _lookAction = map.FindAction("Look", true);
            _crouchAction = map.FindAction("Crouch", true);
            _pauseAction = map.FindAction("Pause", true);
            _jumpAction = map.FindAction("Jump", true);
            _sprintAction = map.FindAction("Sprint", true);

            map.Enable();
            _pauseAction.performed += OnPausePerformed;
            _jumpAction.performed += OnJumpPerformed;
            LockCursor(true);
        }

        void OnDisable()
        {
            if (actions == null) return;
            actions.FindActionMap("Player", true).Disable();
            if (_pauseAction != null) _pauseAction.performed -= OnPausePerformed;
            if (_jumpAction != null) _jumpAction.performed -= OnJumpPerformed;
        }

        void OnPausePerformed(InputAction.CallbackContext _) => LockCursor(!_cursorLocked);

        void OnJumpPerformed(InputAction.CallbackContext _) => _jumpPressedTime = Time.time;

        void LockCursor(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            if (actions == null) return;

            // Clicking the view locks the cursor again, so look never stops at the window edge.
            if (!_cursorLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                CursorLockGraceUntil = Time.time + clickLockGrace;
                LockCursor(true);
            }

            KeepCursorLocked();
            Look();
            Move();
        }

        /// <summary>Puts the cursor back into the view if Unity or the window lost it.</summary>
        void KeepCursorLocked()
        {
            if (!_cursorLocked) return;
            if (Cursor.lockState == CursorLockMode.Locked && !Cursor.visible) return;
            LockCursor(true);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _cursorLocked) LockCursor(true);
        }

        void LateUpdate()
        {
            UpdateCameraPose(Time.deltaTime);
        }

        /// <summary>Moves the eye to the right height with a smooth step, plus a walk bob.</summary>
        void UpdateCameraPose(float dt)
        {
            if (cameraPivot == null) return;

            _cameraDip = Mathf.MoveTowards(_cameraDip, 0f, dipRecoverySpeed * dt);

            var speed = new Vector2(_horizontalVelocity.x, _horizontalVelocity.z).magnitude;
            var speedRatio = Mathf.Clamp(speed / Mathf.Max(0.01f, walkSpeed), 0f, 1.6f);
            if (IsGrounded) _bobPhase += dt * headBobFrequency * speedRatio;
            var bob = IsGrounded ? Mathf.Sin(_bobPhase) * headBobAmount * speedRatio : 0f;

            // Each half bob is one footfall, which kicks sand up from the beach.
            if (IsGrounded && speedRatio > 0.3f)
            {
                var sign = Mathf.Sign(Mathf.Sin(_bobPhase));
                if (_lastBobSign != 0f && sign != _lastBobSign)
                    Footstep?.Invoke(transform.position, speedRatio);
                _lastBobSign = sign;
            }
            else
            {
                _lastBobSign = 0f;
            }

            var target = _controller.height - 0.15f - _cameraDip + bob;
            var local = cameraPivot.localPosition;
            local.y = Mathf.Lerp(local.y, target, 1f - Mathf.Exp(-cameraFollowSpeed * dt));
            cameraPivot.localPosition = local;

            if (_camera != null)
            {
                var targetFov = _baseFov + (IsSprinting && IsGrounded ? sprintFovBoost : 0f);
                _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, targetFov, 1f - Mathf.Exp(-fovFollowSpeed * dt));
            }
        }

        void Look()
        {
            if (!_cursorLocked) return;

            var delta = _lookAction.ReadValue<Vector2>() * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - delta.y, -maxPitch, maxPitch);

            transform.Rotate(Vector3.up, delta.x, Space.Self);
            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        void Move()
        {
            IsCrouching = _crouchAction.IsPressed();

            var targetHeight = IsCrouching ? crouchHeight : standHeight;
            _controller.height = Mathf.MoveTowards(_controller.height, targetHeight, 6f * Time.deltaTime);
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);

            var input = _moveAction.ReadValue<Vector2>();
            IsSprinting = _sprintAction.IsPressed() && !IsCrouching && input.sqrMagnitude > 0.01f;

            var speed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;
            var wish = (transform.right * input.x + transform.forward * input.y) * speed;
            var accel = IsGrounded ? acceleration : airAcceleration;
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, wish, accel * Time.deltaTime);

            var feet = transform.position.y;
            var sandY = sandField != null && sandField.Contains(transform.position.x, transform.position.z)
                ? sandField.SampleHeight(transform.position.x, transform.position.z)
                : float.NegativeInfinity;

            IsGrounded = _controller.isGrounded || feet <= sandY + groundOffset + 0.15f;
            var fallSpeed = _verticalVelocity;

            if (IsGrounded)
            {
                _lastGroundedTime = Time.time;
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
            }

            // Jump: buffer the press and allow a short coyote window after leaving the ground.
            var buffered = Time.time - _jumpPressedTime <= jumpBufferTime;
            var canJump = Time.time - _lastGroundedTime <= coyoteTime;
            if (buffered && canJump)
            {
                _verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                _jumpPressedTime = -999f;
                _lastGroundedTime = -999f;
                IsGrounded = false;
            }

            _verticalVelocity += gravity * Time.deltaTime;

            var motion = _horizontalVelocity + Vector3.up * _verticalVelocity;
            _controller.Move(motion * Time.deltaTime);

            // Ride the sand surface when the pile rises under the player's feet.
            if (sandY > float.NegativeInfinity)
            {
                var p = transform.position;
                if (p.y < sandY + groundOffset)
                {
                    p.y = sandY + groundOffset;
                    transform.position = p;
                    _verticalVelocity = 0f;
                }
            }

            if (IsGrounded && !_wasGrounded && fallSpeed < -3f)
                Landed?.Invoke(transform.position, -fallSpeed);

            _wasGrounded = IsGrounded;
        }

        /// <summary>Lowers the eye by a small amount, used to sell the weight of a scoop. It recovers by itself.</summary>
        public void SetCameraDip(float meters)
        {
            _cameraDip = Mathf.Clamp(meters, 0f, 0.4f);
        }
    }
}
