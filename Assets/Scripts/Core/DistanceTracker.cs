using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Tracks the furthest horizontal distance (meters = world units) from the launch point,
    /// plus a few extra stats for the results screen.
    /// </summary>
    public sealed class DistanceTracker
    {
        public float LaunchX { get; private set; }
        public float LaunchY { get; private set; }
        public bool Active { get; private set; }

        /// <summary>Furthest distance reached this run. Never decreases.</summary>
        public float MaxDistance { get; private set; }

        /// <summary>Distance at the cockroach's current position (can go down after a rebound).</summary>
        public float CurrentDistance { get; private set; }

        public float MaxHeight { get; private set; }
        public float TopSpeed { get; private set; }
        public float CurrentSpeed { get; private set; }

        public void Begin(Vector2 launchPosition)
        {
            LaunchX = launchPosition.x;
            LaunchY = 0f;
            MaxDistance = 0f;
            CurrentDistance = 0f;
            MaxHeight = 0f;
            TopSpeed = 0f;
            CurrentSpeed = 0f;
            Active = true;
        }

        public void Stop() => Active = false;

        public void Reset()
        {
            Active = false;
            MaxDistance = CurrentDistance = MaxHeight = TopSpeed = CurrentSpeed = 0f;
        }

        public void Sample(Vector2 position, float speed)
        {
            if (!Active) return;
            CurrentDistance = Mathf.Max(0f, position.x - LaunchX);
            if (CurrentDistance > MaxDistance) MaxDistance = CurrentDistance;
            float h = position.y - LaunchY;
            if (h > MaxHeight) MaxHeight = h;
            CurrentSpeed = speed;
            if (speed > TopSpeed) TopSpeed = speed;
        }
    }
}
