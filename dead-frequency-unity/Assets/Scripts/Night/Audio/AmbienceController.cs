// Ambiente de la oficina (bucles de audio.json) y ayudantes estáticos para efectos de sonido.
// Equivale a AudioEngine.startOfficeAmbience / startBuzz / startGregorian / startMusicBox / play*() de la web.
// Además reacciona solo a la noche (como el cableado de NightScene.ts):
//  - apagón (NightDirector.OutageStage): golpe de "powerdown", se apagan los zumbidos, la caja de música de Kilo en la
//    puerta derecha y luego silencio (hasta entonces sigue la lluvia);
//  - fusible rearmado (fuse_on), generador a punto de reventar (sting);
//  - encender la luz y encontrarte a alguien en la puerta, o que alguien llegue a la puerta iluminada (sting);
//  - señales de la IA que NightGlue no suena: la risita de Kilo, el canto corto del Coro, el gregoriano y los golpes
//    metálicos del generador.
// Los grupos con variantes (step, bang, click...) eligen una al azar, igual que SoundBank.sfx().
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class AmbienceController : MonoBehaviour
    {
        public static AmbienceController Instance { get; private set; }

        [Header("Ambiente")]
        [Tooltip("Arranca el ambiente de la oficina (loop/ambience: lluvia desde dentro) al empezar.")]
        public bool playOnStart = true;
        [Range(0f, 1f)] public float ambienceVolume = 0.55f;
        public float ambienceFadeIn = 2f;

        [Header("Automático (desactivar si Office ya hace estos sonidos)")]
        [Tooltip("Zumbido de fluorescente (loop/buzz) + sfx/light_on mientras la luz de un pasillo está encendida. " +
                 "Se ignora si la oficina es OfficeController (ya tiene su propio zumbido).")]
        public bool autoLightBuzz = true;
        [Tooltip("Canto gregoriano del Coro (loop/coro_gregoriano) mientras está en la puerta izquierda.")]
        public bool autoCoroChant = true;
        [Tooltip("Apagón: powerdown, caja de música y silencio (NightDirector.OutageStage).")]
        public bool autoOutage = true;
        [Tooltip("Sting al encender una luz con alguien en la puerta, fuse_on al rearmar un fusible, etc.")]
        public bool autoStings = true;
        [Tooltip("Sonidos de señales de la IA que NightGlue no hace: risita, canto, gregoriano, golpes del generador.")]
        public bool autoCues = true;

        /// <summary>Grupos de efectos (igual que "sfx" en audio.json). Se elige uno al azar.</summary>
        static readonly Dictionary<string, string[]> SfxGroups = new Dictionary<string, string[]>
        {
            { "door_close", new[] { "sfx/door_close" } },
            { "door_open", new[] { "sfx/door_open" } },
            { "step", new[] { "sfx/step_A_0", "sfx/step_A_1", "sfx/step_A_2" } },
            { "bang", new[] { "sfx/bang_0", "sfx/bang_1", "sfx/bang_2" } },
            { "knock", new[] { "sfx/knock_0", "sfx/knock_1" } },
            { "scream", new[] { "sfx/scream" } },
            { "powerdown", new[] { "sfx/powerdown" } },
            { "sting", new[] { "sfx/sting" } },
            { "feedback", new[] { "sfx/feedback" } },
            { "incoming", new[] { "sfx/incoming" } },
            { "cam", new[] { "sfx/cam_0", "sfx/cam_1", "sfx/cam_2" } },
            { "glitch", new[] { "sfx/glitch_0", "sfx/glitch_1", "sfx/glitch_2", "sfx/glitch_3" } },
            { "click", new[] { "sfx/click_0", "sfx/click_1", "sfx/click_2", "sfx/click_3", "sfx/click_4" } },
            { "toggle", new[] { "sfx/toggle_0", "sfx/toggle_1" } },
            { "light_on", new[] { "sfx/light_on" } },
            { "jingle", new[] { "sfx/jingle" } },
            { "chime", new[] { "sfx/chime" } },
            { "coro_canto", new[] { "sfx/coro_canto" } },
            { "fuse_pop", new[] { "sfx/fuse_pop", "sfx/fuse_pop_1" } },
            { "fuse_on", new[] { "sfx/fuse_on" } },
        };

        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static readonly HashSet<string> missing = new HashSet<string>();

        readonly List<AudioSource> oneShots = new List<AudioSource>();
        readonly List<AudioSource> loops = new List<AudioSource>();
        AudioSource ambience;
        AudioSource buzzLeft, buzzRight, chant, musicBox;
        bool lightL, lightR, coroAtDoor, chantByCue;
        bool stingLightL, stingLightR;

        IAI hookedAI;
        AISystem hookedAISystem;
        PowerSystem hookedPower;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            NightDirector.OutageStage += OnOutageStage;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            NightDirector.OutageStage -= OnOutageStage;
            if (hookedAI != null) hookedAI.Moved -= OnMoved;
            if (hookedAISystem != null) hookedAISystem.Cue -= OnCue;
            if (hookedPower != null)
            {
                hookedPower.FuseRestored -= OnFuseRestored;
                hookedPower.Failing -= OnFailing;
            }
        }

        void Start()
        {
            if (playOnStart) StartAmbience();
        }

        void Hook()
        {
            if (hookedAI == null && Night.AI != null)
            {
                hookedAI = Night.AI;
                hookedAI.Moved += OnMoved;
                hookedAISystem = hookedAI as AISystem;
                if (hookedAISystem != null) hookedAISystem.Cue += OnCue;
            }
            if (hookedPower == null && Night.Power is PowerSystem p)
            {
                hookedPower = p;
                p.FuseRestored += OnFuseRestored;
                p.Failing += OnFailing;
            }
        }

        // Sonidos de inquietud sin relación con la IA: pasos detrás, un golpe lejano, la radio que susurra, dos notas
        // de la caja de música. Cada 35–90 s mientras se juega (nunca en los primeros 20 s ni durante el apagón).
        float nextDread = -1f;

        void UpdateDread()
        {
            var d = NightDirector.Instance;
            if (d == null || !d.Playing || Time.time - d.StartedAt < 20f) return;
            if (nextDread < 0f) { nextDread = Time.time + Random.Range(35f, 90f); return; }
            if (Time.time < nextDread) return;
            nextDread = Time.time + Random.Range(35f, 90f);
            float pan = Random.value < 0.5f ? -0.9f : 0.9f;
            switch (Random.Range(0, 4))
            {
                case 0: PlayFootsteps(pan, 0.18f, 2); break;                                      // alguien cerca... y nadie
                case 1: PlayOneShot("sfx/metal_hit_" + Random.Range(0, 3), 0.18f, 0.92f + Random.value * 0.14f, pan); break;   // golpe en otra sala
                case 2: PlayOneShot("glitch", 0.25f, 0.6f, pan); break;                             // la radio susurra
                default: PlayOneShot("sfx/caja_lejos", 0.12f, 0.5f + Random.value * 0.1f, pan); break;   // la caja de Kila, lejos
            }
        }

        // Truenos (31-12, sonidos de fran): fuera del bucle de lluvia, a ratos al azar, para que no caigan siempre a la misma
        // hora. El 0 es el que cae cerca (uno de cada cuatro); los otros dos son lejanos y no se repiten seguidos.
        float nextThunder = -1f;
        int lastThunder = -1;

        void UpdateThunder()
        {
            var d = NightDirector.Instance;
            if (ambience == null || d == null || !d.Playing) return;
            if (nextThunder < 0f) { nextThunder = Time.time + Random.Range(20f, 60f); return; }
            if (Time.time < nextThunder) return;
            nextThunder = Time.time + Random.Range(50f, 130f);
            int k = Random.value < 0.25f ? 0 : Random.Range(1, 3);
            if (k == lastThunder) k = k == 1 ? 2 : 1;
            lastThunder = k;
            PlayOneShot("sfx/trueno_" + k, Random.Range(0.2f, 0.3f), Random.Range(0.88f, 1.06f), Random.Range(-0.5f, 0.5f));
        }

        void Update()
        {
            Hook();
            UpdateDread();
            UpdateThunder();
            IOffice office = Night.Office;
            // OfficeController ya tiene su zumbido y su light_on: no los duplicamos.
            if (autoLightBuzz && office != null && !(office is OfficeController))
            {
                UpdateBuzz(office.LightOn(Side.Left), ref lightL, ref buzzLeft, -0.85f);
                UpdateBuzz(office.LightOn(Side.Right), ref lightR, ref buzzRight, 0.85f);
            }
            if (autoStings && office != null)
            {
                StingOnLight(office.LightOn(Side.Left), ref stingLightL, Side.Left);
                StingOnLight(office.LightOn(Side.Right), ref stingLightR, Side.Right);
            }
            IAI ai = Night.AI;
            if (autoCoroChant && !chantByCue && ai != null)
            {
                bool at = IsActive(ai, CharId.Coro) && ai.AtDoor(CharId.Coro, Side.Left);
                if (at != coroAtDoor) SetChant(at);
            }
        }

        static bool IsActive(IAI ai, CharId c)
        {
            var list = ai.Active;
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++) if (list[i] == c) return true;
            return false;
        }

        static bool AnyoneAt(Side side)
        {
            IAI ai = Night.AI;
            if (ai == null || ai.Active == null) return false;
            foreach (CharId c in ai.Active) if (ai.AtDoor(c, side)) return true;
            return false;
        }

        void UpdateBuzz(bool on, ref bool state, ref AudioSource src, float pan)
        {
            if (on == state) return;
            state = on;
            if (on)
            {
                PlayOneShot("sfx/light_on", 0.5f, 1f, pan);
                src = StartLoop("loop/buzz", 0.16f, 0.05f, pan);
            }
            else
            {
                StopLoop(src, 0.05f);
                src = null;
            }
        }

        /// <summary>Encender la luz y encontrarte a alguien: golpe de tensión (NightScene 'light:changed').</summary>
        void StingOnLight(bool on, ref bool state, Side side)
        {
            if (on == state) return;
            state = on;
            if (on && AnyoneAt(side)) PlaySting();
        }

        /// <summary>Alguien llega a una puerta con la luz encendida (NightScene 'ai:moved').</summary>
        void OnMoved(CharId c, string from, string to)
        {
            if (!autoStings) return;
            IOffice office = Night.Office;
            if (office == null) return;
            Side? side = to == NightData.PuertaIzq ? Side.Left : to == NightData.PuertaDer ? Side.Right : (Side?)null;
            if (side.HasValue && office.LightOn(side.Value)) PlaySting();
        }

        void OnFuseRestored(Fuse f) { if (autoStings) PlayFuseOn(); }
        void OnFailing(float seconds) { if (autoStings) PlaySting(); }

        void SetChant(bool on)
        {
            if (on == coroAtDoor) return;
            coroAtDoor = on;
            if (on) chant = StartLoop("loop/coro_gregoriano", 0.85f, 1.2f, -0.72f);
            else { StopLoop(chant, 0.8f); chant = null; }
        }

        static float DoorPan(Side s) => s == Side.Left ? -0.85f : 0.85f;

        void OnCue(CharId c, string kind, Side side)
        {
            if (!autoCues) return;
            switch (kind)
            {
                case "giggle":
                    // La risita de Kilo (su susurro por defecto) por el lado de la puerta.
                    PlayVoice(Load("voice/w_mascota_default"), DoorPan(side) * 0.9f);
                    break;
                case "chant":
                    PlayChant(DoorPan(side) * 0.9f);
                    break;
                case "gregorian_start":
                    if (!autoCoroChant) break;
                    chantByCue = true;
                    SetChant(true);
                    break;
                case "gregorian_stop":
                    chantByCue = true;
                    SetChant(false);
                    break;
                // "clang" lo suena NightGlue con PlayOneShot("clang"), que aquí se traduce a PlayClang.
            }
        }

        void OnOutageStage(string stage)
        {
            if (!autoOutage) return;
            switch (stage)
            {
                case "dark":
                    PlayPowerDown();   // la lluvia de fuera sigue: no depende de la luz (31-12)
                    StopLoop(buzzLeft, 0.05f);
                    StopLoop(buzzRight, 0.05f);
                    buzzLeft = buzzRight = null;
                    lightL = lightR = false;
                    SetChant(false);
                    break;
                case "music":
                    // La sintonía de Kilo en la caja de música, desde la puerta derecha.
                    if (musicBox == null) musicBox = StartMusicBox(0.7f);
                    break;
                case "silence":
                    StopLoop(musicBox, 0.3f);
                    musicBox = null;
                    StopAmbience(2f);
                    break;
            }
        }

        // ------------------------------------------------------------------ API de bucles

        /// <summary>Ambiente de la oficina (loop/ambience: lluvia oída desde dentro), con fundido de entrada.</summary>
        public void StartAmbience()
        {
            if (ambience != null) return;
            ambience = StartLoop("loop/ambience", ambienceVolume, ambienceFadeIn, 0f);
        }

        public void StopAmbience(float fade = 1f)
        {
            StopLoop(ambience, fade);
            ambience = null;
        }

        /// <summary>Caja de música (apagón). Devuelve la fuente para pararla con StopLoop.</summary>
        public AudioSource StartMusicBox(float pan = -0.6f)
        {
            return StartLoop("loop/musicbox", 0.8f * 0.9f, 0.05f, pan);
        }

        /// <summary>Canto gregoriano del Coro en bucle (startGregorian). Devuelve la fuente para pararla con StopLoop.</summary>
        public AudioSource StartGregorian(float pan = -0.8f)
        {
            return StartLoop("loop/coro_gregoriano", 0.85f, 1.2f, pan);
        }

        /// <summary>Arranca un bucle 2D (ruta en Resources/Audio sin extensión) con fundido de entrada.</summary>
        public AudioSource StartLoop(string path, float volume, float fadeIn = 0.5f, float pan = 0f)
        {
            AudioClip clip = Load(path);
            if (clip == null) return null;
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.panStereo = Mathf.Clamp(pan, -1f, 1f);
            src.volume = fadeIn > 0f ? 0f : volume;
            src.Play();
            loops.Add(src);
            if (fadeIn > 0f) StartCoroutine(Fade(src, volume, fadeIn, false));
            return src;
        }

        /// <summary>Para un bucle con fundido de salida y destruye su fuente.</summary>
        public void StopLoop(AudioSource src, float fade = 0.5f)
        {
            if (src == null) return;
            loops.Remove(src);
            if (!isActiveAndEnabled || fade <= 0f) { Destroy(src); return; }
            StartCoroutine(Fade(src, 0f, fade, true));
        }

        /// <summary>Funde y para todos los bucles (fin de la noche).</summary>
        public void FadeOutAll(float fade = 1.5f)
        {
            var copy = new List<AudioSource>(loops);
            foreach (var s in copy) StopLoop(s, fade);
            ambience = buzzLeft = buzzRight = chant = musicBox = null;
            lightL = lightR = coroAtDoor = false;
            autoLightBuzz = false;
            autoCoroChant = false;
            autoOutage = false;
            autoStings = false;
            autoCues = false;
        }

        IEnumerator Fade(AudioSource src, float to, float time, bool destroyAtEnd)
        {
            float from = src != null ? src.volume : 0f;
            float t = 0f;
            while (src != null && t < time)
            {
                t += Time.unscaledDeltaTime;
                src.volume = Mathf.Lerp(from, to, t / time);
                yield return null;
            }
            if (src != null)
            {
                src.volume = to;
                if (destroyAtEnd) Destroy(src);
            }
        }

        // ------------------------------------------------------------------ API estática de efectos

        /// <summary>Carga (con caché) un clip de Resources/Audio, p. ej. "sfx/scream".</summary>
        public static AudioClip Load(string path)
        {
            AudioClip c;
            if (cache.TryGetValue(path, out c) && c != null) return c;
            c = Night.Clip(path);
            if (c == null && missing.Add(path)) Debug.LogWarning("[audio] No existe Resources/Audio/" + path);
            cache[path] = c;
            return c;
        }

        /// <summary>Clip al azar de un grupo de audio.json ("step", "bang"...), o la ruta tal cual.</summary>
        public static AudioClip Variant(string nameOrPath)
        {
            string[] group;
            if (SfxGroups.TryGetValue(nameOrPath, out group)) nameOrPath = group[Random.Range(0, group.Length)];
            return Load(nameOrPath);
        }

        /// <summary>
        /// Reproduce un sonido suelto 2D. `path` puede ser una ruta ("sfx/door_close") o un grupo de audio.json
        /// ("click", "bang"...), en cuyo caso se elige una variante al azar. Crea el controlador si no hay ninguno.
        /// "clang" (golpes metálicos del generador) se traduce a PlayClang.
        /// </summary>
        public static AudioSource PlayOneShot(string path, float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            if (path == "clang") { PlayClang(pan); return null; }
            AudioClip clip = Variant(path);
            if (clip == null) return null;
            return Ensure().PlayClip(clip, volume, pitch, pan);
        }

        /// <summary>Reproduce un clip ya cargado. Devuelve la fuente por si hay que pararla.</summary>
        public static AudioSource PlayClipOneShot(AudioClip clip, float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            if (clip == null) return null;
            return Ensure().PlayClip(clip, volume, pitch, pan);
        }

        /// <summary>Voz grabada por el altavoz (playVoice: ganancia 1.1 en el canal de voces, × GameSettings.Voices).</summary>
        public static AudioSource PlayVoice(AudioClip clip, float pan = 0f)
        {
            if (clip == null) return null;
            return Ensure().PlayClip(clip, 1.1f * GameSettings.Voices, 1f, pan);
        }

        /// <summary>Efecto con retardo (pasos, golpes en tanda).</summary>
        public static void PlayDelayed(string nameOrPath, float volume, float pitch, float pan, float delay)
        {
            if (delay <= 0f) { PlayOneShot(nameOrPath, volume, pitch, pan); return; }
            AmbienceController a = Ensure();
            a.StartCoroutine(a.DelayedRoutine(nameOrPath, volume, pitch, pan, delay));
        }

        IEnumerator DelayedRoutine(string nameOrPath, float volume, float pitch, float pan, float delay)
        {
            yield return new WaitForSeconds(delay);
            PlayOneShot(nameOrPath, volume, pitch, pan);
        }

        static AmbienceController Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AmbienceController (auto)");
            var a = go.AddComponent<AmbienceController>();
            a.playOnStart = false;
            a.autoLightBuzz = false;
            a.autoCoroChant = false;
            a.autoOutage = false;
            a.autoStings = false;
            a.autoCues = false;
            return a;
        }

        AudioSource PlayClip(AudioClip clip, float volume, float pitch, float pan)
        {
            AudioSource src = null;
            for (int i = 0; i < oneShots.Count; i++)
            {
                if (oneShots[i] != null && !oneShots[i].isPlaying) { src = oneShots[i]; break; }
            }
            if (src == null)
            {
                src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                oneShots.Add(src);
            }
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = pitch;
            src.panStereo = Mathf.Clamp(pan, -1f, 1f);
            src.Play();
            return src;
        }

        // ------------------------------------------------------------------ Equivalentes de AudioEngine.play*()

        /// <summary>Clic de interfaz como AudioEngine.playClick: pitch &lt; 0.9 usa "toggle", si no "click".</summary>
        public static void PlayClick(float pitch = 1f)
        {
            // (03-12-2026) Pedido de fran: el sonido de tecla solo suena al abrir las cámaras (PlayKeyClick desde
            // OfficeController.SetTablet). El resto de clics de la interfaz (botones, radio, libreta, cintas) van en silencio.
        }

        /// <summary>El sonido de tecla del teclado de cámaras: solo al abrir el monitor de CCTV.</summary>
        /// <summary>Clics de tecla (sfx/click_N): en la noche solo suenan al abrir las cámaras (03-12-2026).</summary>
        public static bool IsKeyClick(string id) => id != null && id.StartsWith("sfx/click", System.StringComparison.OrdinalIgnoreCase);

        public static void PlayKeyClick()
        {
            PlayOneShot("click", 0.6f, 1f);
        }

        /// <summary>Pasos pesados: la mitad de pisadas por tanda, separadas 0,42-0,5 s (playFootsteps).</summary>
        public static void PlayFootsteps(float pan, float volume, int steps = 3)
        {
            steps = Mathf.Max(1, Mathf.CeilToInt(steps / 2f));
            float t = 0f;
            for (int i = 0; i < steps; i++)
            {
                PlayDelayed("step", volume * 0.9f, 0.92f + Random.value * 0.16f, pan, t);
                t += 0.42f + Random.value * 0.08f;
            }
        }

        /// <summary>Tres golpes contra la persiana (playBang).</summary>
        public static void PlayBang(float pan)
        {
            for (int i = 0; i < 3; i++) PlayDelayed("bang", 1f, 0.95f + Random.value * 0.1f, pan, i * 0.26f);
        }

        /// <summary>El Locutor llamando a la persiana cerrada (playKnock).</summary>
        public static void PlayKnock(float pan)
        {
            PlayOneShot("knock", 1f, 0.96f + Random.value * 0.08f, pan);
        }

        /// <summary>Golpes metálicos lejanos: el Coro destrozando el generador (playClang).</summary>
        public static void PlayClang(float pan = 0f)
        {
            for (int i = 0; i < 2; i++) PlayDelayed("bang", 0.35f, 0.62f + Random.value * 0.08f, pan, i * 0.4f);
        }

        /// <summary>Canto corto del Coro al llegar a la puerta (playChant).</summary>
        public static void PlayChant(float pan = 0f) { PlayOneShot("coro_canto", 1f, 1f, pan); }
        public static void PlaySting() { PlayOneShot("sting", 0.8f); }
        public static void PlayGlitch() { PlayOneShot("glitch", 0.6f, 0.8f + Random.value * 0.4f); }
        public static void PlayIncoming() { PlayOneShot("incoming", 0.6f); }
        public static void PlayChime() { PlayOneShot("chime", 0.9f); }
        public static void PlayFeedback() { PlayOneShot("feedback", 0.55f); }
        public static void PlayJingle() { PlayOneShot("jingle", 0.8f); }
        public static void PlayFusePop() { PlayOneShot("fuse_pop", 0.9f); }
        static AudioSource fuseOnSrc;
        /// <summary>Fusible rearmado. Su zumbido dura 5 s: si se rearma otro seguido, la cola del anterior se corta bajo el golpe nuevo.</summary>
        public static void PlayFuseOn()
        {
            if (fuseOnSrc != null && fuseOnSrc.isPlaying && fuseOnSrc.clip == Load("sfx/fuse_on")) fuseOnSrc.Stop();
            fuseOnSrc = PlayOneShot("fuse_on", 0.8f);
        }
        public static void PlayPowerDown() { PlayOneShot("powerdown", 0.9f); }
        public static void PlayScream() { PlayOneShot("scream", 1f); }
        public static void PlayCamSwitch() { PlayOneShot("cam", 0.5f, 0.95f + Random.value * 0.1f); }
        public static void PlayDoor(bool closing, float pan) { PlayOneShot(closing ? "door_close" : "door_open", 0.9f, 1f, pan); }

        /// <summary>Ráfaga de estática que se apaga en `duration` s (playStatic: interferencias, game over).</summary>
        public static void PlayStatic(float duration, float volume = 0.25f)
        {
            AmbienceController a = Ensure();
            AudioSource s = a.StartLoop("loop/static", Mathf.Clamp01(volume * 1.4f), 0f);
            if (s == null) return;
            s.pitch = 0.8f + Random.value * 0.4f;
            if (s.clip != null) s.time = Random.value * Mathf.Min(3f, s.clip.length * 0.9f);
            a.StopLoop(s, duration);
        }
    }
}
