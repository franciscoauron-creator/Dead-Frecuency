// Medidor de fotogramas por escena (04-12-2026, fran: «que siempre como mínimo esté en 40 fps»).
// En las pruebas (-dfmute o -dffps) apunta en el log, por cada escena: media, peor 1 %, el fotograma más lento y
// cuántos fotogramas bajan de 40 fps, con los 5 tirones más largos (segundo de la escena). No cuenta:
//  - los 2 primeros segundos de cada escena (la carga),
//  - los fotogramas de las capturas de las pruebas (pasan por Shot/ShotTex) ni los 2 siguientes,
//  - lo que la prueba marque con Suspend (p. ej. cuando apaga y enciende cosas para medir),
//  - grabaciones a ritmo fijo (Time.captureFramerate), la pausa, y paradas de más de 1 s (ventana sin foco o la
//    prueba esperando): esas se cuentan aparte como «paradas».
// run_tests.ps1 copia las líneas «[FPS]» al resumen.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class DFFpsLog : MonoBehaviour
    {
        static DFFpsLog inst;
        readonly List<float> ms = new List<float>(20000);
        readonly List<(float ms, float at, string why)> spikes = new List<(float, float, string)>();
        string lastLog = ""; int lastGc, fontRebuilds;
        string scene = "";
        float sceneStart, last;
        int skipUntilFrame, stalls;
        /// <summary>Mientras sea true, no se cuentan los fotogramas (la prueba está manipulando la escena).</summary>
        public static bool Suspend;

        /// <summary>Captura de pantalla de las pruebas: no cuenta ese fotograma ni los dos siguientes.</summary>
        public static void Shot(string path) { SkipFrames(3); ScreenCapture.CaptureScreenshot(path); }
        public static void Shot(string path, int superSize) { SkipFrames(3); ScreenCapture.CaptureScreenshot(path, superSize); }
        public static Texture2D ShotTex() { SkipFrames(3); return ScreenCapture.CaptureScreenshotAsTexture(); }
        public static void SkipFrames(int n) { if (inst != null) inst.skipUntilFrame = Mathf.Max(inst.skipUntilFrame, Time.frameCount + n); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            bool on = false;
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-dfmute" || a == "-dffps") on = true;
            if (!on || inst != null) return;
            // en las pruebas se escribe mucho en el registro: sin la pila de llamadas cada línea cuesta mucho menos
            // (si no, las propias líneas de la prueba dan tirones que el jugador nunca tendría)
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            var go = new GameObject("DFFpsLog"); DontDestroyOnLoad(go);
            inst = go.AddComponent<DFFpsLog>();
            inst.Begin(SceneManager.GetActiveScene().name);
            SceneManager.activeSceneChanged += (a, b) => { inst.Report(); inst.Begin(b.name); };
            // (05-12) la fuente dinámica de la interfaz rehace su textura cuando aparecen letras o tamaños nuevos
            Font.textureRebuilt += f => { if (inst != null) { inst.fontRebuilds++; inst.lastLog = $"fuente rehecha {f.name} {(f.material != null && f.material.mainTexture != null ? f.material.mainTexture.width + "x" + f.material.mainTexture.height : "")}; " + inst.lastLog; } };
            Application.logMessageReceived +=(m, st, ty) => { if (inst != null && !m.StartsWith("[FPS]")) inst.lastLog = m.Length > 70 ? m.Substring(0, 70) : m; };
        }

        void Begin(string s) { scene = s; ms.Clear(); spikes.Clear(); pendingSpike = -1; stalls = 0; fontRebuilds = 0; sceneStart = Time.realtimeSinceStartup; last = sceneStart; }

        void Update()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (TrackLightsAndCams) TrackChanges();   // diagnóstico: busca luces y cámaras cada 120 fotogramas (apagado)
            float now = Time.realtimeSinceStartup, dt = now - last; last = now;
            if (now - sceneStart < 2f || Time.captureFramerate > 0 || PauseMenu.Paused || dt <= 0f || Suspend) return;
            if (Time.frameCount <= skipUntilFrame) return;
            if (dt > 1f) { stalls++; return; }
            int gc = System.GC.CollectionCount(0); bool gcHit = gc != lastGc; lastGc = gc;
            float m = dt * 1000f;
            ms.Add(m);
            if (m > 25f) { spikes.Add((m, now - sceneStart, (gcHit ? "GC; " : "") + RecentChanges() + lastLog)); lastLog = ""; pendingSpike = spikes.Count - 1; pendingAt = Time.frameCount + 4; }
            else if (Time.frameCount % 30 == 0) lastLog = "";
            // qué tardó en ese tirón (los tiempos de CPU/GPU llegan con unos fotogramas de retraso): el máximo de los últimos 6
            if (pendingSpike >= 0 && Time.frameCount >= pendingAt)
            {
                int n = (int)FrameTimingManager.GetLatestTimings((uint)timings.Length, timings);
                double cm = 0, cr = 0, g = 0;
                for (int i = 0; i < n; i++) { cm = System.Math.Max(cm, timings[i].cpuMainThreadFrameTime); cr = System.Math.Max(cr, timings[i].cpuRenderThreadFrameTime); g = System.Math.Max(g, timings[i].gpuFrameTime); }
                var s = spikes[pendingSpike];
                spikes[pendingSpike] = (s.ms, s.at, $"cpu {cm:F0}/render {cr:F0}/gpu {g:F0} ms" + (s.why.Length > 0 ? "; " + s.why : ""));
                pendingSpike = -1;
            }
        }
        // Diagnóstico: luces y cámaras que se encienden o apagan (la primera vez que algo se ve, la GPU tarda más)
        static bool TrackLightsAndCams = false;
        Light[] lights = new Light[0]; bool[] lightOn = new bool[0];
        Camera[] cams = new Camera[0]; bool[] camOn = new bool[0];
        readonly List<(int frame, string what)> changes = new List<(int, string)>();
        void TrackChanges()
        {
            if (Time.frameCount % 120 == 0 || lights.Length == 0)
            {
                lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None); lightOn = new bool[lights.Length];
                for (int i = 0; i < lights.Length; i++) lightOn[i] = lights[i] != null && lights[i].isActiveAndEnabled;
                cams = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None); camOn = new bool[cams.Length];
                for (int i = 0; i < cams.Length; i++) camOn[i] = cams[i] != null && cams[i].isActiveAndEnabled;
                return;
            }
            for (int i = 0; i < lights.Length; i++)
            {
                bool on = lights[i] != null && lights[i].isActiveAndEnabled && lights[i].intensity > 0f;
                if (on != lightOn[i]) { lightOn[i] = on; changes.Add((Time.frameCount, (on ? "+luz " : "-luz ") + (lights[i] != null ? lights[i].name : "?"))); }
            }
            for (int i = 0; i < cams.Length; i++)
            {
                bool on = cams[i] != null && cams[i].isActiveAndEnabled;
                if (on != camOn[i]) { camOn[i] = on; changes.Add((Time.frameCount, (on ? "+cam " : "-cam ") + (cams[i] != null ? cams[i].name : "?"))); }
            }
            if (changes.Count > 200) changes.RemoveRange(0, 100);
        }
        string RecentChanges()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in changes) if (Time.frameCount - c.frame <= 6 && sb.Length < 90) sb.Append(c.what).Append(", ");
            return sb.Length > 0 ? "[" + sb.ToString().TrimEnd(',', ' ') + "] " : "";
        }
        readonly FrameTiming[] timings = new FrameTiming[6];
        int pendingSpike = -1, pendingAt;

        void Report()
        {
            if (ms.Count < 30) return;
            var s = new List<float>(ms); s.Sort();
            float avg = 0f; foreach (var x in s) avg += x; avg /= s.Count;
            float p99 = s[Mathf.Min(s.Count - 1, (int)(s.Count * 0.99f))];
            float worst = s[s.Count - 1];
            spikes.Sort((a, b) => b.ms.CompareTo(a.ms));
            var top = new List<string>();
            for (int i = 0; i < Mathf.Min(8, spikes.Count); i++) top.Add($"{spikes[i].ms:F0} ms a los {spikes[i].at:F1} s" + (spikes[i].why.Length > 0 ? $" ({spikes[i].why})" : ""));
            Debug.Log($"[FPS] {scene}: media {1000f / avg:F0} fps, peor 1 % {1000f / p99:F0} fps, mínimo {1000f / worst:F0} fps ({worst:F0} ms), " +
                      $"bajo 40 fps: {spikes.Count} de {s.Count} fotogramas" + (stalls > 0 ? $", paradas > 1 s: {stalls}" : "") + $", fuente rehecha {fontRebuilds} veces" +
                      (top.Count > 0 ? " · tirones: " + string.Join("; ", top) : ""));
        }

        void OnApplicationQuit() => Report();
    }
}
