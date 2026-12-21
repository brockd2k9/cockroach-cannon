using UnityEngine;

namespace CockroachCannon
{
    /// <summary>Deadly spikes: immediately ends the run and pins the cockroach in place.</summary>
    public sealed class SpikeHazard : ObjectInteraction
    {
        public float cameraShake = 0.45f;

        public static SpikeHazard Create(Transform parent)
        {
            var go = new GameObject("Spikes");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<SpikeHazard>();
            s.displayName = "SKEWERED!";
            s.bonusCoins = 0;
            s.bonusPoints = 0;
            s.countsAsBoost = false;
            s.singleUse = true;

            ObjectVisuals.Sprite(go.transform, "Spikes", ProceduralArt.Spikes, Vector2.zero, ObjectVisuals.ObjectOrder + 2);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2.3f, 0.75f);
            trigger.offset = new Vector2(0f, 0.4f);
            return s;
        }

        public override float Width => 2.5f;

        protected override bool Interact(CockroachController roach, Collision2D collision)
        {
            Vector2 pos = roach.Body.position;
            roach.EndRun(EndReason.Spikes, true);
            Services.Fx?.GooSplat(pos);
            Services.Audio?.Play(Sfx.Splat);
            Services.Camera?.Shake(cameraShake, 0.3f);
            return true;
        }
    }
}
