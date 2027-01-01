// Prueba (30-12-2026): -dfpelis <carpeta> [-dfconcarga] [-dfsolopaseo]. Mikel sin linterna antes de la noche 1, los diálogos de las películas
// entrando con la voz y la escena siguiente cargada de fondo. Hace capturas y escribe estado.txt. Partidas solo en memoria.
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class PeliculasTest : MonoBehaviour
    {
        string dir;
        readonly StringBuilder log = new StringBuilder();
        int errors;

        /// <summary>Lo llama Flow al arrancar el juego.</summary>
        public static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfpelis");
            if (i < 0 || i + 1 >= a.Length) return;
            var go = new GameObject("PeliculasTest"); DontDestroyOnLoad(go);
            go.AddComponent<PeliculasTest>().dir = a[i + 1];
        }

        void Check(string what, bool ok) => log.AppendLine((ok ? "PASS  " : "FAIL  ") + what);
        void Shot(string n) => DFFpsLog.Shot(Path.Combine(dir, n + ".png"));
        static T Get<T>(object o, string n) => (T)o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);
        static IEnumerator Real(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) yield return null; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { errors++; log.AppendLine("      " + m); } };
            Input.ForceVirtual = true;
            yield return Real(2f);
            yield return Walks();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfsolopaseo") < 0) { yield return Films(); }
            log.AppendLine("errores/excepciones: " + errors);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            yield return Real(0.5f);
            Application.Quit();
        }

        IEnumerator Films()
        {
            yield return Intro();
            yield return Night(2, Flow.NightScene);
            yield return Night(3, Flow.WalkScene);
        }

        static bool Lit(FirstPersonWalker w) { foreach (var l in w.GetComponentsInChildren<Light>()) if (l.isActiveAndEnabled && l.type == LightType.Spot) return true; return false; }

        IEnumerator Walks()
        {
            Flow.TestNight(1);
            Flow.StartArrival();
            LlegadaOficina ll = null; float t0 = Time.realtimeSinceStartup;
            while ((ll = FindAnyObjectByType<LlegadaOficina>()) == null && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            while (LoadingScreen.Busy) yield return null;
            var m = FindAnyObjectByType<MikelPaseo>();
            var w = FindAnyObjectByType<FirstPersonWalker>();
            Check("llegada: está Mikel sin linterna", m != null && w != null && !w.HasFlashlight && !Lit(w));
            if (m == null || w == null) yield break;
            // Quieto mientras reacciona a la música; luego pulsa F (no debe pasar nada) y anda hacia delante.
            for (int i = 0; i < 24; i++) { if (i == 12) Input.VKey(KeyCode.F, true); if (i == 13) { Input.VKey(KeyCode.F, false); Input.VAxis("Vertical", 1f); } yield return Real(0.6f); if (i % 2 == 1) Shot("1_llegada_" + (i / 2).ToString("00")); }
            Input.VAxis("Vertical", 0f);
            Check($"llegada: vuelve la cabeza hacia la música ({m.Turned:F0}°) y la reconoce", m.SaidMusic && Mathf.Abs(m.Turned) > 5f);
            Check("llegada: dice que está muy oscuro", m.SaidDark);
            Check("llegada: sigue sin linterna aunque se pulse la F", !Lit(w));

            SceneManager.LoadScene(Flow.WalkScene); yield return Real(1f);
            m = FindAnyObjectByType<MikelPaseo>(); w = FindAnyObjectByType<FirstPersonWalker>();
            for (int i = 0; i < 4; i++) { yield return Real(0.9f); Shot("2_paseo_n1_" + i); }
            Check("paseo de la noche 1: sin linterna, y lo dice", m != null && m.SaidDark && !m.SaidMusic && !Lit(w));

            Flow.TestNight(2);
            SceneManager.LoadScene(Flow.WalkScene); yield return Real(2.5f);
            w = FindAnyObjectByType<FirstPersonWalker>(); Shot("3_paseo_n2");
            Check("paseo de la noche 2: ya con linterna", w != null && w.HasFlashlight && Lit(w) && FindAnyObjectByType<MikelPaseo>() == null);
        }

        float worst; int slow; float loaded;
        void Watch(float dt) { worst = Mathf.Max(worst, dt); if (dt > 0.1f) slow++; loaded = Mathf.Max(loaded, LoadingScreen.PreloadProgress); }

        IEnumerator Intro()
        {
            Flow.TestNight(1);
            Flow.StartNightWithStory(); yield return null; yield return null;
            var d = FindAnyObjectByType<IntroDirector>();
            float t0 = Time.realtimeSinceStartup, foto = 3.6f, readyAt = -1f; worst = 0f; slow = 0; loaded = -1f;
            float outro = 0f;
            while (d != null && Time.realtimeSinceStartup - t0 < 230f)
            {
                float v = Get<float>(d, "_v"); string ph = d.GetType().GetField("_phase", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(d).ToString();
                if (ph == "Hold") d.GetType().GetField("_testClick", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(d, true);
                if (ph == "Outro" && outro == 0f) outro = Time.realtimeSinceStartup;
                if (v > 0.2f && ph != "Outro") Watch(Time.unscaledDeltaTime);
                if (loaded >= 1f && readyAt < 0f) readyAt = v;
                if (v >= foto && ((v < 14f) || (v > 94f && v < 101f) || (v > 109f && v < 116.5f))) { foto = v + 0.8f; Shot($"4_intro_{v:00.0}"); }
                yield return null;
            }
            float t1 = Time.realtimeSinceStartup;
            while (LoadingScreen.Busy) yield return null;
            Check($"intro: el vestíbulo estaba cargado antes de acabar (a los {readyAt:F1} s de película)", readyAt >= 0f && SceneManager.GetActiveScene().name == Flow.WalkScene);
            log.AppendLine($"      del negro final al vestíbulo a la vista: {Time.realtimeSinceStartup - outro:F1} s (escena {t1 - outro:F1} s) · peor fotograma {worst * 1000f:F0} ms, de más de 100 ms: {slow}");
        }

        IEnumerator Night(int n, string scene)
        {
            Flow.TestNight(n);
            Flow.StartNightWithStory(); yield return null; yield return null;
            var d = FindAnyObjectByType<InterludeDirector>();
            float t0 = Time.realtimeSinceStartup, page = t0, foto = 0.9f, end = 0f; worst = 0f; slow = 0; loaded = -1f;
            while (d != null && Time.realtimeSinceStartup - t0 < 120f)
            {
                var p = d.Player;
                if (p != null && p.Video != null)
                {
                    page = Time.realtimeSinceStartup;
                    if (p.Video.Time_ > 0.2f) Watch(Time.unscaledDeltaTime);
                    if (p.Video.Time_ >= foto) { Shot($"5_n{n}_{p.Video.Time_:00.0}"); foto = p.Video.Time_ + 0.8f; }
                }
                else if (p != null && Time.realtimeSinceStartup - page > 2.5f) { page = Time.realtimeSinceStartup; p.Advance(); }
                loaded = Mathf.Max(loaded, LoadingScreen.PreloadProgress);
                if (p == null && end == 0f) end = Time.realtimeSinceStartup;
                yield return null;
            }
            while (LoadingScreen.Busy) yield return null;
            Check($"antes de la noche {n}: la noche se carga de fondo ({loaded * 100f:F0} %) y empieza", loaded >= 1f && SceneManager.GetActiveScene().name == scene);
            log.AppendLine($"      del final a la noche a la vista: {Time.realtimeSinceStartup - end:F1} s · peor fotograma del vídeo {worst * 1000f:F0} ms, de más de 100 ms: {slow}");
            yield return Real(2f);
            Shot($"6_noche{n}");
            yield return Real(0.5f);
        }
    }
}
