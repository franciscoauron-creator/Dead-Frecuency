// Audio de la narrativa (intro e interludios): sonidos de Resources/Story/, bucles con fundido,
// "radio" de los interludios (estática + voz sintetizada de reserva + frases grabadas).
// Volumen: Master lo aplica GameSettings (AudioListener); los bucles de ambiente usan GameSettings.Music
// y las voces GameSettings.Voices.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public enum StoryBus { Sfx, Music, Voice }

    /// <summary>Sonido en curso; Stop(fade) lo apaga con fundido.</summary>
    public class StorySound
    {
        internal AudioSource src;
        internal float gain, fade = 1f, fadeFrom, fadeTo = 1f, fadeT, fadeLen;
        internal bool loop, stopAtEnd, started;
        internal float age;
        internal StoryBus bus;

        public bool Alive => src != null;
        public float Length => src != null && src.clip != null ? src.clip.length / Mathf.Max(0.01f, Mathf.Abs(src.pitch)) : 0f;

        public void Stop(float fadeSeconds = 0f)
        {
            if (src == null) return;
            if (fadeSeconds <= 0f) { Object.Destroy(src); src = null; return; }
            fadeFrom = fade; fadeTo = 0f; fadeT = 0f; fadeLen = fadeSeconds; stopAtEnd = true;
        }

        /// <summary>Cambia la ganancia con una constante de tiempo corta (setTargetAtTime).</summary>
        public void SetGain(float g) => gain = g;
    }

    public class StoryAudio : MonoBehaviour
    {
        readonly List<StorySound> _sounds = new List<StorySound>();
        static readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();

        public static AudioClip Clip(string path)
        {
            if (_cache.TryGetValue(path, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>("Story/" + path);
            if (c != null) _cache[path] = c;
            return c;
        }

        void Awake()
        {
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }

        public StorySound Play(string path, float gain = 1f, float pitch = 1f, bool loop = false, float fadeIn = 0f, StoryBus bus = StoryBus.Sfx)
            => Play(Clip(path), gain, pitch, loop, fadeIn, bus);

        public StorySound Play(AudioClip clip, float gain = 1f, float pitch = 1f, bool loop = false, float fadeIn = 0f, StoryBus bus = StoryBus.Sfx)
        {
            if (clip == null) return null;
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.clip = clip;
            src.loop = loop;
            src.pitch = pitch;
            var s = new StorySound { src = src, gain = gain, loop = loop, bus = bus };
            if (fadeIn > 0f) { s.fade = 0f; s.fadeFrom = 0f; s.fadeTo = 1f; s.fadeT = 0f; s.fadeLen = fadeIn; }
            src.volume = Volume(s);
            src.Play();
            _sounds.Add(s);
            return s;
        }

        /// <summary>Una muestra al azar de un banco (como SoundBank.sample).</summary>
        public StorySound PlayBank(string[] paths, float gain = 1f, float pitch = 1f)
        {
            if (paths == null || paths.Length == 0) return null;
            return Play(paths[Random.Range(0, paths.Length)], gain, pitch);
        }

        static readonly string[] Clicks = { "Sfx/click_0", "Sfx/click_1", "Sfx/click_2", "Sfx/click_3", "Sfx/click_4" };
        static readonly string[] Toggles = { "Sfx/toggle_0", "Sfx/toggle_1" };
        public static readonly string[] Steps = { "Sfx/step_A_0", "Sfx/step_A_1", "Sfx/step_A_2" };

        /// <summary>AudioEngine.playClick.</summary>
        public void Click(float pitch = 1f) => PlayBank(pitch < 0.9f ? Toggles : Clicks, 0.6f, 0.85f + pitch * 0.15f);

        /// <summary>El teléfono calla en cuanto lo descuelgan (31-12). Devuelve el timbrazo que está sonando.</summary>
        public static StorySound Timbre(StorySound antes, string sfx, StorySound ahora)
        {
            if (sfx == "Sfx/intro_timbre") return ahora;
            if (sfx != "Sfx/intro_descolgar") return antes;
            antes?.Stop(0.05f);
            return null;
        }

        public void StopAll(float fade)
        {
            foreach (var s in _sounds.ToArray()) s.Stop(fade);
        }

        static float Volume(StorySound s)
        {
            float bus = s.bus == StoryBus.Music ? GameSettings.Music : s.bus == StoryBus.Voice ? GameSettings.Voices : 1f;
            return Mathf.Clamp01(s.gain * s.fade * bus);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _sounds.Count - 1; i >= 0; i--)
            {
                var s = _sounds[i];
                if (s.src == null) { _sounds.RemoveAt(i); continue; }
                s.age += dt;
                if (s.fadeLen > 0f && s.fadeT < s.fadeLen)
                {
                    s.fadeT += dt;
                    s.fade = Mathf.Lerp(s.fadeFrom, s.fadeTo, Mathf.Clamp01(s.fadeT / s.fadeLen));
                }
                else if (s.fadeLen > 0f) s.fade = s.fadeTo;
                bool fadedOut = s.stopAtEnd && s.fadeT >= s.fadeLen;
                bool finished = !s.loop && s.age > 0.2f && !s.src.isPlaying;
                if (fadedOut || finished)
                {
                    Destroy(s.src);
                    s.src = null;
                    _sounds.RemoveAt(i);
                    continue;
                }
                s.src.volume = Volume(s);
            }
        }

        void OnDestroy() { _sounds.Clear(); }

        // ------------------------------------------------------------------ Radio (AudioEngine.startRadio)
        static AudioClip _synthVoice;

        /// <summary>Voz sintetizada de reserva: sierra ~130 Hz con vibrato, filtro de formante y "sílabas". Bucle de 10 s.</summary>
        static AudioClip SynthVoice
        {
            get
            {
                if (_synthVoice != null) return _synthVoice;
                const int sr = 22050;
                const float len = 10f;
                int n = (int)(sr * len);
                var data = new float[n];
                double phase = 0;
                float lp1 = 0, lp2 = 0;
                float aLow = 1f - Mathf.Exp(-2f * Mathf.PI * 1400f / sr);
                float aHigh = 1f - Mathf.Exp(-2f * Mathf.PI * 600f / sr);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / sr;
                    float f = 130f + 6f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
                    phase += f / sr;
                    phase -= System.Math.Floor(phase);
                    float saw = (float)(phase * 2.0 - 1.0);
                    lp1 += aLow * (saw - lp1);   // paso bajo
                    lp2 += aHigh * (lp1 - lp2);  // lp1 - lp2 = paso banda aproximado ~600-1400 Hz
                    float band = (lp1 - lp2) * 2.2f;
                    float syll = Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 3.2f * t));
                    data[i] = band * syll;
                }
                _synthVoice = AudioClip.Create("story_synth_voice", n, 1, sr, false);
                _synthVoice.SetData(data, 0);
                return _synthVoice;
            }
        }

        public class Radio
        {
            readonly StoryAudio _a;
            StorySound _static, _voice, _line;
            float _staticScale = 0.3f;

            internal Radio(StoryAudio a)
            {
                _a = a;
                _static = a.Play("Sfx/static", 0f, 1f, true);
                if (_static == null) _staticScale = 0f;
                _voice = a.Play(SynthVoice, 0f, 1f, true);
            }

            public void SetStatic(float level) { _static?.SetGain(Mathf.Max(0f, level) * _staticScale); }

            public void SetVoice(float level, float pitch)
            {
                if (_voice == null) return;
                _voice.SetGain(Mathf.Max(0f, level) * 0.16f);
                if (_voice.src != null) _voice.src.pitch = pitch / 130f;
            }

            public void PlayLine(AudioClip clip)
            {
                _line?.Stop();
                _line = _a.Play(clip, 1f, 1f, false, 0f, StoryBus.Voice);
            }

            public void Stop()
            {
                _static?.Stop(0.15f);
                _voice?.Stop(0.15f);
                _line?.Stop(0.15f);
            }
        }

        public Radio StartRadio() => new Radio(this);
    }
}
