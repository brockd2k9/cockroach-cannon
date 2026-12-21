using System;
using UnityEngine;

namespace CockroachCannon
{
    public enum EndReason
    {
        None,
        Stopped,
        Spikes,
        OutOfBounds,
        Timeout
    }

    /// <summary>
    /// The physical cockroach. Flight is 100% Rigidbody2D physics: the cannon only sets the initial
    /// velocity, objects only apply impulses/forces. This component decides when the run is over.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CockroachController : MonoBehaviour
    {
        public Rigidbody2D Body { get; private set; }
        public CapsuleCollider2D Collider { get; private set; }
        public CockroachAnimationController Anim { get; private set; }

        public bool IsLaunched { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public bool IsGrounded => groundContacts > 0;
        public EndReason EndReason { get; private set; } = EndReason.None;
        public float FlightTime { get; private set; }
        public Vector2 Velocity => Body.GetVelocity();

        /// <summary>Raised exactly once per run when the run should end.</summary>
        public event Action<EndReason> RunEnded;

        /// <summary>Raised on every solid impact: (impact speed, contact point, hit ground?).</summary>
        public event Action<float, Vector2, bool> Impact;

        GameConfig cfg;
        int groundContacts;
        int solidContacts;
        float slowTimer;
        float verySlowTimer;

        public void Init(GameConfig config, CockroachAnimationController anim)
        {
            cfg = config;
            Anim = anim;
            Body = GetComponent<Rigidbody2D>();
            Collider = GetComponent<CapsuleCollider2D>();
            Body.mass = cfg.mass;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            Body.SetLinearDamping(cfg.airDrag);
            Body.SetAngularDamping(cfg.airAngularDrag);
            Collider.sharedMaterial = PhysicsSetup.Roach(cfg);
            ResetForCannon();
        }

        /// <summary>Puts the cockroach back into "loaded" state: no physics, owned by the cannon.</summary>
        public void ResetForCannon()
        {
            IsLaunched = false;
            IsAlive = true;
            EndReason = EndReason.None;
            FlightTime = 0f;
            groundContacts = 0;
            solidContacts = 0;
            slowTimer = 0f;
            verySlowTimer = 0f;
            Body.bodyType = RigidbodyType2D.Dynamic;
            Body.SetVelocity(Vector2.zero);
            Body.angularVelocity = 0f;
            Body.simulated = false;
            Body.SetLinearDamping(cfg.airDrag);
            Body.SetAngularDamping(cfg.airAngularDrag);
            Anim.ResetVisuals();
            Anim.SetState(CockroachAnimationController.State.IdleInCannon);
        }

        /// <summary>Called every frame by the cannon while aiming.</summary>
        public void PlaceInCannon(Vector2 position, float angleDeg)
        {
            if (IsLaunched) return;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angleDeg));
        }

        public void Launch(Vector2 position, float angleDeg, Vector2 velocity, float spinDegPerSec)
        {
            IsLaunched = true;
            IsAlive = true;
            FlightTime = 0f;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angleDeg));
            Body.simulated = true;
            Body.bodyType = RigidbodyType2D.Dynamic;
            Body.position = position;
            Body.rotation = angleDeg;
            Body.SetVelocity(velocity);
            Body.angularVelocity = spinDegPerSec;
            Anim.SetState(CockroachAnimationController.State.Flying);
        }

        /// <summary>Apply an instantaneous change of velocity through the physics engine.</summary>
        public void AddImpulse(Vector2 impulse)
        {
            if (!IsAlive || !Body.simulated) return;
            Body.AddForce(impulse, ForceMode2D.Impulse);
        }

        /// <summary>Impulse that results in <paramref name="targetVelocity"/> (mass aware).</summary>
        public void ImpulseToVelocity(Vector2 targetVelocity)
        {
            AddImpulse((targetVelocity - Body.GetVelocity()) * Body.mass);
        }

        public void AddContinuousForce(Vector2 force)
        {
            if (!IsAlive || !Body.simulated) return;
            Body.AddForce(force, ForceMode2D.Force);
        }

        public void AddSpin(float degPerSec)
        {
            if (!IsAlive || !Body.simulated) return;
            Body.angularVelocity += degPerSec;
        }

        /// <summary>Ends the run. Safe to call repeatedly: only the first call counts.</summary>
        public void EndRun(EndReason reason, bool freeze)
        {
            if (!IsAlive || !IsLaunched) return;
            IsAlive = false;
            EndReason = reason;
            if (freeze)
            {
                Body.SetVelocity(Vector2.zero);
                Body.angularVelocity = 0f;
                Body.bodyType = RigidbodyType2D.Kinematic;
            }
            Anim.SetState(reason == EndReason.Spikes
                ? CockroachAnimationController.State.Smashed
                : CockroachAnimationController.State.Dead);
            RunEnded?.Invoke(reason);
        }

        void FixedUpdate()
        {
            if (!IsLaunched || !IsAlive) return;
            float dt = Time.fixedDeltaTime;
            FlightTime += dt;

            bool grounded = groundContacts > 0;
            Body.SetLinearDamping(grounded ? cfg.groundDrag : cfg.airDrag);
            Body.SetAngularDamping(grounded ? cfg.groundAngularDrag : cfg.airAngularDrag);

            float speed = Body.GetVelocity().magnitude;
            bool touching = grounded || solidContacts > 0;
            slowTimer = (touching && speed < cfg.stopSpeed) ? slowTimer + dt : 0f;
            verySlowTimer = speed < 0.05f ? verySlowTimer + dt : 0f;

            if (slowTimer >= cfg.stopTime || verySlowTimer >= 3f)
            {
                EndRun(EndReason.Stopped, false);
                return;
            }
            if (Body.position.y < cfg.killY)
            {
                EndRun(EndReason.OutOfBounds, true);
                return;
            }
            if (FlightTime > cfg.maxRunSeconds)
                EndRun(EndReason.Timeout, false);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.isTrigger) return;
            bool isGround = WorldGenerator.IsGround(collision.collider);
            if (isGround) groundContacts++;
            else solidContacts++;

            if (!IsLaunched || !IsAlive) return;
            float impact = collision.relativeVelocity.magnitude;
            Vector2 point = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position;
            Anim.OnImpact(impact, isGround);
            Impact?.Invoke(impact, point, isGround);
        }

        void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.collider.isTrigger) return;
            if (WorldGenerator.IsGround(collision.collider)) groundContacts = Mathf.Max(0, groundContacts - 1);
            else solidContacts = Mathf.Max(0, solidContacts - 1);
        }
    }
}
