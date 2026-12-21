using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Side-scrolling follow camera.
    /// - Horizontal: smooth, with look-ahead; it only backtracks a few meters (never back to the cannon).
    /// - Vertical: keeps the ground near the bottom edge and only rises when the cockroach climbs.
    /// - Zooms out slightly at high speed; orthographic size adapts to portrait/landscape aspect.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [Header("Framing")]
        public float baseHalfHeight = 7.5f;
        [Tooltip("Minimum half-width (meters) visible in portrait.")]
        public float minHalfWidth = 10f;
        [Tooltip("How far below the camera's bottom edge the ground line sits above.")]
        public float groundMargin = 2.4f;
        public float startLeftPadding = 3.5f;

        [Header("Follow")]
        public float smoothTimeX = 0.12f;
        public float smoothTimeY = 0.25f;
        public float lookAheadFactor = 0.18f;
        public float maxLookAhead = 6f;
        [Tooltip("How far the camera may drift back toward the cannon after a rebound.")]
        public float maxBacktrack = 5f;
        [Range(0f, 1f)] public float targetHeightInView = 0.6f;

        [Header("Zoom")]
        public float zoomPerSpeed = 0.06f;
        public float maxExtraZoom = 4f;
        public float zoomSmoothTime = 0.6f;

        public Camera Cam { get; private set; }
        public Transform Target { get; private set; }

        Rigidbody2D targetBody;
        float velX, velY, zoomVel, extraZoom, maxCamX, startX;
        float shakeAmp, shakeTime, shakeDuration;
        Vector2 basePos;

        void Awake()
        {
            Cam = GetComponent<Camera>();
            Cam.orthographic = true;
        }

        float BaseSize()
        {
            float aspect = Mathf.Max(0.1f, Cam.aspect);
            return Mathf.Max(baseHalfHeight, minHalfWidth / aspect);
        }

        float CenterYForSize(float size) => WorldGenerator.GroundY - groundMargin + size;

        public void ResetToStart(Vector2 cannonPosition)
        {
            Target = null;
            targetBody = null;
            extraZoom = 0f;
            velX = velY = zoomVel = 0f;
            shakeAmp = 0f;
            float size = BaseSize();
            Cam.orthographicSize = size;
            float halfW = size * Cam.aspect;
            startX = cannonPosition.x - startLeftPadding + halfW;
            maxCamX = startX;
            basePos = new Vector2(startX, CenterYForSize(size));
            ApplyPosition(Vector2.zero);
        }

        public void SetTarget(Transform t, Rigidbody2D rb)
        {
            Target = t;
            targetBody = rb;
        }

        public void ClearTarget()
        {
            Target = null;
            targetBody = null;
        }

        public void Shake(float amplitude, float duration)
        {
            if (amplitude < shakeAmp * (shakeDuration > 0 ? shakeTime / shakeDuration : 0f)) return;
            shakeAmp = amplitude;
            shakeDuration = shakeTime = Mathf.Max(0.01f, duration);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused: freeze

            Vector2 vel = targetBody != null && targetBody.simulated ? targetBody.GetVelocity() : Vector2.zero;
            float targetZoom = Target != null ? Mathf.Clamp(vel.magnitude * zoomPerSpeed, 0f, maxExtraZoom) : 0f;
            extraZoom = Mathf.SmoothDamp(extraZoom, targetZoom, ref zoomVel, zoomSmoothTime);
            float size = BaseSize() + extraZoom;
            Cam.orthographicSize = size;
            float halfW = size * Cam.aspect;

            if (Target != null)
            {
                Vector2 p = Target.position;
                float lookAhead = Mathf.Clamp(vel.x * lookAheadFactor, 0f, maxLookAhead);
                float desiredX = p.x + lookAhead;
                desiredX = Mathf.Max(desiredX, maxCamX - maxBacktrack, startX);

                float floorY = CenterYForSize(size);
                float desiredY = Mathf.Max(floorY, p.y - size * (2f * targetHeightInView - 1f));

                basePos.x = Mathf.SmoothDamp(basePos.x, desiredX, ref velX, smoothTimeX);
                basePos.y = Mathf.SmoothDamp(basePos.y, desiredY, ref velY, smoothTimeY);

                // hard limits so the cockroach can never leave the screen while flying forward
                basePos.x = Mathf.Clamp(basePos.x, p.x - halfW * 0.25f, p.x + halfW * 0.8f);
                basePos.x = Mathf.Max(basePos.x, startX);
                basePos.y = Mathf.Max(floorY, Mathf.Max(basePos.y, p.y - size * 0.8f));
                maxCamX = Mathf.Max(maxCamX, basePos.x);
            }
            else
            {
                basePos.y = Mathf.SmoothDamp(basePos.y, CenterYForSize(size), ref velY, smoothTimeY);
            }

            Vector2 shake = Vector2.zero;
            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                float k = Mathf.Clamp01(shakeTime / shakeDuration);
                shake = Random.insideUnitCircle * shakeAmp * k * k;
            }
            ApplyPosition(shake);
        }

        void ApplyPosition(Vector2 offset)
        {
            transform.position = new Vector3(basePos.x + offset.x, basePos.y + offset.y, -10f);
        }
    }
}
