// Prueba -dfpausa <carpeta> (29-12-2026): en el paseo de la noche 3, anda, pone y quita la pausa varias veces y comprueba que
// nada se queda con posición imposible (NaN) ni la pantalla en negro. Las demás pruebas nunca pausan.
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class PausaTest : MonoBehaviour
    {
        string dir; int warns; readonly StringBuilder log = new StringBuilder(); bool ok = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dfpausa");
            if (i < 0 || i + 1 >= a.Length) return;
            var g = new GameObject("PausaTest"); DontDestroyOnLoad(g); var t = g.AddComponent<PausaTest>(); t.dir = a[i + 1]; Directory.CreateDirectory(t.dir);
        }

        static bool Bad(Vector3 v) => float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z);
        void Check(string n, bool b) { ok &= b; string l = (b ? "PASS  " : "FAIL  ") + n; log.AppendLine(l); Debug.Log("[Pausa] " + Time.realtimeSinceStartup.ToString("F1") + " s " + l); }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if (m.StartsWith("Look rotation")) { if (warns++ == 0) log.AppendLine("primer aviso «Look rotation» a los " + Time.realtimeSinceStartup.ToString("F1") + " s\n" + s); } };
            Flow.Save.currentNight = 3; Flow.StartNight();   // solo en memoria: no se guarda la partida
            float t0 = Time.realtimeSinceStartup;
            FirstPersonWalker w = null;
            while (w == null && Time.realtimeSinceStartup - t0 < 150f) { yield return null; var x = FindAnyObjectByType<FirstPersonWalker>(); if (x != null && FindAnyObjectByType<ArchivoNight>() != null) w = x; }
            Check("carga el paseo de la noche 3", w != null);
            if (w != null)
            {
                yield return new WaitForSecondsRealtime(3f);
                yield return Look(w, "antes");
                for (int n = 1; n <= 4; n++)
                {
                    PauseMenu.Instance.SetPaused(true); Check("se pone la pausa " + n, PauseMenu.Paused);
                    yield return new WaitForSecondsRealtime(1.5f);
                    PauseMenu.Instance.SetPaused(false);
                    yield return new WaitForSecondsRealtime(1f);
                    yield return Look(w, "tras_pausa_" + n);
                }
                // El juego a tirones (3-4 fps, tarjeta gráfica saturada): la caída al aparecer dispara el muelle de la cámara.
                Time.captureDeltaTime = 0.3f;
                Flow.RetryNight(); yield return null; w = null; t0 = Time.realtimeSinceStartup;
                while (w == null && Time.realtimeSinceStartup - t0 < 60f) { yield return null; var x = FindAnyObjectByType<FirstPersonWalker>(); if (x != null && FindAnyObjectByType<ArchivoNight>() != null) w = x; }
                Check("vuelve a cargar la noche 3 a tirones", w != null);
                for (int n = 0; w != null && n < 90; n++) { yield return null; if (n % 6 == 0) Debug.Log("[Pausa] fotograma " + n + " altura de la cámara " + w.Cam.transform.localPosition.y); }
                if (w != null) yield return Look(w, "a_tirones");
                Time.captureDeltaTime = 0f;
                yield return new WaitForSecondsRealtime(1.5f);
                if (w != null) yield return Look(w, "tras_tirones");
            }
            Check("sin avisos de giro imposible (" + warns + ")", warns == 0);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            Application.Quit();
        }

        IEnumerator Look(FirstPersonWalker w, string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture(); var px = tex.GetPixels32(); long s = 0; int max = 0;
            for (int i = 0; i < px.Length; i += 37) { int v = px[i].r + px[i].g + px[i].b; s += v; if (v > max) max = v; }
            float mean = s / (px.Length / 37f) / 3f; File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(85)); Destroy(tex);
            string bad = Bad(w.Cam.transform.position) || Bad(w.Cam.transform.eulerAngles) ? "cámara" : null;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (bad == null && (Bad(t.position) || Bad(t.localScale))) bad = t.name + " de " + (t.root != null ? t.root.name : "-");
            Check(name + ": posiciones válidas" + (bad != null ? " (mal: " + bad + ")" : ""), bad == null);
            Check($"{name}: la pantalla no está en negro (brillo {mean:F1})", mean > 1.2f);
        }
    }
}
