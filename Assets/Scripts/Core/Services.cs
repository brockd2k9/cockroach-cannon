namespace CockroachCannon
{
    /// <summary>
    /// Lightweight service locator so interaction objects can trigger feedback (sound, FX, shake)
    /// without referencing the GameManager. Every call site must tolerate null (tests, isolated scenes).
    /// </summary>
    public static class Services
    {
        public static AudioManager Audio;
        public static EffectsManager Fx;
        public static CameraFollow Camera;
    }
}
