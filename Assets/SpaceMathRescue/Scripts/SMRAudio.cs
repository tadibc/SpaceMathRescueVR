using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// All sounds are synthesised at start-up - no audio files needed (keeps the APK small).
    /// Feedback is friendly: a happy arpeggio for right answers, a soft "boop" for wrong ones.
    /// </summary>
    public class SMRAudio : MonoBehaviour
    {
        public static SMRAudio I;

        [Range(0f, 1f)] public float volume = 0.8f;
        [Range(0f, 1f)] public float ambienceVolume = 0.25f;

        [Header("Background music (quieter while Nova talks)")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.32f;
        [Range(0f, 1f)] public float musicWhileTalking = 0.1f;
        public bool musicOn = true;

        const int SR = 22050;
        AudioSource _sfx, _pitched, _ambient, _music;
        AudioClip _correct, _wrong, _laser, _boom, _click, _beam, _warp, _blip, _fanfare, _shield, _grab, _pop, _ambience;

        void Awake()
        {
            I = this;
            _sfx = NewSource(false);
            _pitched = NewSource(false);
            _ambient = NewSource(true);
            _music = NewSource(true);

            _correct = Arpeggio("correct", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 0.35f);
            _fanfare = Arpeggio("fanfare", new[] { 392f, 523.25f, 659.25f, 783.99f, 659.25f, 1046.5f }, 0.14f, 0.7f);
            _wrong = Make("wrong", 0.36f, (t, i) =>
            {
                float f = t < 0.18f ? 330f : 262f;
                float local = t < 0.18f ? t : t - 0.18f;
                float env = Env(local, 0.01f, 0.16f);
                return Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.45f;
            });
            _laser = Make("laser", 0.28f, (t, i) =>
            {
                float f = Mathf.Lerp(1500f, 250f, t / 0.28f);
                float s = Mathf.Sin(2f * Mathf.PI * f * t);
                return (Mathf.Sign(s) * 0.25f + s * 0.35f) * (1f - t / 0.28f);
            });
            float lp = 0f;
            _boom = Make("boom", 0.8f, (t, i) =>
            {
                float n = Random.value * 2f - 1f;
                lp += (n - lp) * 0.12f;
                return lp * Mathf.Exp(-t * 5f) * 1.6f;
            });
            _click = Make("click", 0.05f, (t, i) => Mathf.Sin(2f * Mathf.PI * 1250f * t) * Env(t, 0.002f, 0.045f) * 0.4f);
            _blip = Make("blip", 0.1f, (t, i) => Mathf.Sin(2f * Mathf.PI * 880f * t) * Env(t, 0.004f, 0.09f) * 0.5f);
            _grab = Make("grab", 0.09f, (t, i) => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(600f, 950f, t / 0.09f) * t) * Env(t, 0.004f, 0.08f) * 0.45f);
            _pop = Make("pop", 0.07f, (t, i) => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(900f, 450f, t / 0.07f) * t) * Env(t, 0.002f, 0.06f) * 0.5f);
            _beam = Make("beam", 0.9f, (t, i) =>
            {
                float f = Mathf.Lerp(300f, 900f, t / 0.9f) + Mathf.Sin(t * 40f) * 25f;
                return Mathf.Sin(2f * Mathf.PI * f * t) * Env(t, 0.05f, 0.85f) * 0.3f;
            });
            float lp2 = 0f;
            _warp = Make("warp", 2.4f, (t, i) =>
            {
                float n = Random.value * 2f - 1f;
                lp2 += (n - lp2) * 0.05f;
                float f = Mathf.Lerp(80f, 900f, t / 2.4f);
                float env = Mathf.Sin(Mathf.PI * t / 2.4f);
                return (lp2 * 0.9f + Mathf.Sin(2f * Mathf.PI * f * t) * 0.15f) * env;
            });
            float lp3 = 0f;
            _shield = Make("shield", 0.35f, (t, i) =>
            {
                float n = Random.value * 2f - 1f;
                lp3 += (n - lp3) * 0.2f;
                return (Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.5f + lp3 * 0.4f) * Mathf.Exp(-t * 9f);
            });
            _ambience = Make("ambience", 4f, (t, i) =>
            {
                float mod = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                return (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.3f) * mod * 0.35f;
            });

            _ambient.clip = _ambience;
            _ambient.loop = true;
            _ambient.volume = ambienceVolume;
            _ambient.Play();
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        static float Env(float t, float attack, float length)
        {
            if (t < attack) return t / attack;
            float r = 1f - (t - attack) / Mathf.Max(0.0001f, length - attack);
            return Mathf.Clamp01(r);
        }

        static AudioClip Make(string name, float seconds, System.Func<float, int, float> f)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * SR));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)SR, i), -1f, 1f);
            var clip = AudioClip.Create("SMR_" + name, n, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Arpeggio(string name, float[] notes, float step, float tail)
        {
            float total = step * notes.Length + tail;
            return Make(name, total, (t, i) =>
            {
                float s = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float start = k * step;
                    if (t < start) break;
                    float local = t - start;
                    float len = (k == notes.Length - 1) ? tail + step : step * 2.2f;
                    float env = Env(local, 0.005f, len);
                    s += (Mathf.Sin(2f * Mathf.PI * notes[k] * local) * 0.6f + Mathf.Sin(4f * Mathf.PI * notes[k] * local) * 0.15f) * env;
                }
                return s * 0.35f;
            });
        }

        void One(AudioClip c, float vol = 1f)
        {
            if (c != null) _sfx.PlayOneShot(c, vol * volume);
#if UNITY_EDITOR
            if (c != null && Recorded != null) Recorded(c, vol * volume, 1f);
#endif
        }

