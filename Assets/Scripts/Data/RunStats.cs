namespace CockroachCannon
{
    /// <summary>Per-run counters. Reset at the start of every run.</summary>
    public sealed class RunStats
    {
        public int ObjectsHit { get; private set; }
        public int BoostsTriggered { get; private set; }
        public int BonusCoins { get; private set; }
        public int BonusPoints { get; private set; }
        public int TntHits { get; private set; }
        public int TrampolineBounces { get; private set; }
        public int GlovePunches { get; private set; }
        public int FanRides { get; private set; }

        public void Reset()
        {
            ObjectsHit = 0;
            BoostsTriggered = 0;
            BonusCoins = 0;
            BonusPoints = 0;
            TntHits = 0;
            TrampolineBounces = 0;
            GlovePunches = 0;
            FanRides = 0;
        }

        /// <param name="firstTimeForThisObject">Objects can re-trigger (trampolines); they only count as a "hit" once.</param>
        public void Register(ObjectKind kind, bool isBoost, int coins, int points, bool firstTimeForThisObject)
        {
            if (firstTimeForThisObject)
            {
                ObjectsHit++;
                BonusCoins += coins;
                BonusPoints += points;
            }
            if (isBoost) BoostsTriggered++;

            switch (kind)
            {
                case ObjectKind.Tnt: TntHits++; break;
                case ObjectKind.Trampoline: TrampolineBounces++; break;
                case ObjectKind.BoxingGlove: GlovePunches++; break;
                case ObjectKind.IndustrialFan: FanRides++; break;
            }
        }
    }

    public static class ScoreCalculator
    {
        public static int DistanceCoins(float distanceMeters, GameConfig cfg)
        {
            if (cfg.metersPerCoinStep <= 0f || distanceMeters <= 0f) return 0;
            int steps = UnityEngine.Mathf.FloorToInt(distanceMeters / cfg.metersPerCoinStep);
            return steps * cfg.coinsPerStep;
        }

        public static int TotalCoins(float distanceMeters, RunStats stats, GameConfig cfg)
        {
            return DistanceCoins(distanceMeters, cfg) + (stats != null ? stats.BonusCoins : 0);
        }
    }
}
