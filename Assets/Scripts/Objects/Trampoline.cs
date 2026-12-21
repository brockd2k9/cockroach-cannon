using UnityEngine;

namespace CockroachCannon
{
    /// <summary>Bounces the cockroach upward while keeping (or boosting) its forward momentum.</summary>
    public sealed class Trampoline : ObjectInteraction
    {
        [Header("Bounce")]
        public float bounceSpeed = 19f;
        public float maxBounceSpeed = 30f;
        [Tooltip("Fraction of the incoming fall speed returned upward (if larger than bounceSpeed).")]
        public float reboundFactor = 0.9f;
        public float horizontalMultiplier = 1.08f;
        public float minForwardSpeed = 7f;
        [Tooltip("Contacts moving up faster than this are ignored.")]
        public float ignoreIfRisingFaster = 3f;

        Transform mat;
        Transform frame;
        float bounceT = 10f;

        public static Trampoline Create(Transform parent)
        {
            var go = new GameObject("Trampoline");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Trampoline>();
            t.displayName = "BOING!";
            t.bonusCoins = 1;
            t.bonusPoints = 40;
            t.countsAsBoost = true;
            t.singleUse = false;
            t.retriggerCooldown = 0.3f;

            t.frame = ObjectVisuals.Sprite(go.transform, "Frame", ProceduralArt.TrampolineFrame, Vector2.zero, ObjectVisuals.ObjectOrder).transform;
            t.mat = ObjectVisuals.Sprite(go.transform, "Mat", ProceduralArt.TrampolineMat, new Vector2(0f, 0.6f), ObjectVisuals.ObjectOrder + 1).transform;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2.5f, 0.7f);
            trigger.offset = new Vector2(0f, 0.65f);
            return t;
        }

        public override float Width => 2.7f;

        public override void ResetObject()
        {
            base.ResetObject();
            bounceT = 10f;
            mat.localScale = Vector3.one;
            mat.localPosition = new Vector3(0f, 0.6f, 0f);
        }

        protected override bool Interact(CockroachController roach, Collision2D collision)
        {
            Vector2 v = roach.Body.GetVelocity();
            if (v.y > ignoreIfRisingFaster) return false;

            float vy = Mathf.Clamp(Mathf.Max(bounceSpeed, -v.y * reboundFactor), bounceSpeed, maxBounceSpeed);
            float vx = Mathf.Max(v.x * horizontalMultiplier, minForwardSpeed);
            roach.ImpulseToVelocity(new Vector2(vx, vy));
            roach.Anim.Squash(8f);

            bounceT = 0f;
            Services.Audio?.Play(Sfx.Boing, 1f, Random.Range(0.9f, 1.15f));
            return true;
        }

        void Update()
        {
            if (bounceT > 2f) return;
            bounceT += Time.deltaTime;
            float wobble = Mathf.Exp(-5f * bounceT) * Mathf.Cos(bounceT * 32f);
            mat.localScale = new Vector3(1f + 0.08f * wobble, 1f + 1.2f * wobble, 1f);
            mat.localPosition = new Vector3(0f, 0.6f - 0.25f * wobble, 0f);
            frame.localScale = new Vector3(1f, 1f - 0.08f * wobble, 1f);
        }
    }
}
