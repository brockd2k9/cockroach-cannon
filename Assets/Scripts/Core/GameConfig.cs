using System;
using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// All gameplay tunables in one serializable block, shown on the GameManager inspector.
    /// Per-object tunables (TNT blast, trampoline bounce, ...) live on each interaction component.
    /// </summary>
    [Serializable]
    public sealed class GameConfig
    {
        [Header("Physics")]
        public float gravity = -20f;
        public float fixedTimestep = 1f / 60f;
        public int velocityIterations = 8;
        public int positionIterations = 4;

        [Header("Cannon")]
        public float minAngle = 5f;
        public float maxAngle = 85f;
        public float defaultAngle = 40f;
        [Range(0.01f, 1f)] public float minPower = 0.10f;
        [Range(0.01f, 1f)] public float maxPower = 1.00f;
        [Range(0.01f, 1f)] public float defaultPower = 0.85f;
        [Tooltip("Launch speed in m/s at 100% power.")]
        public float maxLaunchSpeed = 36f;
        [Tooltip("Random tumble (deg/s) given to the cockroach when it leaves the barrel.")]
        public float minLaunchSpin = 180f;
        public float maxLaunchSpin = 540f;
        public bool showTrajectoryPreview = true;
        [Tooltip("How many seconds of the ballistic arc the aiming guide shows.")]
        public float previewSeconds = 0.55f;

        [Header("Cockroach")]
        public float mass = 1f;
        public float bounciness = 0.42f;
        public float friction = 0.45f;
        public float airDrag = 0.03f;
        public float airAngularDrag = 0.15f;
        public float groundDrag = 0.6f;
        public float groundAngularDrag = 1.5f;
        [Tooltip("Below this speed (m/s) while touching something, the stop timer runs.")]
        public float stopSpeed = 0.4f;
        public float stopTime = 0.8f;
        public float maxRunSeconds = 180f;
        public float killY = -40f;

        [Header("Scoring")]
        public float metersPerCoinStep = 10f;
        public int coinsPerStep = 1;

        [Header("World generation")]
        public float chunkLength = 30f;
        [Tooltip("No obstacles are spawned before this distance from the cannon.")]
        public float safeZone = 22f;
        public int minObjectsPerChunk = 1;
        public int maxObjectsPerChunk = 3;
        public float minObjectGap = 5.5f;
        public float spawnAhead = 45f;
        public float despawnBehind = 40f;
        public bool spawnRandomObstacles = true;
        [Tooltip("0 = new random layout every run.")]
        public int fixedSeed = 0;

        [Header("Spawn weights")]
        public float tntWeight = 22f;
        public float trampolineWeight = 18f;
        public float spikesWeight = 12f;
        public float gloveWeight = 12f;
        public float fanWeight = 12f;
        public float woodBoxWeight = 12f;
        public float brickWallWeight = 9f;
        [Tooltip("Spike weight added per 100 m travelled (difficulty ramp).")]
        public float spikesWeightPer100m = 3f;

        [Header("Flow")]
        [Tooltip("Time.timeScale while playing. 1 = real time (tests raise it).")]
        public float runTimeScale = 1f;
        [Tooltip("Seconds between the run ending and the results screen.")]
        public float resultsDelay = 1.1f;
    }
}
