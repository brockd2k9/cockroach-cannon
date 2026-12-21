using UnityEngine;

namespace CockroachCannon
{
    /// <summary>Global 2D physics settings and shared physics materials.</summary>
    public static class PhysicsSetup
    {
        static PhysicsMaterial2D roach, ground, wall, box, slippery;

        public static void Apply(GameConfig cfg)
        {
            Physics2D.gravity = new Vector2(0f, cfg.gravity);
            Time.fixedDeltaTime = Mathf.Clamp(cfg.fixedTimestep, 1f / 240f, 1f / 30f);
            Physics2D.velocityIterations = Mathf.Max(1, cfg.velocityIterations);
            Physics2D.positionIterations = Mathf.Max(1, cfg.positionIterations);
            Physics2D.queriesHitTriggers = true;
            Physics2D.callbacksOnDisable = true;
        }

        static PhysicsMaterial2D Make(string name, float friction, float bounce)
        {
            return new PhysicsMaterial2D(name) { friction = friction, bounciness = bounce };
        }

        public static PhysicsMaterial2D Roach(GameConfig cfg)
        {
            if (roach == null) roach = Make("Roach", cfg.friction, cfg.bounciness);
            roach.friction = cfg.friction;
            roach.bounciness = cfg.bounciness;
            return roach;
        }

        public static PhysicsMaterial2D Ground => ground != null ? ground : (ground = Make("Ground", 0.7f, 0.2f));
        public static PhysicsMaterial2D Wall => wall != null ? wall : (wall = Make("Wall", 0.4f, 0.55f));
        public static PhysicsMaterial2D Box => box != null ? box : (box = Make("Box", 0.5f, 0.3f));
        public static PhysicsMaterial2D Slippery => slippery != null ? slippery : (slippery = Make("Slippery", 0f, 0f));
    }
}
