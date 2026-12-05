// Audio del menú principal: música en bucle con medidor de golpes (flujo espectral), voces de los
// animatrónicos, estática de la radio y clics. Respeta GameSettings (Master va por AudioListener.volume;
// música * Music; voces * Voices).
using UnityEngine;

namespace DeadFrequency
{
    public class MenuAudio : MonoBehaviour
    {
        const string MusicPath = "Menu/menu_arpeggio";
        const string VoicePath = "Menu/Voices/";
        const string SfxPath = "Menu/Sfx/";

        AudioSource music, voice, preview, staticSrc;
        readonly AudioSource[] clicks = new AudioSource[4];
        int clickNext;
        AudioClip[] clickClips, toggleClips;

        float musicFade;          // 0..1 (fundido de entrada de 1,5 s / salida de 0,6 s)
        bool musicStopping;
        float staticTarget = 0.04f, staticLevel;
        float voiceGain = 1f, previewGain = 1f;

        // Flujo espectral (port de AudioEngine.musicLevel).
        const int FFT = 1024;
        readonly float[] spec = new float[FFT];
        float[] smooth, prev;
        bool havePrev;

        void Awake()
        {
            music = NewSource(true);
            voice = NewSource(false);
            preview = NewSource(false);
            staticSrc = NewSource(true);
            for (int i = 0; i < clicks.Length; i++) clicks[i] = NewSource(false);

            var clip = Resources.Load<AudioClip>(MusicPath);
            if (clip != null)
            {
                music.clip = clip;
                music.volume = 0f;
                music.Play();
            }
            var st = Resources.Load<AudioClip>(SfxPath + "static");
            if (st != null) { staticSrc.clip = st; staticSrc.volume = 0f; staticSrc.Play(); }

            clickClips = LoadSet("click_", 5);
            toggleClips = LoadSet("toggle_", 2);

            GameSettings.Changed += ApplyVolumes;
        }

        void OnDestroy() { GameSettings.Changed -= ApplyVolumes; }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        static AudioClip[] LoadSet(string prefix, int n)
        {
            var list = new System.Collections.Generic.List<AudioClip>();
            for (int i = 0; i < n; i++)
            {
                var c = Resources.Load<AudioClip>(SfxPath + prefix + i);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        void ApplyVolumes()
        {
            music.volume = musicFade * GameSettings.Music;
            voice.volume = voiceGain * GameSettings.Voices;
            preview.volume = previewGain * GameSettings.Voices;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            musicFade = musicStopping ? Mathf.Max(0f, musicFade - dt / 0.6f) : Mathf.Min(1f, musicFade + dt / 1.5f);
            if (musicStopping && musicFade <= 0f && music.isPlaying) music.Stop();
            // setTargetAtTime con constante 0,05 s.
            staticLevel += (staticTarget - staticLevel) * (1f - Mathf.Exp(-dt / 0.05f));
            staticSrc.volume = Mathf.Max(0f, staticLevel) * 0.3f;
            ApplyVolumes();
        }

        // ------------------------------------------------------------------ API para el menú

        /// <summary>Nivel de estática de la radio (0..1), como RadioVoice.setStatic.</summary>
        public void SetStatic(float level) { staticTarget = level; }

        public void StopAll()
        {
            musicStopping = true;
            voice.Stop();
            preview.Stop();
            staticSrc.Stop();
        }

        /// <summary>Clic de interfaz (pitch &lt; 0,9 usa el sonido de "toggle"), como AudioEngine.playClick.</summary>
        public void Click(float pitch = 1f)
        {
            var set = pitch < 0.9f && toggleClips.Length > 0 ? toggleClips : clickClips;
            if (set.Length == 0) return;
            var s = clicks[clickNext];
            clickNext = (clickNext + 1) % clicks.Length;
            s.pitch = 0.85f + pitch * 0.15f;
            s.volume = 0.6f;
            s.clip = set[Random.Range(0, set.Length)];
            s.Play();
        }

        public AudioClip LoadVoice(string id)
        {
            var c = Resources.Load<AudioClip>(VoicePath + id);
            if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            return c;
        }

        /// <summary>Reproduce una frase con panorama (-1..1). Devuelve su duración (0 si no hay audio).</summary>
        public float PlayVoice(AudioClip c, float pan)
        {
            if (c == null) return 0f;
            voice.Stop();
            voice.clip = c;
            voice.panStereo = pan;
            voiceGain = 1f; // la web usa 1,1 sobre el bus de voces; AudioSource no pasa de 1
            ApplyVolumes();
            voice.Play();
            return c.length;
        }

        public void StopVoice() => voice.Stop();

        /// <summary>Muestra de voz al tocar el volumen de voces en Ajustes.</summary>
        public void PlayPreview(AudioClip c, float pan)
        {
            if (c == null) return;
            preview.Stop();
            preview.clip = c;
            preview.panStereo = pan;
            ApplyVolumes();
            preview.Play();
        }

        /// <summary>
        /// Golpes de la música: flujo espectral (cuánto "aparece" de nuevo en 40-3400 Hz) en escala 0..1.
        /// Como en la web, se mide antes del volumen (se compensa el volumen del AudioSource).
        /// </summary>
        public float MusicLevel()
        {
            if (music.clip == null || !music.isPlaying) return 0f;
            music.GetSpectrumData(spec, 0, FFTWindow.BlackmanHarris);
            float binHz = AudioSettings.outputSampleRate * 0.5f / FFT;
            int lo = Mathf.Max(1, Mathf.FloorToInt(40f / binHz));
            int hi = Mathf.Min(FFT - 1, Mathf.CeilToInt(3400f / binHz));
            if (smooth == null) { smooth = new float[FFT]; prev = new float[FFT]; }
            float vol = Mathf.Max(1e-3f, music.volume);
            float s = 0f;
            for (int i = lo; i < hi; i++)
            {
                // smoothingTimeConstant 0,15 y escala de decibelios -80..-15 del AnalyserNode de la web.
                float mag = spec[i] / vol;
                smooth[i] = 0.15f * smooth[i] + 0.85f * mag;
                float db = 20f * Mathf.Log10(smooth[i] + 1e-9f);
                float b = Mathf.Clamp01((db + 80f) / 65f);
                if (havePrev) s += Mathf.Max(0f, b - prev[i]);
                prev[i] = b;
            }
            havePrev = true;
            if (music.volume <= 1e-3f) return 0f; // en silencio no hay nada que medir
            return s / Mathf.Max(1, hi - lo - 1);
        }
    }
}
