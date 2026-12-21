using UnityEngine;

namespace CockroachCannon
{
    public enum Sfx
    {
        Cannon,
        Explosion,
        Boing,
        Punch,
        Thud,
        Splat,
        Click,
        Results,
        NewRecord,
        Whee,
        Whoosh
    }

    /// <summary>Pooled one-shot SFX player with master/SFX volume and per-clip spam protection.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const int Voices = 10;

        AudioClip[] clips;
        AudioSource[] sources;
        float[] lastPlayed;
        int next;

        public float MasterVolume { get; private set; } = 1f;
        public float SfxVolume { get; private set; } = 1f;

        [Tooltip("Minimum seconds between two plays of the same clip.")]
        public float minRepeatInterval = 0.05f;

        public void Init()
        {
            int count = System.Enum.GetValues(typeof(Sfx)).Length;
            clips = new AudioClip[count];
            lastPlayed = new float[count];
            for (int i = 0; i < count; i++) lastPlayed[i] = -10f;

            clips[(int)Sfx.Cannon] = SfxSynth.Cannon();
            clips[(int)Sfx.Explosion] = SfxSynth.Explosion();
            clips[(int)Sfx.Boing] = SfxSynth.Boing();
            clips[(int)Sfx.Punch] = SfxSynth.Punch();
            clips[(int)Sfx.Thud] = SfxSynth.Thud();
            clips[(int)Sfx.Splat] = SfxSynth.Splat();
            clips[(int)Sfx.Click] = SfxSynth.Click();
            clips[(int)Sfx.Results] = SfxSynth.Results();
            clips[(int)Sfx.NewRecord] = SfxSynth.NewRecord();
            clips[(int)Sfx.Whee] = SfxSynth.Whee();
            clips[(int)Sfx.Whoosh] = SfxSynth.Whoosh();

            sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                sources[i] = s;
            }
            SetVolumes(SaveManager.MasterVolume, SaveManager.SfxVolume);
        }

        /// <summary>Replace a placeholder with an imported clip.</summary>
        public void SetClip(Sfx sfx, AudioClip clip)
        {
            if (clip != null) clips[(int)sfx] = clip;
        }

        public void SetVolumes(float master, float sfx)
        {
            MasterVolume = Mathf.Clamp01(master);
            SfxVolume = Mathf.Clamp01(sfx);
            AudioListener.volume = MasterVolume;
        }

        public void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            if (clips == null) return;
            int id = (int)sfx;
            float now = Time.unscaledTime;
            if (now - lastPlayed[id] < minRepeatInterval) return;
            lastPlayed[id] = now;

            AudioSource s = sources[next];
            next = (next + 1) % sources.Length;
            s.Stop();
            s.clip = clips[id];
            s.volume = Mathf.Clamp01(volume) * SfxVolume;
            s.pitch = pitch;
            s.Play();
        }

        public void StopAll()
        {
            if (sources == null) return;
            foreach (var s in sources) s.Stop();
        }
    }
}
