using UnityEngine;

namespace CockroachCannon
{
    /// <summary>TNT crate: blows the cockroach up and forward with a physics impulse, then disappears.</summary>
    public sealed class TNTExplosion : ObjectInteraction
    {
        [Header("Blast")]
        public float blastSpeed = 21f;
        public Vector2 preferredDirection = new Vector2(0.6f, 1f);
        [Range(0f, 1f)] public float directionBias = 0.7f;
        [Tooltip("Downward velocity is multiplied by this before the blast is added.")]
        [Range(0f, 1f)] public float downwardDamping = 0.15f;
        public float maxResultSpeed = 48f;
        public float spinKick = 650f;
        [Tooltip("Other dynamic bodies (boxes) inside this radius are pushed too.")]
        public float nearbyRadius = 3.5f;
        public float nearbyImpulse = 10f;
        public float cameraShake = 0.6f;

        SpriteRenderer crate;
        BoxCollider2D trigger;
        static readonly Collider2D[] overlap = new Collider2D[16];

        public static TNTExplosion Create(Transform parent)
        {
            var go = new GameObject("TNT");
            go.transform.SetParent(parent, false);
            var tnt = go.AddComponent<TNTExplosion>();
            tnt.displayName = "KABOOM!";
            tnt.bonusCoins = 3;
            tnt.bonusPoints = 100;
            tnt.countsAsBoost = true;
            tnt.singleUse = true;

            tnt.crate = ObjectVisuals.Sprite(go.transform, "Crate", ProceduralArt.TntCrate, Vector2.zero, ObjectVisuals.ObjectOrder);
            tnt.trigger = go.AddComponent<BoxCollider2D>();
            tnt.trigger.isTrigger = true;
            tnt.trigger.size = new Vector2(1.3f, 1.3f);
            tnt.trigger.offset = new Vector2(0f, 0.65f);
            return tnt;
        }

        public override float Width => 1.3f;

        public override void ResetObject()
        {
            base.ResetObject();
            crate.enabled = true;
            trigger.enabled = true;
        }

        protected override bool Interact(CockroachController roach, Collision2D collision)
        {
            Rigidbody2D rb = roach.Body;
            Vector2 center = (Vector2)transform.position + Vector2.up * 0.6f;

            Vector2 v = rb.GetVelocity();
            if (v.y < 0f) v.y *= downwardDamping;

            Vector2 away = rb.position - center;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            away.Normalize();
            if (away.x < 0.1f) away.x = 0.1f; // always blast forward-ish
            Vector2 dir = Vector2.Lerp(away, preferredDirection.normalized, directionBias).normalized;

            Vector2 target = v + dir * blastSpeed;
            float cap = Mathf.Max(maxResultSpeed, v.magnitude);
            if (target.magnitude > cap) target = target.normalized * cap;

            roach.ImpulseToVelocity(target);
            roach.AddSpin((Random.value < 0.5f ? -1f : 1f) * spinKick);
            roach.Anim.OnExploded();

            PushNearbyBodies(center, rb);

            crate.enabled = false;
            trigger.enabled = false;
            Services.Fx?.Explosion(center, 1.2f);
            Services.Audio?.Play(Sfx.Explosion);
            Services.Camera?.Shake(cameraShake, 0.35f);
            return true;
        }

        void PushNearbyBodies(Vector2 center, Rigidbody2D ignore)
        {
            var filter = new ContactFilter2D();
            filter.useTriggers = false;
            int n = Physics2D.OverlapCircle(center, nearbyRadius, filter, overlap);
            for (int i = 0; i < n; i++)
            {
                Rigidbody2D other = overlap[i].attachedRigidbody;
                if (other == null || other == ignore || other.bodyType != RigidbodyType2D.Dynamic) continue;
                Vector2 d = other.position - center;
                if (d.sqrMagnitude < 0.0001f) d = Vector2.up;
                other.AddForce((d.normalized + Vector2.up * 0.5f) * nearbyImpulse * other.mass, ForceMode2D.Impulse);
                other.angularVelocity += Random.Range(-400f, 400f);
            }
        }
    }
}
