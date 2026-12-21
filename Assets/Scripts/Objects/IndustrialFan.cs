using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Floor fan with a rectangular airflow volume. While the cockroach is inside the volume a continuous
    /// force along the flow direction is applied every physics step (weaker toward the end of the stream).
    /// The root is rotated so that its local +Y is the airflow direction.
    /// </summary>
    public sealed class IndustrialFan : ObjectInteraction
    {
        [Header("Airflow")]
        [Tooltip("Force (N per kg) at the fan face.")]
        public float force = 48f;
        [Range(0f, 1f)] public float endStrength = 0.35f;
        public float flowLength = 9f;
        public float flowWidth = 2.6f;
        [Tooltip("Airflow direction in degrees above horizontal (90 = straight up).")]
        public float flowAngle = 72f;
        public const float FaceHeight = 1.2f;

        BoxCollider2D zone;
        Transform stand;
        Transform blades;
        SpriteRenderer[] streaks;
        float[] streakPhase;
        float[] streakX;
        public bool RoachInside { get; private set; }
        int insideFrames;

        public static IndustrialFan Create(Transform parent)
        {
            var go = new GameObject("IndustrialFan");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<IndustrialFan>();
            f.displayName = "WHOOSH!";
            f.bonusCoins = 1;
            f.bonusPoints = 50;
            f.countsAsBoost = true;
            f.singleUse = true;

            f.stand = new GameObject("Stand").transform;
            f.stand.SetParent(go.transform, false);
            ObjectVisuals.Sprite(f.stand, "Body", ProceduralArt.FanStand, new Vector2(0f, -FaceHeight), ObjectVisuals.ObjectOrder);
            f.blades = ObjectVisuals.Sprite(f.stand, "Blades", ProceduralArt.FanBlades, Vector2.zero, ObjectVisuals.ObjectOrder + 1).transform;
            ObjectVisuals.Sprite(f.stand, "Grill", ProceduralArt.FanGrill, Vector2.zero, ObjectVisuals.ObjectOrder + 2);

            f.streaks = new SpriteRenderer[7];
            f.streakPhase = new float[f.streaks.Length];
            f.streakX = new float[f.streaks.Length];
            for (int i = 0; i < f.streaks.Length; i++)
            {
                f.streaks[i] = ObjectVisuals.Sprite(go.transform, "Wind" + i, ProceduralArt.WindStreak, Vector2.zero, ObjectVisuals.ObjectOrder + 3);
                f.streakPhase[i] = i / (float)f.streaks.Length;
                f.streakX[i] = Random.Range(-0.4f, 0.4f);
            }

            f.zone = go.AddComponent<BoxCollider2D>();
            f.zone.isTrigger = true;
            f.ApplyGeometry();
            return f;
        }

        public override float Width => 2.6f;

        /// <summary>Re-applies flow angle/size (call after changing them at runtime).</summary>
        public void ApplyGeometry()
        {
            transform.rotation = Quaternion.Euler(0f, 0f, flowAngle - 90f);
            stand.localRotation = Quaternion.Inverse(transform.rotation); // keep the fan body upright
            zone.size = new Vector2(flowWidth, flowLength);
            zone.offset = new Vector2(0f, flowLength * 0.5f + 0.4f);
        }

        /// <param name="groundPosition">Point on the ground under the fan.</param>
        public void PlaceOnGround(Vector2 groundPosition)
        {
            transform.position = groundPosition + Vector2.up * FaceHeight;
            ApplyGeometry();
        }

        public Vector2 FlowDirection => transform.up;

        public override void ResetObject()
        {
            base.ResetObject();
            RoachInside = false;
            insideFrames = 0;
        }

        protected override bool Interact(CockroachController roach, Collision2D collision)
        {
            Services.Audio?.Play(Sfx.Whoosh);
            Services.Fx?.WindPuff(roach.Body.position, FlowDirection);
            return true;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!TryGetRoach(other.attachedRigidbody, out CockroachController roach)) return;
            Vector2 local = transform.InverseTransformPoint(roach.Body.position);
            float k = Mathf.Clamp01(local.y / flowLength);
            float strength = force * Mathf.Lerp(1f, endStrength, k);
            roach.AddContinuousForce(FlowDirection * (strength * roach.Body.mass));
            RoachInside = true;
            insideFrames = 2;
        }

        void FixedUpdate()
        {
            if (insideFrames > 0 && --insideFrames == 0) RoachInside = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            blades.Rotate(0f, 0f, -900f * dt);
            for (int i = 0; i < streaks.Length; i++)
            {
                streakPhase[i] += dt * 1.1f;
                if (streakPhase[i] >= 1f)
                {
                    streakPhase[i] -= 1f;
                    streakX[i] = Random.Range(-0.4f, 0.4f);
                }
                float p = streakPhase[i];
                streaks[i].transform.localPosition = new Vector3(streakX[i] * flowWidth, 0.6f + p * flowLength * 0.85f, 0f);
                Color c = Color.white;
                c.a = Mathf.Sin(p * Mathf.PI) * 0.8f;
                streaks[i].color = c;
            }
        }
    }
}
