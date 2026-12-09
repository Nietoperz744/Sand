using UnityEngine;

namespace Sandglass.Player
{
    /// <summary>
    /// The first person hand and shovel. Idle sways with walking, and the scoop is a short
    /// keyframed animation: raise, shove into the sand, hold, lift with sand, settle back.
    /// The dig moment is reported once per scoop so the sand script removes sand on impact.
    /// </summary>
    public class PlayerHands : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField] Transform rightHand;
        [SerializeField] Transform leftHand;

        [Header("Scoop")]
        [SerializeField] float scoopDuration = 0.85f;
        [Tooltip("Point in the scoop when the blade digs into the sand, 0 to 1.")]
        [SerializeField] float digPoint = 0.46f;

        [Header("Feel")]
        [SerializeField] float swayAmount = 0.011f;
        [SerializeField] float swaySpeed = 1.5f;
        [Tooltip("How far the hands lag behind walking, in metres per metre per second.")]
        [SerializeField] float walkLag = 0.004f;

        // Pose keys, as offsets from the resting hand pose. Times are part of the scoop.
        static readonly float[] KeyTimes = { 0f, 0.18f, 0.40f, 0.55f, 0.76f, 1f };

        static readonly Vector3[] KeyPositions =
        {
            Vector3.zero,
            new Vector3(-0.012f, 0.055f, -0.045f),
            new Vector3(-0.022f, -0.035f, 0.085f),
            new Vector3(-0.022f, -0.045f, 0.09f),
            new Vector3(-0.010f, 0.028f, 0.010f),
            Vector3.zero
        };

        static readonly Vector3[] KeyRotations =
        {
            Vector3.zero,
            new Vector3(-22f, -4f, 7f),
            new Vector3(15f, 1f, -3f),
            new Vector3(20f, 1f, -3f),
            new Vector3(-12f, 0f, 2f),
            Vector3.zero
        };

        Vector3 _rightRestPosition;
        Quaternion _rightRestRotation;
        Vector3 _leftRestPosition;
        Quaternion _leftRestRotation;

        float _scoopTime = -1f;
        float _tipTime = -1f;
        bool _digReady;
        float _sway;
        Vector3 _lag;
        Vector3 _lastWorldPosition;

        /// <summary>True while the scoop animation plays.</summary>
        public bool IsScooping => _scoopTime >= 0f;

        void Awake()
        {
            _lastWorldPosition = transform.position;
            CaptureRestPose();
        }

        /// <summary>Remembers where the hands sit in the scene, so poses are offsets from it.</summary>
        public void CaptureRestPose()
        {
            if (rightHand != null)
            {
                _rightRestPosition = rightHand.localPosition;
                _rightRestRotation = rightHand.localRotation;
            }

            if (leftHand != null)
            {
                _leftRestPosition = leftHand.localPosition;
                _leftRestRotation = leftHand.localRotation;
            }
        }

        /// <summary>Starts the scoop animation. Returns false when one is already playing.</summary>
        public bool PlayScoop()
        {
            if (IsScooping) return false;

            _scoopTime = 0f;
            _digReady = false;
            return true;
        }

        /// <summary>Tilts the blade to pour the sand out.</summary>
        public void PlayTip()
        {
            _tipTime = 0f;
        }

        /// <summary>True once, on the frame the blade hits the sand.</summary>
        public bool ConsumeDig()
        {
            if (!_digReady) return false;
            _digReady = false;
            return true;
        }

        void Update()
        {
            var dt = Time.deltaTime;
            UpdateLag(dt);

            var posePosition = _rightRestPosition;
            var poseRotation = _rightRestRotation;
            var leftOffset = Vector3.zero;

            if (_scoopTime >= 0f)
            {
                _scoopTime += dt;
                var u = Mathf.Clamp01(_scoopTime / Mathf.Max(0.05f, scoopDuration));

                posePosition += Evaluate(u, KeyPositions);
                poseRotation *= Quaternion.Euler(Evaluate(u, KeyRotations));

                if (!_digReady && u >= digPoint) _digReady = true;
                if (_scoopTime >= scoopDuration) _scoopTime = -1f;

                leftOffset = new Vector3(0f, -0.02f * Mathf.Sin(u * Mathf.PI), 0.02f * Mathf.Sin(u * Mathf.PI));
            }

            if (_tipTime >= 0f)
            {
                _tipTime += dt;
                var u = Mathf.Clamp01(_tipTime / 0.6f);
                var tilt = Mathf.Sin(u * Mathf.PI);
                posePosition += new Vector3(-0.05f * tilt, 0.02f * tilt, -0.03f * tilt);
                poseRotation *= Quaternion.Euler(0f, 0f, -46f * tilt);
                if (_tipTime >= 0.6f) _tipTime = -1f;
            }

            var sway = Sway();
            if (rightHand != null)
            {
                rightHand.localPosition = posePosition + sway + _lag;
                rightHand.localRotation = poseRotation;
            }

            if (leftHand != null)
            {
                leftHand.localPosition = _leftRestPosition + leftOffset + sway * 1.35f + _lag * 1.2f;
                leftHand.localRotation = _leftRestRotation;
            }
        }

        Vector3 Sway()
        {
            _sway += Time.deltaTime * swaySpeed;
            return new Vector3(Mathf.Sin(_sway) * swayAmount, Mathf.Cos(_sway * 1.31f) * swayAmount * 0.7f, 0f);
        }

        /// <summary>Hands trail behind the body when the player walks or strafes.</summary>
        void UpdateLag(float dt)
        {
            var position = transform.position;
            var velocity = (position - _lastWorldPosition) / Mathf.Max(0.0001f, dt);
            _lastWorldPosition = position;

            var target = Vector3.ClampMagnitude(-velocity * walkLag, 0.03f);
            target.z = 0f;
            _lag = Vector3.Lerp(_lag, target, 1f - Mathf.Exp(-8f * dt));
        }

        static Vector3 Evaluate(float u, Vector3[] keys)
        {
            for (var i = 0; i < KeyTimes.Length - 1; i++)
            {
                if (u > KeyTimes[i + 1]) continue;

                var span = Mathf.Max(0.0001f, KeyTimes[i + 1] - KeyTimes[i]);
                var t = Mathf.Clamp01((u - KeyTimes[i]) / span);
                t = t * t * (3f - 2f * t);
                return Vector3.Lerp(keys[i], keys[i + 1], t);
            }

            return keys[keys.Length - 1];
        }

        /// <summary>Editor and test helper: jumps the scoop animation to a point.</summary>
        public void PreviewScoop(float u)
        {
            CaptureRestPose();
            var position = _rightRestPosition + Evaluate(u, KeyPositions);
            var rotation = _rightRestRotation * Quaternion.Euler(Evaluate(u, KeyRotations));

            if (rightHand != null)
            {
                rightHand.localPosition = position;
                rightHand.localRotation = rotation;
            }
        }
    }
}
