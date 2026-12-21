using UnityEngine;

namespace CockroachCannon
{
    /// <summary>A pooled sprite that moves, scales, spins and fades over its lifetime.</summary>
    public sealed class FxParticle : MonoBehaviour
    {
        public SpriteRenderer Renderer { get; private set; }
        Vector2 velocity;
        float life, t, scale0, scale1, spin, gravity, fadeStart;
        Color color;
        EffectsManager owner;

        public void Init(EffectsManager manager)
        {
            owner = manager;
            Renderer = gameObject.AddComponent<SpriteRenderer>();
        }

        public void Play(Sprite sprite, Vector2 pos, Vector2 vel, float lifetime, float startScale, float endScale,
            float spinDeg, float grav, Color tint, int order, float fadeFrom = 0.4f)
        {
            Renderer.sprite = sprite;
            Renderer.sortingOrder = order;
            Renderer.color = tint;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            transform.localScale = Vector3.one * startScale;
            velocity = vel;
            life = Mathf.Max(0.01f, lifetime);
            t = 0f;
            scale0 = startScale;
            scale1 = endScale;
            spin = spinDeg;
            gravity = grav;
            color = tint;
            fadeStart = Mathf.Clamp01(fadeFrom);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            float k = t / life;
            if (k >= 1f)
            {
                owner.Release(this);
                return;
            }
            velocity.y += gravity * dt;
            velocity *= 1f - Mathf.Min(1f, dt * 1.5f);
            transform.position += (Vector3)(velocity * dt);
            transform.Rotate(0f, 0f, spin * dt);
            float ease = 1f - (1f - k) * (1f - k);
            float s = Mathf.LerpUnclamped(scale0, scale1, ease);
            transform.localScale = new Vector3(s, s, 1f);
            Color c = color;
            if (k > fadeStart) c.a *= 1f - (k - fadeStart) / (1f - fadeStart);
            Renderer.color = c;
        }
    }

    /// <summary>A pooled floating label ("+50 KABOOM!").</summary>
    public sealed class FxText : MonoBehaviour
    {
        public TextMesh Text { get; private set; }
        float t, life;
        Color color;
        EffectsManager owner;

        public void Init(EffectsManager manager, TextMesh text)
        {
            owner = manager;
            Text = text;
        }

        public void Play(string text, Vector2 pos, Color c, float lifetime)
        {
            Text.text = text;
            color = c;
            Text.color = c;
            transform.position = pos;
            transform.localScale = Vector3.one * 0.2f;
            life = lifetime;
            t = 0f;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / life;
            if (k >= 1f)
            {
                owner.Release(this);
                return;
            }
            transform.position += Vector3.up * (Time.deltaTime * 1.6f);
            float pop = k < 0.15f ? Mathf.Lerp(0.2f, 1.25f, k / 0.15f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((k - 0.15f) / 0.15f));
            transform.localScale = new Vector3(pop, pop, 1f);
            Color c = color;
            if (k > 0.7f) c.a *= 1f - (k - 0.7f) / 0.3f;
            Text.color = c;
        }
    }

    /// <summary>Pooled cartoon effects: explosions, smoke, dust, goo splats and pop-up text.</summary>
    public sealed class EffectsManager : MonoBehaviour
    {
        public const int FxOrder = 40;
        public const int TextOrder = 60;

        ComponentPool<FxParticle> particles;
        ComponentPool<FxText> texts;

        public void Init()
        {
            particles = new ComponentPool<FxParticle>(CreateParticle);
            texts = new ComponentPool<FxText>(CreateText);
            particles.Prewarm(64);
            texts.Prewarm(8);
        }

        FxParticle CreateParticle()
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(transform, false);
            var p = go.AddComponent<FxParticle>();
            p.Init(this);
            return p;
        }

        FxText CreateText()
        {
            var tm = WorldText.Create(transform, "FxText", 0.9f, Palette.Yellow, TextOrder);
            var t = tm.gameObject.AddComponent<FxText>();
            t.Init(this, tm);
            return t;
        }

