using UnityEngine;

namespace Sandglass.Sand
{
    /// <summary>
    /// Base for any sand tool: a shovel, a bucket, a scoop, a mould. It holds the sand
    /// amount, tells the player when the blade hits the ground, and drives the fill grains.
    ///
    /// To use your own model: put this component on it, add a SandToolFill and point it at a
    /// child transform scaled to the sand area, then drag the tool into PlayerScoop. If the
    /// model has an Animator, set the scoop and tip triggers and the clip length below.
    /// </summary>
    public class SandTool : MonoBehaviour
    {
        [Header("Sand it can hold")]
        [Tooltip("Volume of sand the tool holds, in cubic metres.")]
        [SerializeField] protected float capacity = 0.45f;
        [SerializeField] protected SandToolFill fill;

        [Header("Digging")]
        [Tooltip("Radius of the hole one dig makes, in metres.")]
        [SerializeField] protected float digRadius = 0.34f;
        [Tooltip("Depth of the hole one dig makes, in metres.")]
        [SerializeField] protected float digDepth = 0.26f;
        [Tooltip("Where sand leaves the tool when it tips. Falls back to this transform.")]
        [SerializeField] protected Transform tipPoint;

        [Header("Animation")]
        [SerializeField] protected Animator animator;
        [SerializeField] protected string scoopTrigger = "Scoop";
        [SerializeField] protected string tipTrigger = "Tip";
        [Tooltip("Length of one scoop clip, in seconds.")]
        [SerializeField] protected float scoopDuration = 0.85f;
        [Tooltip("Point in the scoop clip when the blade digs, 0 to 1.")]
        [Range(0f, 1f)][SerializeField] protected float digNormalizedTime = 0.45f;

        float _scoopTime = -1f;
        bool _digReady;

        /// <summary>Volume of sand the tool holds.</summary>
        public float Capacity => capacity;

        /// <summary>Volume of sand in the tool right now.</summary>
        public float Carry { get; private set; }

        /// <summary>Fill from 0 (empty) to 1 (full).</summary>
        public float Fill01 => capacity > 0f ? Mathf.Clamp01(Carry / capacity) : 0f;

        /// <summary>True when the tool can take no more sand.</summary>
        public bool IsFull => Carry >= capacity - 0.0001f;

        public float DigRadius => digRadius;
        public float DigDepth => digDepth;

        /// <summary>World point where sand leaves the tool.</summary>
        public Vector3 TipPoint => tipPoint != null ? tipPoint.position : transform.position;

        /// <summary>True while the scoop animation plays.</summary>
        public virtual bool IsScooping => _scoopTime >= 0f;

        protected virtual void Update()
        {
            if (_scoopTime >= 0f)
            {
                _scoopTime += Time.deltaTime;
                var u = _scoopTime / Mathf.Max(0.05f, scoopDuration);

                if (!_digReady && u >= digNormalizedTime) _digReady = true;
                if (u >= 1f) _scoopTime = -1f;
            }

            if (fill != null) fill.SetFill(Fill01);
        }

        /// <summary>Starts one scoop. Returns false while a scoop is already running.</summary>
        public virtual bool TryPlayScoop()
        {
            if (IsScooping) return false;

            _scoopTime = 0f;
            _digReady = false;

            if (animator != null && !string.IsNullOrEmpty(scoopTrigger))
                animator.SetTrigger(scoopTrigger);

            return true;
        }

        /// <summary>True once, on the frame the blade hits the sand.</summary>
        public virtual bool ConsumeDig()
        {
            if (!_digReady) return false;
            _digReady = false;
            return true;
        }

        /// <summary>Plays the tip animation. The caller empties the tool.</summary>
        public virtual void PlayTip()
        {
            if (animator != null && !string.IsNullOrEmpty(tipTrigger))
                animator.SetTrigger(tipTrigger);
        }

        /// <summary>Adds sand and returns how much fit. Extra sand is dropped.</summary>
        public float AddSand(float volume)
        {
            var taken = Mathf.Clamp(volume, 0f, Mathf.Max(0f, capacity - Carry));
            Carry += taken;
            return taken;
        }

        /// <summary>Removes up to volume of sand and returns how much came out.</summary>
        public float TakeSand(float volume)
        {
            var taken = Mathf.Clamp(volume, 0f, Carry);
            Carry -= taken;
            return taken;
        }

        /// <summary>Empties the tool and returns what was in it.</summary>
        public float TakeAll()
        {
            var all = Carry;
            Carry = 0f;
            return all;
        }

        /// <summary>Sets the sand amount directly. Used by tests and save loading.</summary>
        public void SetCarry(float volume)
        {
            Carry = Mathf.Clamp(volume, 0f, capacity);
        }

        /// <summary>Changes the hold and the bite at once. Used by tool tiers.</summary>
        public void ApplyStats(float newCapacity, float newRadius, float newDepth)
        {
            capacity = Mathf.Max(0.01f, newCapacity);
            digRadius = Mathf.Max(0.05f, newRadius);
            digDepth = Mathf.Max(0.02f, newDepth);
            Carry = Mathf.Clamp(Carry, 0f, capacity);
        }
    }
}
