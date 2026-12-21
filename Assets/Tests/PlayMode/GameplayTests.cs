using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CockroachCannon.Tests
{
    /// <summary>
    /// End-to-end gameplay scenarios from the design brief (section 13). They boot the real game,
    /// run real Rigidbody2D physics (sped up 3x) and assert on state, stats and velocities.
    /// </summary>
    public class GameplayTests
    {
        GameManager gm;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveManager.KeyPrefix = "cc_playtest_";
            SaveManager.DeleteAll();
            gm = GameManager.Instance;
            if (gm == null) gm = new GameObject("Game").AddComponent<GameManager>();
            gm.Config.runTimeScale = 3f;
            gm.Config.resultsDelay = 0.3f;
            gm.Config.spawnRandomObstacles = false;
            gm.GoToMainMenu();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.DeleteAll();
            SaveManager.KeyPrefix = SaveManager.DefaultPrefix;
            if (gm != null) gm.Config.runTimeScale = 1f;
            Time.timeScale = 1f;
        }

        static IEnumerator WaitFor(Func<bool> condition, float realSeconds)
        {
            float t = 0f;
            while (!condition() && t < realSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        IEnumerator FireAndWaitForGameOver(float angle, float power, float timeout = 90f)
        {
            gm.StartGame();
            yield return null;
            gm.SetAngle(angle);
            gm.SetPower(power);
            Assert.IsTrue(gm.Fire());
            Assert.AreEqual(GameState.Flying, gm.State);
            yield return WaitFor(() => gm.State == GameState.GameOver, timeout);
            Assert.AreEqual(GameState.GameOver, gm.State, "run did not end");
        }

        IEnumerator LaunchAt(Vector2 position, Vector2 velocity)
        {
            gm.StartGame();
            yield return null;
            Assert.IsTrue(gm.LaunchFromPosition(position, velocity));
        }

        // 1
        [UnityTest]
        public IEnumerator MinAngle_MaxPower()
        {
            yield return FireAndWaitForGameOver(5f, 1f);
            Assert.Greater(gm.LastResults.distance, 15f);
            Assert.Less(gm.LastResults.maxHeight, 6f);
        }

        // 2
        [UnityTest]
        public IEnumerator MaxAngle_MaxPower()
        {
            yield return FireAndWaitForGameOver(85f, 1f);
            Assert.Greater(gm.LastResults.maxHeight, 25f);
        }

        // 3
        [UnityTest]
        public IEnumerator DefaultSettings()
        {
            gm.StartGame();
            yield return null;
            Assert.AreEqual(40f, gm.Cannon.Angle, 0.01f);
            Assert.AreEqual(85, gm.Cannon.PowerPercent);
            Assert.IsTrue(gm.Fire());
            Assert.IsFalse(gm.Fire(), "must not fire twice");
            yield return WaitFor(() => gm.State == GameState.GameOver, 90f);
            Assert.AreEqual(GameState.GameOver, gm.State);
            Assert.Greater(gm.LastResults.distance, 30f);
            Assert.AreEqual(Mathf.FloorToInt(gm.LastResults.distance / 10f), gm.LastResults.distanceCoins);
        }

        // 4
        [UnityTest]
        public IEnumerator Tnt_BlastsUpward()
        {
            gm.World.SpawnObject(ObjectKind.Tnt, new Vector2(10f, 0f));
            yield return LaunchAt(new Vector2(7f, 0.9f), new Vector2(12f, 0f));
            yield return WaitFor(() => gm.Stats.TntHits > 0, 3f);
            Assert.AreEqual(1, gm.Stats.TntHits);
            yield return new WaitForFixedUpdate();
            Assert.Greater(gm.Roach.Velocity.y, 5f);
            Assert.AreEqual(1, gm.Stats.BoostsTriggered);
            Assert.AreEqual(3, gm.Stats.BonusCoins);
        }

        // 5
        [UnityTest]
        public IEnumerator Trampoline_Bounces()
        {
            gm.World.SpawnObject(ObjectKind.Trampoline, new Vector2(10f, 0f));
            yield return LaunchAt(new Vector2(10f, 4f), new Vector2(0.5f, -2f));
            yield return WaitFor(() => gm.Stats.TrampolineBounces > 0, 3f);
            Assert.GreaterOrEqual(gm.Stats.TrampolineBounces, 1);
            yield return new WaitForFixedUpdate();
            Assert.Greater(gm.Roach.Velocity.y, 10f);
            Assert.Greater(gm.Roach.Velocity.x, 5f);
        }

        // 6
        [UnityTest]
        public IEnumerator Spikes_EndRun()
        {
            gm.World.SpawnObject(ObjectKind.Spikes, new Vector2(10f, 0f));
            yield return LaunchAt(new Vector2(10f, 3f), new Vector2(0f, -1f));
            yield return WaitFor(() => gm.State == GameState.GameOver, 5f);
            Assert.AreEqual(GameState.GameOver, gm.State);
            Assert.AreEqual(EndReason.Spikes, gm.LastResults.reason);
            Assert.AreEqual(RigidbodyType2D.Kinematic, gm.Roach.Body.bodyType);
            Assert.AreEqual(Vector2.zero, gm.Roach.Velocity);
        }

        // 7
        [UnityTest]
        public IEnumerator Wall_ReboundsWithoutEndingRun()
        {
            gm.World.SpawnObject(ObjectKind.BrickWall, new Vector2(10f, 0f));
            yield return LaunchAt(new Vector2(6.5f, 1.6f), new Vector2(15f, 0f));
            yield return WaitFor(() => gm.Stats.ObjectsHit > 0, 3f);
            Assert.AreEqual(1, gm.Stats.ObjectsHit);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(gm.Roach.IsAlive, "wall must not end the run");
            Assert.AreEqual(GameState.Flying, gm.State);
            Assert.Less(gm.Roach.Velocity.x, 5f, "should rebound / lose forward speed");
        }

        // 8
        [UnityTest]
        public IEnumerator BoxingGlove_Punches()
        {
            gm.World.SpawnObject(ObjectKind.BoxingGlove, new Vector2(10f, 0f));
            yield return LaunchAt(new Vector2(7.5f, 1.5f), new Vector2(3f, 0f));
            yield return WaitFor(() => gm.Stats.GlovePunches > 0, 3f);
            Assert.AreEqual(1, gm.Stats.GlovePunches);
            yield return new WaitForFixedUpdate();
            Assert.Greater(gm.Roach.Velocity.x, 15f);
        }

        // 9
        [UnityTest]
        public IEnumerator Fan_PushesAlongAirflow()
        {
            var fan = (IndustrialFan)gm.World.SpawnObject(ObjectKind.IndustrialFan, new Vector2(10f, 0f));
            fan.flowAngle = 90f;
            fan.PlaceOnGround(new Vector2(10f, 0f));
            yield return LaunchAt(new Vector2(10f, 5f), new Vector2(0f, -3f));
            yield return WaitFor(() => gm.Roach.Velocity.y > 0.5f, 3f);
            Assert.Greater(gm.Roach.Velocity.y, 0.5f, "airflow should turn the fall into a climb");
            Assert.AreEqual(1, gm.Stats.FanRides);
        }

        // 10
        [UnityTest]
        public IEnumerator Restart_AfterGameOver_ResetsEverything()
        {
            gm.World.SpawnObject(ObjectKind.Spikes, new Vector2(10f, 0f));
            yield return LaunchAt(new Vector2(10f, 3f), new Vector2(0f, -1f));
            yield return WaitFor(() => gm.State == GameState.GameOver, 5f);
            gm.Restart();
            yield return null;
            Assert.AreEqual(GameState.Aiming, gm.State);
            Assert.IsFalse(gm.Roach.IsLaunched);
            Assert.IsTrue(gm.Roach.IsAlive);
            Assert.IsFalse(gm.Roach.Body.simulated);
            Assert.AreEqual(RigidbodyType2D.Dynamic, gm.Roach.Body.bodyType);
            Assert.AreEqual(0, gm.Stats.ObjectsHit);
            Assert.AreEqual(0, gm.World.ActiveObjectCount);
            Assert.AreEqual(0f, gm.Distance.MaxDistance);
            Assert.IsTrue(gm.Fire());
        }

        // 11
        [UnityTest]
        public IEnumerator PauseAndResume()
        {
            gm.StartGame();
            yield return null;
            gm.Fire();
            yield return new WaitForSeconds(0.3f);
            gm.Pause();
            Assert.AreEqual(GameState.Paused, gm.State);
            Assert.AreEqual(0f, Time.timeScale);
            Vector2 frozen = gm.Roach.Body.position;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(frozen, gm.Roach.Body.position);
            gm.Resume();
            Assert.AreEqual(GameState.Flying, gm.State);
            Assert.Greater(Time.timeScale, 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreNotEqual(frozen, gm.Roach.Body.position);
        }

        // 12
        [UnityTest]
        public IEnumerator ReturnToMainMenu_ResetsGame()
        {
            gm.StartGame();
            yield return null;
            gm.Fire();
            yield return new WaitForSeconds(0.3f);
            gm.Pause();
            gm.GoToMainMenu();
            yield return null;
            Assert.AreEqual(GameState.MainMenu, gm.State);
            Assert.IsFalse(gm.Roach.IsLaunched);
            Assert.Greater(Time.timeScale, 0f);
            Assert.IsFalse(gm.Fire(), "cannot fire from menu");
            gm.StartGame();
            Assert.AreEqual(GameState.Aiming, gm.State);
        }

        // 13
        [UnityTest]
        public IEnumerator PersonalBest_IsSaved()
        {
            yield return FireAndWaitForGameOver(40f, 0.85f);
            float d = gm.LastResults.distance;
            Assert.IsTrue(gm.LastResults.isNewRecord);
            Assert.AreEqual(d, SaveManager.BestDistance, 1e-3f);
            Assert.AreEqual(gm.LastResults.totalCoinsEarned, SaveManager.TotalCoins);
        }

        // 14
        [UnityTest]
        public IEnumerator MultipleConsecutiveRuns_WithRandomObjects()
        {
            gm.Config.spawnRandomObstacles = true;
            int before = gm.CompletedRuns;
            for (int i = 0; i < 3; i++)
            {
                if (i == 0) yield return FireAndWaitForGameOver(40f, 1f, 120f);
                else
                {
                    gm.Restart();
                    yield return null;
                    Assert.AreEqual(GameState.Aiming, gm.State);
                    Assert.IsTrue(gm.Fire());
                    yield return WaitFor(() => gm.State == GameState.GameOver, 120f);
                    Assert.AreEqual(GameState.GameOver, gm.State);
                }
            }
            Assert.AreEqual(before + 3, gm.CompletedRuns);
            Assert.AreEqual(3, SaveManager.TotalRuns);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
