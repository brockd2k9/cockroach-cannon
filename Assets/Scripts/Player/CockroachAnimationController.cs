using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Code-driven animation for the cockroach rig (no Animator needed): leg flailing, antenna springs,
    /// eyes that track the flight direction, squash &amp; stretch, and per-state facial expressions.
    /// Rotation of the whole body comes from the Rigidbody2D, never from this script.
    /// </summary>
    public sealed class CockroachAnimationController : MonoBehaviour
    {
        public enum State
        {
            IdleInCannon,
            Flying,
            Spinning,
            Bouncing,
            Exploded,
            HitGround,
            Smashed,
            Dead
        }

        [System.Serializable]
        public sealed class Rig
        {
            public Transform visualRoot;
            public SpriteRenderer body;
            public SpriteRenderer head;
            public SpriteRenderer[] eyes = new SpriteRenderer[2];
            public Transform[] pupils = new Transform[2];
            public SpriteRenderer mouth;
            public Transform[] thighs = new Transform[6];
            public Transform[] shins = new Transform[6];
            public float[] thighRest = new float[6];
            public float[] shinRest = new float[6];
            public Transform[] antennaBase = new Transform[2];
            public Transform[] antennaTip = new Transform[2];
            public float[] antennaRest = new float[2];
            public SpriteRenderer[] allRenderers;
        }

        [Header("Tuning")]
        public float spinThreshold = 420f;
        public float hardImpactSpeed = 11f;
        public float bounceImpactSpeed = 3f;

        public State Current { get; private set; } = State.IdleInCannon;
        public float StateTime => stateTimer;

        Rig rig;
        Rigidbody2D rb;
        Color[] baseColors;
        Vector2[] pupilRest;
        float stateTimer;
        float time;
        float squash;          // >0 = flattened, <0 = stretched
        float squashVelocity;
        float charAmount;      // 0..1 soot after an explosion
        float blinkTimer = 2f;
        float blink;           // 0 open .. 1 closed
        float[] antennaAngle = new float[2];
        float[] antennaVel = new float[2];
        float lastAngularVelocity;
        float eyeScale = 1f;
        bool squashedFlat;

        public void Setup(Rig r, Rigidbody2D body)
        {
            rig = r;
            rb = body;
            baseColors = new Color[rig.allRenderers.Length];
            for (int i = 0; i < baseColors.Length; i++) baseColors[i] = rig.allRenderers[i].color;
            pupilRest = new Vector2[rig.pupils.Length];
            for (int i = 0; i < pupilRest.Length; i++) pupilRest[i] = rig.pupils[i].localPosition;
        }

        public void ResetVisuals()
        {
            squash = squashVelocity = 0f;
            charAmount = 0f;
            squashedFlat = false;
            rig.visualRoot.localScale = Vector3.one;
            rig.visualRoot.localPosition = Vector3.zero;
            for (int i = 0; i < 2; i++) { antennaAngle[i] = 0f; antennaVel[i] = 0f; }
            ApplyTint();
        }

        public void SetState(State s)
        {
            Current = s;
            stateTimer = 0f;
            ApplyExpression();
            if (s == State.Smashed)
            {
                squashedFlat = true;
                squash = 0.55f;
                squashVelocity = 0f;
            }
        }

        public void OnImpact(float speed, bool ground)
        {
            if (Current == State.Smashed || Current == State.Dead || Current == State.IdleInCannon) return;
            if (speed > hardImpactSpeed && ground) SetState(State.HitGround);
            else if (speed > bounceImpactSpeed) SetState(State.Bouncing);
            squashVelocity += Mathf.Clamp(speed * 0.35f, 0f, 9f);
        }

        public void OnExploded()
        {
            SetState(State.Exploded);
            charAmount = 1f;
            squashVelocity -= 6f;
        }

        /// <summary>Generic "boing" squash used by trampolines/gloves.</summary>
        public void Squash(float strength)
        {
            squashVelocity += strength;
            if (Current != State.Exploded && Current != State.Smashed && Current != State.Dead)
                SetState(State.Bouncing);
        }

        void ApplyExpression()
        {
            if (rig == null) return;
            Sprite eye = ProceduralArt.RoachEye;
            Sprite mouth = ProceduralArt.MouthGrimace;
            bool pupilsVisible = true;
            eyeScale = 1f;
            switch (Current)
            {
                case State.IdleInCannon: mouth = ProceduralArt.MouthGrimace; break;
                case State.Flying: mouth = ProceduralArt.MouthO; eyeScale = 1.12f; break;
                case State.Spinning: mouth = ProceduralArt.MouthTongue; break;
                case State.Bouncing: mouth = ProceduralArt.MouthO; eyeScale = 1.2f; break;
                case State.Exploded: mouth = ProceduralArt.MouthO; eyeScale = 1.3f; break;
                case State.HitGround: mouth = ProceduralArt.MouthGrimace; eyeScale = 0.75f; break;
                case State.Smashed:
                case State.Dead:
                    eye = ProceduralArt.RoachEyeX; mouth = ProceduralArt.MouthTongue; pupilsVisible = false; break;
            }
            for (int i = 0; i < rig.eyes.Length; i++)
            {
                rig.eyes[i].sprite = eye;
                rig.pupils[i].gameObject.SetActive(pupilsVisible);
            }
            rig.mouth.sprite = mouth;
        }

        void Update()
        {
            if (rig == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused
            time += dt;
            stateTimer += dt;

            float angVel = rb.simulated ? rb.angularVelocity : 0f;
            Vector2 vel = rb.simulated ? rb.GetVelocity() : Vector2.zero;
            ResolveTransientStates(angVel);
            AnimateLegs();
            AnimateAntennae(angVel, dt);
            AnimateEyes(vel, angVel, dt);
            AnimateSquash(vel, dt);

            if (charAmount > 0f)
            {
                charAmount = Mathf.Max(0f, charAmount - dt * 0.45f);
                ApplyTint();
            }
            lastAngularVelocity = angVel;
        }

        void ResolveTransientStates(float angVel)
        {
            float spin = Mathf.Abs(angVel);
            switch (Current)
            {
                case State.Bouncing:
                case State.HitGround:
                    if (stateTimer > 0.4f) SetState(spin > spinThreshold ? State.Spinning : State.Flying);
                    break;
                case State.Exploded:
                    if (stateTimer > 1.1f) SetState(spin > spinThreshold ? State.Spinning : State.Flying);
                    break;
                case State.Flying:
                    if (spin > spinThreshold) SetState(State.Spinning);
                    break;
                case State.Spinning:
                    if (spin < spinThreshold * 0.6f) SetState(State.Flying);
                    break;
            }
        }

        void AnimateLegs()
        {
            for (int i = 0; i < 6; i++)
            {
                float phase = i * 1.7f;
                float side = (i % 2 == 0) ? 1f : -1f;
                float thigh, shin;
                switch (Current)
                {
                    case State.IdleInCannon:
                        thigh = Mathf.Sin(time * 4f + phase) * 10f;
                        shin = Mathf.Sin(time * 4f + phase + 1f) * 8f;
                        break;
                    case State.Flying:
                        thigh = Mathf.Sin(time * 22f + phase) * 38f;
                        shin = Mathf.Sin(time * 22f + phase + 1.2f) * 30f;
                        break;
                    case State.Spinning:
                        thigh = 55f * side + Mathf.Sin(time * 30f + phase) * 6f;
                        shin = 20f * side;
                        break;
                    case State.Exploded:
                        thigh = 70f * side + Mathf.Sin(time * 45f + phase) * 10f;
                        shin = -25f * side;
                        break;
                    case State.Bouncing:
                    case State.HitGround:
                        thigh = 45f * side;
                        shin = 35f * side;
                        break;
                    case State.Smashed:
                        thigh = 80f * side;
                        shin = 10f * side;
                        break;
                    default: // Dead: legs up, occasional twitch
                        float twitch = Mathf.Max(0f, Mathf.Sin(time * 1.3f + phase)) > 0.97f ? Mathf.Sin(time * 50f) * 15f : 0f;
                        thigh = 160f + side * 20f + twitch;
                        shin = 30f * side;
                        break;
                }
                rig.thighs[i].localRotation = Quaternion.Euler(0f, 0f, rig.thighRest[i] + thigh);
                rig.shins[i].localRotation = Quaternion.Euler(0f, 0f, rig.shinRest[i] + shin);
            }
        }

        void AnimateAntennae(float angVel, float dt)
        {
            float angAccel = (angVel - lastAngularVelocity) / Mathf.Max(dt, 0.0001f);
            for (int i = 0; i < 2; i++)
            {
                float idleSway = Mathf.Sin(time * (2.2f + i) + i) * 8f;
                float target = idleSway - angVel * 0.025f;
                // spring-damper with a kick from angular acceleration
                float accel = (target - antennaAngle[i]) * 120f - antennaVel[i] * 9f - angAccel * 0.01f;
                antennaVel[i] += accel * dt;
                antennaAngle[i] += antennaVel[i] * dt;
                antennaAngle[i] = Mathf.Clamp(antennaAngle[i], -70f, 70f);
                rig.antennaBase[i].localRotation = Quaternion.Euler(0f, 0f, rig.antennaRest[i] + antennaAngle[i]);
                rig.antennaTip[i].localRotation = Quaternion.Euler(0f, 0f, antennaAngle[i] * 0.8f + (Current == State.Dead ? -40f : 0f));
            }
        }

        void AnimateEyes(Vector2 vel, float angVel, float dt)
        {
            // blinking (only when calm)
            blinkTimer -= dt;
            if (blinkTimer <= 0f)
            {
                blinkTimer = Random.Range(1.5f, 4f);
                blink = 1f;
            }
            blink = Mathf.MoveTowards(blink, 0f, dt * 8f);
            bool canBlink = Current == State.IdleInCannon || Current == State.Flying;
            float closed = canBlink ? blink : 0f;

            Vector2 look;
            if (Current == State.Spinning)
                look = new Vector2(Mathf.Cos(time * 18f), Mathf.Sin(time * 18f)); // dizzy circles
            else if (vel.sqrMagnitude > 1f)
                look = transform.InverseTransformDirection(vel.normalized);
            else
                look = new Vector2(Mathf.Sin(time * 0.7f), Mathf.Sin(time * 1.3f) * 0.5f);

            for (int i = 0; i < rig.eyes.Length; i++)
            {
                rig.eyes[i].transform.localScale = new Vector3(eyeScale, eyeScale * (1f - 0.9f * closed), 1f);
                rig.pupils[i].localPosition = pupilRest[i] + look * 0.06f;
            }
        }

        void AnimateSquash(Vector2 vel, float dt)
        {
            float target = squashedFlat ? 0.55f : 0f;
            float accel = (target - squash) * 260f - squashVelocity * 14f;
            squashVelocity += accel * dt;
            squash += squashVelocity * dt;
            squash = Mathf.Clamp(squash, -0.35f, 0.6f);
            // gentle speed stretch while flying
            float stretch = (Current == State.Flying && !squashedFlat) ? Mathf.Clamp(vel.magnitude * 0.004f, 0f, 0.12f) : 0f;
            float sx = 1f + squash * 0.6f + stretch;
            float sy = 1f - squash - stretch * 0.5f;
            rig.visualRoot.localScale = new Vector3(sx, sy, 1f);
        }

        void ApplyTint()
        {
            if (rig == null || baseColors == null) return;
            Color soot = new Color(0.18f, 0.16f, 0.15f, 1f);
            for (int i = 0; i < rig.allRenderers.Length; i++)
            {
                Color c = Color.Lerp(baseColors[i], soot * baseColors[i] + soot * 0.4f, charAmount * 0.85f);
                c.a = baseColors[i].a;
                rig.allRenderers[i].color = c;
            }
        }
    }
}
