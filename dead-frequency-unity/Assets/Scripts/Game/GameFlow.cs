// Contrato común del juego completo en Unity (port de Game.ts, Progression.ts y Settings.ts de la web).
// Lo usan: menú, intro, interludios, noche y paseo. NO cambiar firmas sin avisar a todos los módulos.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    /// <summary>Partida guardada (mismo formato que la web: deadfrequency.save.v1).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int currentNight = 1;
        public int highestNight = 1;
        public bool completed;
        public List<string> flags = new List<string>();
    }

    /// <summary>Volúmenes del jugador (0..1). Master se aplica a AudioListener.volume;
    /// música y voces las aplica cada AudioSource que las use (multiplicando por GameSettings.Music/Voices).</summary>
    public static class GameSettings
    {
        const string Key = "deadfrequency.settings.v1";
        public static float Master = 0.8f, Music = 0.7f, Voices = 1f;
        /// <summary>Brillo 0..1 (0,5 = el del juego). Lo aplica DFBrightness (HDRP) como post-exposure = log2(BrightnessFactor) en todas las cámaras.</summary>
        public static float Brightness = 0.5f;
        public static event Action Changed;

        /// <summary>Factor de exposición del brillo: 0 → ×0,5 · 0,5 → ×1 · 1 → ×2.</summary>
        public static float BrightnessFactor => Mathf.Pow(2f, (Brightness - 0.5f) * 2f);

        /// <summary>Pantalla completa (la recuerda Unity entre partidas; aquí solo se cambia).</summary>
        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set
            {
                if (value == Screen.fullScreen) return;
                if (value) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                Changed?.Invoke();
            }
        }

        /// <summary>Ajustes que son interruptores (sí/no) en vez de barra.</summary>
        public static bool IsToggle(string key) => key == "fullscreen";
        public static void Toggle(string key) { if (key == "fullscreen") Fullscreen = !Fullscreen; }

        [Serializable] class Raw { public float master = 0.8f, music = 0.7f, voices = 1f, brightness = 0.5f; }

        public static void Load()
        {
            try
            {
                var s = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(s))
                {
                    var r = JsonUtility.FromJson<Raw>(s);
                    Master = Mathf.Clamp01(r.master); Music = Mathf.Clamp01(r.music); Voices = Mathf.Clamp01(r.voices);
                    Brightness = s.Contains("brightness") ? Mathf.Clamp01(r.brightness) : 0.5f;
                }
            }
            catch { /* valores por defecto */ }
            Apply();
        }

        /// <summary>key: "master" | "music" | "voices". Redondea a pasos de 5 % como la web.</summary>
        public static void Set(string key, float v)
        {
            v = Mathf.Round(Mathf.Clamp01(v) * 20f) / 20f;
            if (IsToggle(key)) { if ((v >= 0.5f) != Get(key) >= 0.5f) Toggle(key); return; }
            if (key == "master") Master = v; else if (key == "music") Music = v; else if (key == "voices") Voices = v;
            else if (key == "brightness") Brightness = v;
            if (!Input.Virtual) PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Raw { master = Master, music = Music, voices = Voices, brightness = Brightness }));
            PlayerPrefs.Save();
            Apply();
        }

        public static float Get(string key) => key == "master" ? Master : key == "music" ? Music : key == "brightness" ? Brightness
            : key == "fullscreen" ? (Fullscreen ? 1f : 0f) : Voices;

        static void Apply()
        {
            AudioListener.volume = DFTestMute.Mudo ? 0f : Master;   // pruebas automáticas en silencio (03-12-2026)
            Changed?.Invoke();
        }
    }

    /// <summary>Flujo de la partida: menú → intro/interludio → noche → interludio → … → final → menú.</summary>
    public static class Flow
    {
        // Nombres de escena (todas en Build Settings; las monta el editor).
        public const string MenuScene = "Menu";
        public const string IntroScene = "Intro";
        public const string InterludeScene = "Interlude";
        public const string NightScene = "Noche";
        public const string WalkScene = "Paseo";
        /// <summary>Sótano (2º mapa) con El Oyente: de momento solo como «PRUEBA: SÓTANO» en el menú (04-12-2026).</summary>
        public const string CellarScene = "Sotano";
        /// <summary>Entorno de pruebas de El Oyente (04-12-2026): «PRUEBA: OYENTE» en el menú, temporal.</summary>
        public const string OyenteTestScene = "SotanoPrueba";

        /// <summary>Última noche. Desde el 02-12-2026 es la 10 (DEAD FREQUENCY): al ganarla sale el final («El sótano» o
        /// «El fémur», EndingId). Las partidas que acabaron en la 9 con la beta pasan solas a la 10 al leerlas (Read).</summary>
        public const int LastNight = 10;
        const string SaveKey = "deadfrequency.save.v1";

        static SaveData _save;
        static bool _hadSaveOnBoot, _booted;

        /// <summary>True cuando el juego arrancó por el flujo (menú). Si una escena se abre suelta en pruebas, es false.</summary>
        public static bool Active { get; private set; }

        public static SaveData Save { get { Boot(); return _save; } }
        public static int CurrentNight => Save.currentNight;
        public static bool CanContinue { get { Boot(); return _hadSaveOnBoot && (_save.currentNight > 1 || _save.completed); } }

        /// <summary>Interludio que debe mostrar la escena Interlude (id de NarrativeData: "after1", "ending_good"...).</summary>
        public static string PendingInterlude { get; private set; }
        /// <summary>Qué hacer al terminar el interludio pendiente.</summary>
        static Action _afterInterlude;

        /// <summary>FPS con tope de 60 (antes 30; el usuario pidió 50 o al menos 40). Las pruebas automáticas (-dfshot) van sin límite.</summary>
        static void MuteAll()
        {
            AudioListener.volume = 0f;
            AudioListener.pause = true;
            foreach (var s in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) s.Stop();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LockFrameRate()
        {
            // Al cerrar, el apagado tarda y el mezclador repite su último bloque en bucle: silencio en cuanto se pide salir.
            Application.wantsToQuit += () => { MuteAll(); return true; };
            Application.quitting += MuteAll;
            SceneManager.sceneLoaded += MikelPaseo.SceneLoaded;
            PeliculasTest.Boot();
            // Sin VSync siempre: con un monitor virtual (p. ej. Meta Virtual Monitor) la sincronía puede colgarse de su
            // refresco y dejar el juego a ~7 fps aunque CPU y GPU vayan sobradas.
            QualitySettings.vSyncCount = 0;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dfshot") >= 0) return;
            // El límite de fps y la sincronía los pone DFGraphics (pausa → Gráficos).
            // Unity recuerda la última resolución: si quedó en vertical (capturas de prueba), vuelve a panorámica.
            if (Screen.height > Screen.width)
            {
                var d = Screen.currentResolution;
                int w = Mathf.Max(d.width, d.height), h = Mathf.Min(d.width, d.height);
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
        }

        public static void Boot()
        {
            if (_booted) return;
            _booted = true;
            GameSettings.Load();
            _save = Read();
            _hadSaveOnBoot = _save != null;
            if (_save == null) _save = new SaveData();
        }

        // ------------------------------------------------------------------ Navegación
        public static void GoToMenu() { Active = true; Time.timeScale = 1f; LoadingScreen.DropPreload(); SceneManager.LoadScene(MenuScene); }

        public static void NewGame()
        {
            Boot();
            Active = true;
            _save = new SaveData();
            _hadSaveOnBoot = true;
            Write();
            StartNightWithStory();
        }

        public static void Continue() { Boot(); Active = true; StartNightWithStory(); }

        /// <summary>Narrativa previa (noche 1: intro en vídeo; noche n: "after{n-1}") y luego la noche.</summary>
        public static void StartNightWithStory()
        {
            Active = true;
            int n = CurrentNight;
            if (n == 1) { SceneManager.LoadScene(IntroScene); return; }
            ShowInterlude("after" + (n - 1), StartNight);
        }

        /// <summary>Carga la escena de la noche; NightDirector lee Flow.CurrentNight si Flow.Active.</summary>
        // Las noches 3 (el archivo: ArchivoNight) y 5 (EN DIRECTO: DirectoNight) son minijuegos en 3D sobre la escena del paseo.
        public static bool IsWalkNight(int n) => n == 3 || n == 6 || n == 7 || n == 8 || n == 9;   // 04-12: la 7 pasa al transmisor (AntenaNight en modo noche 7, con el ordenador)
        //   // 3D: 3 archivo (ArchivoNight) · 6 sala de control (ControlNight) · 8 sala de control del Estudio A (SalaControlNight) · 9 transmisor (AntenaNight), 02-12-2026. La noche 5 en 3D (DirectoNight) quedó aparcada el 30-11.
        public static void StartNight() { Active = true; Time.timeScale = 1f; LoadingScreen.Go(IsWalkNight(CurrentNight) ? WalkScene : NightScene, "NOCHE " + CurrentNight); }   // 1.2: con pantalla de carga

        /// <summary>Fin de la intro: el jugador empieza en el vestíbulo y va andando a la oficina (LlegadaOficina); al entrar, StartNight.</summary>
        public static void StartArrival()
        {
            if (IsWalkNight(CurrentNight) || !Application.CanStreamedLevelBeLoaded(WalkScene)) { StartNight(); return; }
            Active = true; Time.timeScale = 1f;
            SceneManager.sceneLoaded -= ArrivalLoaded; SceneManager.sceneLoaded += ArrivalLoaded;
            LoadingScreen.Go(WalkScene, "");   // sin carátula: del negro de la película al vestíbulo
        }

        /// <summary>Lo llaman la intro y los vídeos al empezar (30-12, fran): la escena que viene después se carga de fondo mientras se ven.</summary>
        public static void PreloadAfterIntro()
        {
            if (Active) LoadingScreen.Preload(IsWalkNight(CurrentNight) || Application.CanStreamedLevelBeLoaded(WalkScene) ? WalkScene : NightScene);
        }
        public static void PreloadAfterInterlude()
        {
            if (Active && _afterInterlude == (Action)StartNight) LoadingScreen.Preload(IsWalkNight(CurrentNight) ? WalkScene : NightScene);
        }

        static void ArrivalLoaded(Scene s, LoadSceneMode m)
        {
            SceneManager.sceneLoaded -= ArrivalLoaded;
            if (s.name == WalkScene) new GameObject("LlegadaOficina").AddComponent<LlegadaOficina>();
        }

        /// <summary>Muestra un interludio (si no existe ese id, salta directamente a <paramref name="then"/>).</summary>
        public static void ShowInterlude(string id, Action then)
        {
            Active = true;
            if (!NarrativeExists(id)) { then?.Invoke(); return; }
            PendingInterlude = id;
            _afterInterlude = then;
            SceneManager.LoadScene(InterludeScene);
        }

        /// <summary>Lo llama la escena Interlude (y la Intro) al terminar.</summary>
        public static void InterludeFinished()
        {
            var a = _afterInterlude;
            _afterInterlude = null;
            PendingInterlude = null;
            if (a != null) a(); else StartNight();
        }

        /// <summary>Lo llama la noche al llegar a las 6 AM y tras la pantalla de victoria.</summary>
        public static void NightWon()
        {
            CompleteCurrentNight();
            if (Save.completed)
            {
                ShowInterlude(LastNight < 10 ? "beta_end" : EndingId(), () => { MenuController.ShowCreditsOnOpen = true; GoToMenu(); });   // créditos al acabar (04-12-2026)
                return;
            }
            StartNightWithStory();
        }

        /// <summary>Tras morir: repetir la noche (comportamiento por defecto de la web).</summary>
        public static void RetryNight() => StartNight();

        // ------------------------------------------------------------------ Progresión
        /// <summary>Solo para pruebas: pone esa noche en memoria, sin guardar.</summary>
        public static void TestNight(int n) { Boot(); Active = true; _save = new SaveData { currentNight = n, highestNight = n }; }

        public static void SelectNight(int n)
        {
            if (n < 1 || n > Save.highestNight) return;
            _save.currentNight = n;
            Write();
        }

        public static void CompleteCurrentNight()
        {
            if (Save.currentNight >= LastNight) { _save.completed = true; _save.highestNight = LastNight; }
            else { _save.currentNight++; _save.highestNight = Mathf.Max(_save.highestNight, _save.currentNight); }
            Write();
        }

        public static void SetFlag(string f) { if (!Save.flags.Contains(f)) { _save.flags.Add(f); Write(); } }
        public static bool HasFlag(string f) => Save.flags.Contains(f);

        /// <summary>Final: con las tres frecuencias del Coro (noches 7-9) el panel del Estudio A abre la puerta y la
        /// trampilla del sótano («El sótano»); sin ellas hay que forzar la salida («El fémur»).</summary>
        public static string EndingId()
        {
            // (02-12-2026) Además de haber oído al Coro, hay que haberlo apuntado en la libreta, en orden (612, 873, 1404).
            bool heard = HasFlag("coro_baja") && HasFlag("coro_media") && HasFlag("coro_alta");
            // 04-12 (noche 7 nueva): si te quedaste con los papeles del falso R. (el informe de que no hay sótano, o dos
            // documentos falsos), Mikel no busca la trampilla: el final es «El fémur» aunque tengas los códigos.
            if (FellForFakeR()) return "ending_bad";
            return EndingFor(heard, CodeNotebook.HasCodesInOrder(CodeNotebook.Text));
        }

        /// <summary>¿Se quedó con los documentos del falso R. en la noche 7?</summary>
        public static bool FellForFakeR()
        {
            if (HasFlag("n8_planos")) return false;   // (31-12-2026) en la noche 8 Mikel ve los planos de verdad: ya sabe que hay sótano
            int fakes = 0;
            for (int k = 0; k < 3; k++) if (HasFlag("n7_doc" + k + "_falso")) fakes++;
            return fakes >= 2 || (HasFlag("n7_sin_sotano") && !HasFlag("n7_doc1_real"));
        }

        /// <summary>El final: con las tres frecuencias oídas y apuntadas en orden en la libreta, «El sótano».</summary>
        public static string EndingFor(bool heardAll, bool notebookInOrder) => heardAll && notebookInOrder ? "ending_good" : "ending_bad";

        /// <summary>El final según qué códigos del Coro se tienen (sin leer la partida: lo usan también las pruebas).</summary>
        public static string EndingFor(bool baja, bool media, bool alta) => baja && media && alta ? "ending_good" : "ending_bad";

        /// <summary>Lo rellena el módulo de narrativa (NarrativeData) para que Flow sepa qué ids existen.</summary>
        public static Func<string, bool> NarrativeLookup;
        static bool NarrativeExists(string id) => NarrativeLookup == null || NarrativeLookup(id);

        static SaveData Read()
        {
            try
            {
                var s = PlayerPrefs.GetString(SaveKey, "");
                if (string.IsNullOrEmpty(s)) return null;
                var d = JsonUtility.FromJson<SaveData>(s);
                if (d == null || d.version != 1 || d.currentNight < 1) return null;
                if (d.flags == null) d.flags = new List<string>();
                // Partidas de la beta corta (acabada en la noche 5): siguen en la noche siguiente en vez de quedarse cerradas.
                if (d.completed && d.highestNight < LastNight)
                {
                    d.completed = false;
                    d.currentNight = d.highestNight = d.highestNight + 1;
                }
                return d;
            }
            catch { return null; }
        }

        static void Write()
        {
            if (Input.Virtual) return;   // el probador juega noches sin tocar la partida guardada
            try { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_save)); PlayerPrefs.Save(); } catch { }
        }
    }
}