        public void Release(FxParticle p) => particles.Release(p);
        public void Release(FxText t) => texts.Release(t);

        public void ClearAll()
        {
            particles.ReleaseAll();
            texts.ReleaseAll();
        }

        public FxParticle Spawn(Sprite sprite, Vector2 pos, Vector2 vel, float life, float s0, float s1, float spin = 0f,
            float gravity = 0f, Color? tint = null, int order = FxOrder, float fadeFrom = 0.4f)
        {
            FxParticle p = particles.Get();
            p.Play(sprite, pos, vel, life, s0, s1, spin, gravity, tint ?? Color.white, order, fadeFrom);
            return p;
        }

        public void Popup(string text, Vector2 pos, Color color, float life = 1.1f)
        {
            texts.Get().Play(text, pos, color, life);
        }

        public void Explosion(Vector2 pos, float size = 1f)
        {
            Spawn(ProceduralArt.Burst, pos, Vector2.zero, 0.38f, 0.4f * size, 2.6f * size, 90f, 0f, null, FxOrder + 2, 0.2f);
            for (int i = 0; i < 9; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                Spawn(ProceduralArt.Smoke, pos + dir * 0.4f * size, dir * Random.Range(3f, 7f) * size + Vector2.up * 1.5f,
                    Random.Range(0.7f, 1.2f), 0.5f * size, Random.Range(1.1f, 1.7f) * size, Random.Range(-90f, 90f), 1.5f,
                    null, FxOrder);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                Spawn(ProceduralArt.Spark, pos, dir * Random.Range(8f, 14f), Random.Range(0.35f, 0.6f), 0.9f, 0.3f,
                    Random.Range(-720f, 720f), -15f, null, FxOrder + 3);
            }
        }

        public void MuzzleBlast(Vector2 pos, Vector2 dir)
        {
            Spawn(ProceduralArt.Burst, pos, dir * 2f, 0.2f, 0.25f, 1.1f, 0f, 0f, null, FxOrder + 2, 0.1f);
            for (int i = 0; i < 6; i++)
            {
                Vector2 v = (dir + Random.insideUnitCircle * 0.5f) * Random.Range(3f, 8f);
                Spawn(ProceduralArt.Smoke, pos, v, Random.Range(0.6f, 1.1f), 0.35f, Random.Range(0.9f, 1.4f),
                    Random.Range(-60f, 60f), 1f, null, FxOrder);
            }
        }

        public void Dust(Vector2 pos, float strength)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(strength * 0.3f), 2, 6);
            Color dust = new Color(0.9f, 0.82f, 0.68f, 0.9f);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = new Vector2(Random.Range(-3f, 3f), Random.Range(0.5f, 2.5f));
                Spawn(ProceduralArt.Smoke, pos, v, Random.Range(0.4f, 0.7f), 0.2f, Random.Range(0.45f, 0.75f),
                    Random.Range(-60f, 60f), 0f, dust, FxOrder - 1);
            }
        }

        public void GooSplat(Vector2 pos)
        {
            Spawn(ProceduralArt.Splat, pos, Vector2.zero, 4f, 0.3f, 1.3f, 0f, 0f, null, FxOrder - 2, 0.85f);
            for (int i = 0; i < 10; i++)
            {
                Vector2 v = new Vector2(Random.Range(-5f, 5f), Random.Range(3f, 9f));
                Spawn(ProceduralArt.Smoke, pos, v, Random.Range(0.5f, 0.9f), 0.22f, 0.1f, 0f, -25f, Palette.Goo, FxOrder + 1, 0.7f);
            }
        }

        public void WindPuff(Vector2 pos, Vector2 dir)
        {
            Spawn(ProceduralArt.Smoke, pos, dir * 6f, 0.5f, 0.3f, 0.8f, 0f, 0f, new Color(1f, 1f, 1f, 0.6f), FxOrder - 1);
        }
    }
}
