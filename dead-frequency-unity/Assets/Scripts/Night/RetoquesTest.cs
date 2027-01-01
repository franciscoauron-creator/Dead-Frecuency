// Prueba -dfretoques <carpeta> (1-1-2027): en el paseo, las butacas nuevas y las de antes desde los mismos sitios (fotos y fps), el salto
// entre detalles, el pasillo de azulejos con y sin la luz añadida, y la mano con la linterna. Escribe estado.txt. Sin tocar la partida.
// La de la oficina (cámara del Estudio A) es -dfmode butacas, en AutoShot; comparten Cambia(), Brillo() y Fps().
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class RetoquesTest : MonoBehaviour
    {
        string dir; readonly StringBuilder log = new StringBuilder(); int errores; FirstPersonWalker w; Camera cam;

        internal static void Boot()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dfretoques");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<RetoquesTest>() != null) return;
            var g = new GameObject("RetoquesTest"); DontDestroyOnLoad(g); var t = g.AddComponent<RetoquesTest>(); t.dir = a[i + 1]; Directory.CreateDirectory(t.dir);
        }

        /// <summary>true = las butacas nuevas; false = las de antes, que siguen en la escena sin dibujarse.</summary>
        internal static bool Cambia(bool nuevas)
        {
            var n = StationFind.Find("Butacas"); var v = StationFind.Find("st2_seats"); if (n == null || v == null) return false;
            foreach (var r in n.GetComponentsInChildren<Renderer>(true)) r.enabled = nuevas; v.GetComponent<Renderer>().enabled = !nuevas; return true;
        }
        internal static float Brillo(Texture2D t) { double s = 0; var p = t.GetPixels32(); for (int i = 0; i < p.Length; i += 7) s += p[i].r * 0.3 + p[i].g * 0.59 + p[i].b * 0.11; return (float)(s / ((p.Length + 6) / 7)); }
        internal static IEnumerator Fps(float s, Action<float, float> fin)
        {
            yield return new WaitForSecondsRealtime(1f); var l = new List<float>(); for (float e = Time.realtimeSinceStartup + s; Time.realtimeSinceStartup < e;) { l.Add(Time.unscaledDeltaTime); yield return null; }
            l.Sort(); fin(l.Count / l.Sum(), 1f / l[(int)(l.Count * 0.95f)]);
        }

        void Check(string n, bool b) { string l = (b ? "PASS  " : "FAIL  ") + n; log.AppendLine(l); Debug.Log("[Retoques] " + l); }
        void Pon(Vector3 ojo, Vector3 mira) => w.Posa(ojo, mira);
        float brillo;
        IEnumerator Foto(string n, float espera = 1.5f)
        {
            yield return new WaitForSecondsRealtime(espera); yield return new WaitForEndOfFrame(); var t = DFFpsLog.ShotTex(); brillo = Brillo(t); File.WriteAllBytes(Path.Combine(dir, n + ".png"), t.EncodeToPNG()); Destroy(t);
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { errores++; log.AppendLine("error: " + m); } };
            Flow.Save.currentNight = 2; DeformaTest.SinMenu();      // solo en memoria
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Flow.WalkScene); yield return new WaitForSecondsRealtime(2f);
            w = FindAnyObjectByType<FirstPersonWalker>(); if (w == null) { Check("está en el paseo", false); Fin(); yield break; }
            cam = w.Cam; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            var raiz = StationFind.Find("Butacas"); Check("las butacas nuevas están puestas y las de antes no se dibujan", raiz != null && !StationFind.Find("st2_seats").GetComponent<Renderer>().enabled); if (raiz == null) { Fin(); yield break; }
            var una = raiz.GetComponentsInChildren<LODGroup>().Where(g => !g.name.Contains("remate")).ToList(); var todas = raiz.GetComponentsInChildren<LODGroup>(); Check($"son 74 ({una.Count})", una.Count == 74);
            Check("las de antes conservan su colisión", StationFind.Find("st2_seats").GetComponent<Collider>() is Collider col && col.enabled);
            float y = una[0].transform.position.y, z0 = una.Min(g => g.transform.position.z), z1 = una.Max(g => g.transform.position.z); Vector3 centro = new Vector3(0f, y, (z0 + z1) / 2f);
            var raj = una.Where(g => g.name.Contains("rajada")).OrderBy(g => g.transform.position.z).First().transform.position; var rota = una.Where(g => g.name.Contains("rota")).OrderBy(g => g.transform.position.z).First().transform.position;
            var sitios = new (string n, Vector3 ojo, Vector3 mira)[]
            {
                ("frente", new Vector3(0f, y + 1.6f, z0 - 2.6f), centro + Vector3.up * 0.3f), ("pasillo", new Vector3(0.1f, y + 1.5f, z1 + 0.9f), new Vector3(0.1f, y + 0.5f, z0)),
                ("cerca", raj + new Vector3(0.5f, 1.2f, -1.3f), raj + Vector3.up * 0.45f), ("rota", rota + new Vector3(-0.6f, 1.2f, -1.3f), rota + Vector3.up * 0.4f), ("detras", raj + new Vector3(0.3f, 1.3f, 1.5f), raj + Vector3.up * 0.5f),
            };
            foreach (var s in sitios) foreach (bool nu in new[] { false, true }) { Pon(s.ojo, s.mira); Cambia(nu); yield return Foto($"butacas_{s.n}_{(nu ? "nuevas" : "antes")}"); }
            Cambia(true); var ab = StationFind.Find("st2_coat9"); if (ab != null) { var q = ab.GetComponent<Renderer>().bounds.center; Pon(q + new Vector3(0.6f, 0.75f, 1.2f), q); yield return Foto("abrigo_detras"); Pon(q + new Vector3(0.6f, 0.75f, -1.3f), q); yield return Foto("abrigo_delante"); }
            // el salto entre detalles: la misma vista con el de un lado y el del otro
            foreach (var (d, a) in new[] { (3f, 0), (11f, 1) })
            {
                var m = new Vector3(0f, y + 0.45f, z0); Pon(new Vector3(0f, y + 1.5f, z0 - d), m); var px = new Color32[2][];
                for (int k = 0; k < 2; k++) { foreach (var g in todas) g.ForceLOD(a + k); yield return Foto($"detalle_{d:F0}m_{a + k}"); var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(Path.Combine(dir, $"detalle_{d:F0}m_{a + k}.png"))); px[k] = t.GetPixels32(); Destroy(t); }
                double dif = 0; for (int i = 0; i < px[0].Length; i++) dif += Mathf.Abs(px[0][i].g - px[1][i].g); dif /= px[0].Length; Check($"a {d:F0} m apenas se nota el cambio de detalle (diferencia media {dif:F2} de 255)", dif < 2.5); foreach (var g in todas) g.ForceLOD(-1);
            }
            foreach (var s in new[] { sitios[0], sitios[1] })
            {
                var f = new float[2]; var p = new float[2]; Pon(s.ojo, s.mira); for (int v = 0; v < 2; v++) foreach (int k in new[] { 0, 1 }) { Cambia(k == 1); yield return Fps(4f, (m, q) => { f[k] += m / 2f; p[k] += q / 2f; }); }
                Check($"fps en las butacas ({s.n}): antes {f[0]:F0} (peor 5 % {p[0]:F0}), ahora {f[1]:F0} ({p[1]:F0})", f[1] > f[0] * 0.9f || f[1] >= 60f);
            }
            Cambia(true);
            // el pasillo de azulejos
            var tubo = StationFind.Find("pw_fluo2_light"); var luz = tubo != null ? tubo.Find("PasilloLuz") : null; Check("la luz añadida está en el pasillo de azulejos", luz != null);
            if (luz != null)
            {
                var l = luz.GetComponent<Light>(); Vector3 t = tubo.position; Physics.Raycast(t + Vector3.down * 0.3f, Vector3.down, out var suelo, 5f); float s = suelo.point.y; log.AppendLine($"tubo {t:F2}, suelo {s:F2}");
                var linterna = w.Flashlight; var sale = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }.OrderByDescending(d => Physics.Raycast(new Vector3(t.x, s + 1.4f, t.z), d, out var h, 30f) ? h.distance : 30f).First();
                foreach (var (n, k) in new[] { ("a", 1f), ("b", -1f) })
                {
                    Pon(new Vector3(t.x, s + 1.5f, t.z) + sale * k * 4.5f, new Vector3(t.x, s + 1.25f, t.z) - sale * k * 3f); float[] b = new float[2];
                    linterna.enabled = false; foreach (int on in new[] { 0, 1 }) { l.enabled = on == 1; yield return Foto($"azulejos_{n}_{(on == 1 ? "despues" : "antes")}", 2.5f); b[on] = brillo; }
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dfcandelas") >= 0) { float de = l.intensity; foreach (float c in new[] { 15f, 40f, 100f, 250f }) { l.intensity = c; yield return Foto($"azulejos_{n}_{c:F0}cd"); log.AppendLine($"{n} {c:F0} cd: brillo {brillo:F1}"); } l.intensity = de; }
                    Check($"pasillo de azulejos ({n}): se ilumina un poco más, sin pasarse (brillo {b[0]:F1} → {b[1]:F1})", b[1] > b[0] * 1.08f && b[1] < b[0] * 2.2f); linterna.enabled = true; yield return Foto($"azulejos_{n}_linterna", 2.5f);
                }
            }
            // la mano, desde los ojos
            Pon(new Vector3(0f, y + 1.6f, z0 - 3.5f), new Vector3(0f, y + 1.2f, z1)); yield return Foto("mano_recta", 2.5f); Pon(new Vector3(0f, y + 1.6f, z0 - 3.5f), new Vector3(0f, y, z0 - 1.2f)); yield return Foto("mano_abajo", 2.5f);
            Fin();
        }
        void Fin() { log.AppendLine("errores/excepciones: " + errores); File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString()); Application.Quit(); }
    }
}
