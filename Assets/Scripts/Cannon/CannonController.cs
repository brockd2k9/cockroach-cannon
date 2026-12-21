using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Aimable cannon. Angle and power are set by the UI sliders (or keyboard in the editor);
    /// <see cref="LaunchVelocity"/> is fed straight into the cockroach's Rigidbody2D.
    /// </summary>
    public sealed class CannonController : MonoBehaviour
    {
        public const int BarrelSortingOrder = 30;

        [Tooltip("Distance from the barrel pivot to the muzzle, in meters.")]
        public float muzzleDistance = 2.35f;
        [Tooltip("Where the loaded cockroach sits along the barrel (head pokes out of the muzzle).")]
        public float loadDistance = 1.55f;
        public float recoilDistance = 0.45f;

        public float Angle { get; private set; }
        public float Power { get; private set; }
        public bool ControlsEnabled { get; set; } = true;

        public Vector2 Direction
        {
            get
            {
                float a = Angle * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
        }

        public Vector2 PivotPosition => barrelPivot.position;
        public Vector2 MuzzlePosition => (Vector2)barrelPivot.position + Direction * muzzleDistance;
        public float LaunchSpeed => cfg.maxLaunchSpeed * Power;
        public Vector2 LaunchVelocity => Direction * LaunchSpeed;

        public CockroachController LoadedRoach { get; set; }

        GameConfig cfg;
        Transform barrelPivot;
        Transform barrelVisual;
        Transform aimMarker;
        Transform aimArc;
        TextMesh angleLabel;
        SpriteRenderer[] previewDots;
        float recoil;
        float pulse;
        string lastAngleText;

        public void Init(GameConfig config)
        {
            cfg = config;
            Build();
            ResetToDefaults();
        }

        public void ResetToDefaults()
        {
            SetAngle(cfg.defaultAngle);
            SetPower(cfg.defaultPower);
        }

        public void SetAngle(float degrees)
        {
            Angle = Mathf.Clamp(degrees, cfg.minAngle, cfg.maxAngle);
            UpdateAimVisuals();
        }

        /// <summary>Power as a 0..1 fraction, clamped to [minPower, maxPower].</summary>
        public void SetPower(float fraction)
        {
            Power = Mathf.Clamp(fraction, cfg.minPower, cfg.maxPower);
            UpdateAimVisuals();
        }

        public int PowerPercent => Mathf.RoundToInt(Power * 100f);

        public void SetAimingVisible(bool visible)
        {
            aimArc.gameObject.SetActive(visible);
            angleLabel.gameObject.SetActive(visible);
            bool dots = visible && cfg.showTrajectoryPreview;
            for (int i = 0; i < previewDots.Length; i++) previewDots[i].gameObject.SetActive(dots);
        }

        /// <summary>Visual-only kick-back; the physics launch is done by the GameManager.</summary>
        public void PlayFireAnimation()
        {
            recoil = 1f;
            pulse = 0f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 3.5f);
            float r = recoil * recoil;
            barrelVisual.localPosition = new Vector3(-recoilDistance * r, 0f, 0f);
            barrelVisual.localScale = new Vector3(1f - 0.12f * r, 1f + 0.18f * r, 1f);

            if (LoadedRoach != null && !LoadedRoach.IsLaunched)
            {
                // tiny breathing wobble while waiting in the barrel
                pulse += dt;
                float wobble = Mathf.Sin(pulse * 6f) * 0.03f;
                LoadedRoach.PlaceInCannon((Vector2)barrelPivot.position + Direction * (loadDistance + wobble), Angle);
            }
        }

        void UpdateAimVisuals()
        {
            if (barrelPivot == null) return;
            barrelPivot.localRotation = Quaternion.Euler(0f, 0f, Angle);

            float a = Angle * Mathf.Deg2Rad;
            const float arcRadius = 2.36f;
            aimMarker.localPosition = new Vector3(Mathf.Cos(a) * arcRadius, Mathf.Sin(a) * arcRadius, 0f);

            string text = Mathf.RoundToInt(Angle) + "°";
            if (text != lastAngleText)
            {
                angleLabel.text = text;
                lastAngleText = text;
            }
            angleLabel.transform.localPosition = new Vector3(Mathf.Cos(a) * 2.85f, Mathf.Sin(a) * 2.85f, 0f);

            // short ballistic guide (no drag): p = p0 + v t + 1/2 g t^2
            Vector2 p0 = MuzzlePosition;
            Vector2 v = LaunchVelocity;
            float g = cfg.gravity;
            int n = previewDots.Length;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 1) * (cfg.previewSeconds / n);
                Vector2 p = p0 + v * t + new Vector2(0f, 0.5f * g * t * t);
                previewDots[i].transform.position = p;
                float s = Mathf.Lerp(0.9f, 0.45f, i / (float)n);
                previewDots[i].transform.localScale = new Vector3(s, s, 1f);
                Color c = Color.white;
                c.a = Mathf.Lerp(1f, 0.25f, i / (float)n);
                previewDots[i].color = c;
            }
        }

        void Build()
        {
            // wheel + carriage
            var carriage = MakeSprite(transform, "Carriage", ProceduralArt.CannonCarriage, new Vector2(0f, 0.25f), BarrelSortingOrder - 1);
            carriage.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            MakeSprite(transform, "Wheel", ProceduralArt.CannonWheel, new Vector2(-0.25f, 0.6f), BarrelSortingOrder + 1);

            barrelPivot = new GameObject("BarrelPivot").transform;
            barrelPivot.SetParent(transform, false);
            barrelPivot.localPosition = new Vector3(0f, 1.15f, 0f);
            var barrel = MakeSprite(barrelPivot, "Barrel", ProceduralArt.CannonBarrel, Vector2.zero, BarrelSortingOrder);
            barrelVisual = barrel.transform;

            aimArc = MakeSprite(barrelPivot.parent, "AimArc", ProceduralArt.AimArc, new Vector2(0f, 1.15f), BarrelSortingOrder - 5).transform;
            aimMarker = MakeSprite(aimArc, "AimMarker", ProceduralArt.AimMarker, Vector2.zero, BarrelSortingOrder - 4).transform;

            angleLabel = WorldText.Create(aimArc, "AngleLabel", 0.5f, Palette.White, BarrelSortingOrder - 3);

            previewDots = new SpriteRenderer[9];
            for (int i = 0; i < previewDots.Length; i++)
                previewDots[i] = MakeSprite(null, "AimDot" + i, ProceduralArt.Dot, Vector2.zero, BarrelSortingOrder + 5);
            var dotsRoot = new GameObject("AimGuide").transform;
            dotsRoot.SetParent(transform, false);
            for (int i = 0; i < previewDots.Length; i++) previewDots[i].transform.SetParent(dotsRoot, true);
        }

        static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, Vector2 localPos, int order)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