#if UNITY_EDITOR
        /// <summary>Demo-video recorder: told about every sound effect (clip, volume, pitch) to rebuild the soundtrack.</summary>
        public static System.Action<AudioClip, float, float> Recorded;
        public AudioClip AmbienceClip { get { return _ambience; } }
#endif

        // ---------------- public API ----------------
        public static void Correct() { if (I) I.One(I._correct); }
        public static void Wrong() { if (I) I.One(I._wrong, 0.8f); }
        public static void Laser() { if (I) I.One(I._laser, 0.7f); }
        public static void Boom() { if (I) I.One(I._boom, 0.8f); }
        public static void Click() { if (I) I.One(I._click, 0.6f); }
        public static void Beam() { if (I) I.One(I._beam, 0.7f); }
        public static void Warp() { if (I) I.One(I._warp, 0.9f); }
        public static void Fanfare() { if (I) I.One(I._fanfare); }
        public static void Shield() { if (I) I.One(I._shield, 0.7f); }
        public static void Grab() { if (I) I.One(I._grab, 0.6f); }
        public static void Pop() { if (I) I.One(I._pop, 0.6f); }

        void Start()
        {
            if (music != null && musicOn)
            {
                _music.clip = music;
                _music.loop = true;
                _music.volume = musicVolume;
                _music.Play();
                if (_ambient) _ambient.volume = ambienceVolume * 0.5f;
            }
        }

        void Update()
        {
            if (_music == null || !_music.isPlaying) return;
            float target = SMRGuide.Speaking ? musicWhileTalking : musicVolume;
            _music.volume = Mathf.MoveTowards(_music.volume, target, Time.unscaledDeltaTime * (target < _music.volume ? 1.2f : 0.25f));
        }

        public static void SetMusic(bool on)
        {
            if (!I) return;
            I.musicOn = on;
            if (I._music == null || I.music == null) return;
            if (on && !I._music.isPlaying) { I._music.clip = I.music; I._music.Play(); }
            if (!on) I._music.Stop();
        }

        /// <summary>Counting blip that rises in pitch with each step (skip-counting feels musical).</summary>
        public static void Count(int step)
        {
            if (!I) return;
            I._pitched.pitch = Mathf.Pow(1.0594631f, Mathf.Clamp(step, 0, 24) * 2f);
            I._pitched.PlayOneShot(I._blip, 0.7f * I.volume);
#if UNITY_EDITOR
            if (Recorded != null) Recorded(I._blip, 0.7f * I.volume, I._pitched.pitch);
#endif
        }
    }
}
