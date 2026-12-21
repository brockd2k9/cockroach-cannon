using System;
using UnityEngine;

namespace CockroachCannon
{
    public enum ObjectKind
    {
        Tnt,
        Trampoline,
        Spikes,
        BoxingGlove,
        IndustrialFan,
        WoodBox,
        BrickWall
    }

    /// <summary>
    /// Base class for everything the cockroach can hit. Subclasses only implement <see cref="Interact"/>;
    /// detection (trigger or collision), cooldowns, single-use logic and stat reporting live here, so a new
    /// object type is one small script plus a factory entry.
    /// </summary>
    public abstract class ObjectInteraction : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] protected string displayName = "Object";
        [SerializeField] protected int bonusCoins = 0;
        [SerializeField] protected int bonusPoints = 0;
        [Tooltip("Counts toward the 'boosts triggered' stat.")]
        [SerializeField] protected bool countsAsBoost = false;
        [Tooltip("If true the object only reacts once per run.")]
        [SerializeField] protected bool singleUse = true;
        [SerializeField] protected float retriggerCooldown = 0.35f;

        /// <summary>(object, cockroach, first time this object was triggered this run)</summary>
        public static event Action<ObjectInteraction, CockroachController, bool> AnyInteraction;

        public ObjectKind Kind { get; set; }
        public string DisplayName => displayName;
        public int BonusCoins => bonusCoins;
        public int BonusPoints => bonusPoints;
        public bool CountsAsBoost => countsAsBoost;
        public bool HasTriggered { get; private set; }
        public int TriggerCount { get; private set; }

        float lastTriggerTime = -999f;

        protected virtual void OnTriggerEnter2D(Collider2D other) => TryInteract(other.attachedRigidbody, null);

        protected virtual void OnCollisionEnter2D(Collision2D collision) => TryInteract(collision.rigidbody, collision);

        protected static bool TryGetRoach(Rigidbody2D rb, out CockroachController roach)
        {
            roach = null;
            if (rb == null) return false;
            if (!rb.TryGetComponent(out roach)) return false;
            return roach.IsAlive && roach.IsLaunched;
        }

        protected void TryInteract(Rigidbody2D rb, Collision2D collision)
        {
            if (!TryGetRoach(rb, out CockroachController roach)) return;
            if (singleUse && HasTriggered) return;
            if (Time.time - lastTriggerTime < retriggerCooldown) return;
            if (!Interact(roach, collision)) return;

            lastTriggerTime = Time.time;
            bool first = !HasTriggered;
            HasTriggered = true;
            TriggerCount++;
            AnyInteraction?.Invoke(this, roach, first);
        }

        /// <summary>Apply the effect. Return false to ignore this contact (e.g. moving away).</summary>
        protected abstract bool Interact(CockroachController roach, Collision2D collision);

        /// <summary>Restore the freshly-spawned state. Called by the factory every time it is (re)used.</summary>
        public virtual void ResetObject()
        {
            HasTriggered = false;
            TriggerCount = 0;
            lastTriggerTime = -999f;
        }

        /// <summary>Approximate horizontal footprint (meters) used by the world generator for spacing.</summary>
        public virtual float Width => 1.5f;
    }
}
