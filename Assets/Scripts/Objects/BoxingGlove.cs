using UnityEngine;

namespace CockroachCannon
{
    /// <summary>Spring-loaded boxing glove on a post: punches the cockroach forward and up.</summary>
    public sealed class BoxingGlove : ObjectInteraction
    {
        [Header("Punch")]
        public float punchSpeed = 25f;
        [Tooltip("Launch direction in degrees above horizontal (glove faces +X).")]
        public float punchAngle = 28f;
        [Range(0f, 1f)] public float velocityCarryOver = 0.25f;
        public float maxExtension = 1.4f;
        public float cameraShake = 0.3f;

        Transform glove;
        Transform spring;
        float punchT = 10f;
        static readonly Vector2 GloveRest = new Vector2(0.28f, 1.5f);

        public static BoxingGlove Create(Transform parent)
        {
            var go = new GameObject("BoxingGlove");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<BoxingGlove>();
            b.displayName = "POW!";
            b.bonusCoins = 2;
            b.bonusPoints = 75;
            b.countsAsBoost = true;
            b.singleUse = true;

            ObjectVisuals.Sprite(go.transform, "Post", ProceduralArt.GlovePost, Vector2.zero, ObjectVisuals.ObjectOrder);
            b.spring = ObjectVisuals.Sprite(go.transform, "Spring", ProceduralArt.Spring, new Vector2(0.2f, 1.5f), ObjectVisuals.ObjectOrder - 1).transform;
            b.glove = ObjectVisuals.Sprite(go.transform, "Glove", ProceduralArt.Glove, GloveRest, ObjectVisuals.ObjectOrder + 1).transform;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(3f, 2.8f);
            trigger.offset = new Vector2(1f, 1.4f);
            return b;
        }

        public override float Width => 3f;

        public override void ResetObject()
        {
            base.ResetObject();
            punchT = 10f;
            ApplyExtension(0f);
        }

        protected override bool Interact(CockroachController roach, Collision2D collision)
        {
            float a = punchAngle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 v = roach.Body.GetVelocity();
            Vector2 target = dir * punchSpeed + v * velocityCarryOver;
            if (target.x < dir.x * punchSpeed) target.x = dir.x * punchSpeed;
            roach.ImpulseToVelocity(target);
            roach.AddSpin(-450f);
            roach.Anim.Squash(6f);

            punchT = 0f;
            Services.Audio?.Play(Sfx.Punch);
            Services.Fx?.Spawn(ProceduralArt.Burst, roach.Body.position, Vector2.zero, 0.2f, 0.2f, 0.9f, 0f, 0f, null, EffectsManager.FxOrder + 2, 0.1f);
            Services.Camera?.Shake(cameraShake, 0.2f);
            return true;
        }

        void Update()
        {
            if (punchT > 1f) return;
            punchT += Time.deltaTime;
            float t = punchT;
            float ext;
            if (t < 0.06f) ext = t / 0.06f;
            else if (t < 0.25f) ext = 1f;
            else if (t < 0.7f) ext = 1f - (t - 0.25f) / 0.45f;
            else ext = 0f;
            ApplyExtension(ext);
        }

        void ApplyExtension(float ext)
        {
            float len = 0.12f + ext * maxExtension;
            spring.localScale = new Vector3(len, 1f, 1f);
            glove.localPosition = new Vector3(GloveRest.x + ext * maxExtension, GloveRest.y, 0f);
            float punchScale = 1f + 0.15f * ext;
            glove.localScale = new Vector3(punchScale, punchScale, 1f);
        }
    }
}
