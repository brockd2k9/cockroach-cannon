using NUnit.Framework;
using UnityEngine;

namespace CockroachCannon.Tests
{
    public class GameStateManagerTests
    {
        [Test]
        public void StartsInMainMenu()
        {
            Assert.AreEqual(GameState.MainMenu, new GameStateManager().Current);
        }

        [Test]
        public void NormalFlow_IsAccepted()
        {
            var s = new GameStateManager();
            Assert.IsTrue(s.TryChange(GameState.Aiming));
            Assert.IsTrue(s.TryChange(GameState.Flying));
            Assert.IsTrue(s.TryChange(GameState.GameOver));
            Assert.IsTrue(s.TryChange(GameState.Aiming));
        }

        [Test]
        public void CannotFireTwice_OrEndTwice()
        {
            var s = new GameStateManager();
            s.TryChange(GameState.Aiming);
            s.TryChange(GameState.Flying);
            Assert.IsFalse(s.TryChange(GameState.Flying), "second fire");
            s.TryChange(GameState.GameOver);
            Assert.IsFalse(s.TryChange(GameState.GameOver), "second game over");
            Assert.IsFalse(s.TryChange(GameState.Flying), "fly from game over");
        }

        [Test]
        public void PauseRemembersAndResumesPreviousState()
        {
            var s = new GameStateManager();
            s.TryChange(GameState.Aiming);
            s.TryChange(GameState.Flying);
            Assert.IsTrue(s.TryChange(GameState.Paused));
            Assert.AreEqual(GameState.Flying, s.StateBeforePause);
            Assert.IsTrue(s.TryChange(GameState.Flying));
        }

        [Test]
        public void ChangedEventFires()
        {
            var s = new GameStateManager();
            GameState seenFrom = GameState.GameOver, seenTo = GameState.GameOver;
            s.Changed += (f, t) => { seenFrom = f; seenTo = t; };
            s.TryChange(GameState.Aiming);
            Assert.AreEqual(GameState.MainMenu, seenFrom);
            Assert.AreEqual(GameState.Aiming, seenTo);
        }
    }

    public class ScoringTests
    {
        [Test]
        public void OneCoinPerTenMeters()
        {
            var cfg = new GameConfig();
            Assert.AreEqual(0, ScoreCalculator.DistanceCoins(9.99f, cfg));
            Assert.AreEqual(1, ScoreCalculator.DistanceCoins(10f, cfg));
            Assert.AreEqual(12, ScoreCalculator.DistanceCoins(125.4f, cfg));
        }

        [Test]
        public void BonusCoinsAreAdded()
        {
            var cfg = new GameConfig();
            var stats = new RunStats();
            stats.Register(ObjectKind.Tnt, true, 3, 100, true);
            stats.Register(ObjectKind.Trampoline, true, 1, 40, true);
            stats.Register(ObjectKind.Trampoline, true, 1, 40, false); // re-bounce: boost but no extra coins
            Assert.AreEqual(2, stats.ObjectsHit);
            Assert.AreEqual(3, stats.BoostsTriggered);
            Assert.AreEqual(4, stats.BonusCoins);
            Assert.AreEqual(5 + 4, ScoreCalculator.TotalCoins(50f, stats, cfg));
        }

        [Test]
        public void ConfigurableRate()
        {
            var cfg = new GameConfig { metersPerCoinStep = 5f, coinsPerStep = 2 };
            Assert.AreEqual(8, ScoreCalculator.DistanceCoins(20f, cfg));
        }
    }

    public class DistanceTrackerTests
    {
        [Test]
        public void TracksMaxDistanceFromLaunch()
        {
            var d = new DistanceTracker();
            d.Begin(new Vector2(2f, 1f));
            d.Sample(new Vector2(12f, 5f), 20f);
            d.Sample(new Vector2(8f, 0.5f), 4f); // rebounded backwards
            Assert.AreEqual(10f, d.MaxDistance, 1e-4f);
            Assert.AreEqual(6f, d.CurrentDistance, 1e-4f);
            Assert.AreEqual(5f, d.MaxHeight, 1e-4f);
            Assert.AreEqual(20f, d.TopSpeed, 1e-4f);
        }

        [Test]
        public void IgnoresSamplesAfterStop()
        {
            var d = new DistanceTracker();
            d.Begin(Vector2.zero);
            d.Sample(new Vector2(5f, 0f), 1f);
            d.Stop();
            d.Sample(new Vector2(50f, 0f), 1f);
            Assert.AreEqual(5f, d.MaxDistance, 1e-4f);
        }
    }

    public class SaveManagerTests
    {
        [SetUp] public void SetUp() { SaveManager.KeyPrefix = "cc_test_"; SaveManager.DeleteAll(); }
        [TearDown] public void TearDown() { SaveManager.DeleteAll(); SaveManager.KeyPrefix = SaveManager.DefaultPrefix; }

        [Test]
        public void SavesAndReloadsPersonalBest()
        {
            Assert.IsTrue(SaveManager.RecordRun(42.5f, 4));
            Assert.IsFalse(SaveManager.RecordRun(30f, 3));
            Assert.IsTrue(SaveManager.RecordRun(60f, 6));
            PlayerPrefs.Save();
            // "reload": values are read straight back from PlayerPrefs
            Assert.AreEqual(60f, SaveManager.BestDistance, 1e-4f);
            Assert.AreEqual(13, SaveManager.TotalCoins);
            Assert.AreEqual(3, SaveManager.TotalRuns);
        }

        [Test]
        public void ResetProgressClearsBest()
        {
            SaveManager.RecordRun(99f, 9);
            SaveManager.ResetProgress();
            Assert.AreEqual(0f, SaveManager.BestDistance);
            Assert.AreEqual(0, SaveManager.TotalCoins);
        }
    }
}
