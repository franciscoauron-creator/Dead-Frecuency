// Prueba -dfdeforma <carpeta> (30-12-2026, fran: «comprueba fotograma a fotograma si se deforma»). Pone a cada animatrónico delante
// de la cámara con luz y le hace todo lo que hace en el juego: estar quieto, llegar andando, ladearse, correr con giros y marcharse.
// En CADA fotograma lee de la tarjeta gráfica la malla ya movida por los huesos y mide cuánto se ha estirado cada arista respecto a la
// pose de reposo. Escribe medidas.csv, estado.txt y un fotograma de cada tres. Necesita tarjeta gráfica.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class DeformaTest : MonoBehaviour
    {
        string dir; readonly StringBuilder log = new StringBuilder(), csv = new StringBuilder("quien,tramo,fotograma,estiradas,max_cm\n"); int errores;

        internal static void Boot()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dfdeforma");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<DeformaTest>() != null) return;
            var g = new GameObject("DeformaTest"); DontDestroyOnLoad(g);
            var t = g.AddComponent<DeformaTest>(); t.dir = a[i + 1]; Directory.CreateDirectory(t.dir);
        }

        void Check(string n, bool b) { string l = (b ? "PASS  " : "FAIL  ") + n; log.AppendLine(l); Debug.Log("[Deforma] " + l); }

        // ---- Medida
        class Malla { public SkinnedMeshRenderer r; public int[] ea, eb; public float[] l0; }
        readonly List<Malla> mallas = new List<Malla>();
        int aristas; float escala;

        static Vector3[] Vertices(SkinnedMeshRenderer r)
        {
            using (var b = r.GetVertexBuffer())
            {
                if (b == null) return null;
                var f = new float[b.count * b.stride / 4]; b.GetData(f);
                int s = b.stride / 4; var v = new Vector3[b.count];
                for (int i = 0; i < v.Length; i++) v[i] = new Vector3(f[i * s], f[i * s + 1], f[i * s + 2]);
                return v;
            }
        }

        static int[] Indices(Mesh m)
        {
            m.indexBufferTarget |= GraphicsBuffer.Target.Raw;
            using (var b = m.GetIndexBuffer())
            {
                var o = new int[b.count];
                if (b.stride == 4) { b.GetData(o); return o; }
                var u = new ushort[b.count]; b.GetData(u);
                for (int i = 0; i < o.Length; i++) o[i] = u[i];
                return o;
            }
        }

        bool Reposo(GameObject go)
        {
            mallas.Clear(); aristas = 0;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var v = Vertices(r); if (v == null) return false;
                var ix = Indices(r.sharedMesh); var set = new HashSet<long>(); var A = new List<int>(); var B = new List<int>();
                for (int i = 0; i + 2 < ix.Length; i += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        int p = ix[i + k], q = ix[i + (k + 1) % 3]; if (p > q) { int t = p; p = q; q = t; }
                        if (p != q && set.Add(((long)p << 32) | (uint)q)) { A.Add(p); B.Add(q); }
                    }
                var m = new Malla { r = r, ea = A.ToArray(), eb = B.ToArray(), l0 = new float[A.Count] };
                for (int i = 0; i < A.Count; i++) m.l0[i] = (v[A[i]] - v[B[i]]).magnitude;
                aristas += A.Count; mallas.Add(m);
                var bb = new Bounds(v[0], Vector3.zero); foreach (var p in v) bb.Encapsulate(p);
                escala = r.bounds.size.y / Mathf.Max(bb.size.x, bb.size.y, bb.size.z);   // de unidades de la malla a metros
            }
            return aristas > 0;
        }

        readonly System.Text.StringBuilder movs = new System.Text.StringBuilder("tramo,fotograma,giro_max,pata_cm,avance_cm,yaw\n");
        void Mide(out int estiradas, out float maxCm)
        {
            estiradas = 0; maxCm = 0f;
            foreach (var m in mallas)
            {
                var v = Vertices(m.r); if (v == null) { estiradas = -1; return; }
                for (int i = 0; i < m.ea.Length; i++)
                {
                    float l = (v[m.ea[i]] - v[m.eb[i]]).magnitude, d = (l - m.l0[i]) * escala;
                    if (d > maxCm) maxCm = d;
                    if (d > 0.006f && l > m.l0[i] * 1.6f) estiradas++;
                }
            }
            maxCm *= 100f;
        }

        // ---- Guion
        Camera cam; Light luz; GameObject go; Marcha ma; string quien, tramo; int n, total; int peorE; float peorCm; string peorDonde = "";
        Vector3 centro; bool lateral;

        // ---- Tirones (31-12, animación de Kila): cuánto gira cada hueso y cuánto patina la pata que pisa, de un fotograma a otro.
        Transform[] hs; Quaternion[] hq; Transform[] pies; Vector3[] piesA; float peorGiro, peorSitio; string peorGiroEn = "";
        void Tirones(out float giro, out float desliza)
        {
            giro = desliza = 0f;
            if (hs == null || hs.Length == 0) return;
            for (int i = 0; i < hs.Length; i++) { float g = Quaternion.Angle(hq[i], hs[i].rotation); hq[i] = hs[i].rotation; if (g > giro) giro = g; }
            int k = pies[0].position.y < pies[1].position.y ? 0 : 1; Vector3 d = pies[k].position - piesA[k]; d.y = 0f; desliza = d.magnitude;
            for (int i = 0; i < 2; i++) piesA[i] = pies[i].position;
        }
        void Vigila()
        {
            Transform m = go.transform.GetChild(0); var l = new List<Transform> { m };
            foreach (var b in new[] { "spine", "head", "thigh.L", "thigh.R", "foot.L", "foot.R" }) l.Add(StationFind.FindDeep(m, b));
            hs = l.ToArray(); hq = Array.ConvertAll(hs, t => t.rotation); pies = new[] { hs[5], hs[6] }; piesA = Array.ConvertAll(pies, t => t.position); peorGiro = peorSitio = 0f; peorGiroEn = "-";
        }

        IEnumerator Graba(float secs, Func<bool> hasta = null)
        {
            for (float t = 0f; t < secs && (hasta == null || !hasta()); t += Time.deltaTime)
            {
                Vector3 p = ma.Now;
                Vector3 lado = lateral ? new Vector3(1f, 0f, 0.25f) : new Vector3(0.5f, 0f, 1f);
                cam.transform.position = p + lado.normalized * 2.7f + Vector3.up * 1.1f;
                cam.transform.LookAt(p + Vector3.up * 0.9f);
                luz.transform.SetPositionAndRotation(cam.transform.position + Vector3.up * 0.7f, cam.transform.rotation);
                yield return new WaitForEndOfFrame();
                Mide(out int e, out float cm);
                csv.AppendLine($"{quien},{tramo},{n},{e},{cm.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}");
                if (e < 0) Check(quien + ": se puede leer la malla", false);
                if (e > peorE) { peorE = e; peorDonde = tramo + " " + n; }
                peorCm = Mathf.Max(peorCm, cm);
                if (n % 3 == 0 || hs != null)
                {
                    var tex = DFFpsLog.ShotTex(); File.WriteAllBytes(Path.Combine(dir, $"{quien}_{n:000}_{tramo}.jpg"), tex.EncodeToJPG(85)); Destroy(tex);
                }
                if (hs != null)
                {
                    Vector3 q = ma.Now; float av = Vector3.Distance(q, p); Tirones(out float giro, out float des);
                    movs.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2:F2},{3:F2},{4:F2},{5:F1}", tramo, n, giro, des * 100f, av * 100f, go.transform.GetChild(0).eulerAngles.y));
                    peorSitio = Mathf.Max(peorSitio, StationFind.Flat(go.transform.GetChild(0).position - q).magnitude);   // el muñeco, siempre donde Marcha dice que está
                    if (giro > peorGiro) { peorGiro = giro; peorGiroEn = tramo + " " + n; }
                }
                n++; total++;
                yield return null;
            }
        }

        /// <summary>Mientras carga el paseo sigue saliendo el menú: un clic o un Intro que llegue a la ventana daba a CONTINUAR y la prueba acababa en otra escena (30-12).</summary>
        internal static void SinMenu() { foreach (var m in FindObjectsByType<MenuController>(FindObjectsSortMode.None)) m.enabled = false; }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { errores++; log.AppendLine("error: " + m); } };
            Flow.Save.currentNight = 2;   // solo en memoria: sin acechadores de por medio
            SinMenu();
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Flow.WalkScene);
            yield return new WaitForSecondsRealtime(1f);
            var w = FindAnyObjectByType<FirstPersonWalker>();
            if (w == null)
            {
                Check("se queda en el paseo (está en " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + ")", false);
                File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString()); Application.Quit(); yield break;
            }
            cam = w.Cam; w.enabled = false;
            foreach (var l in w.GetComponentsInChildren<Light>()) l.enabled = false;
            cam.transform.SetParent(null, true);
            foreach (Transform c in cam.transform) c.gameObject.SetActive(false);
            var lg = new GameObject("deforma_luz"); luz = DFLight.Add(lg, LightType.Spot, 6f); luz.spotAngle = 90f; luz.range = 12f;
            centro = StationFind.Find("Spawn_vestibulo").position;
            Time.captureFramerate = 30;
            foreach (var pf in new[] { ArchivoNight.LocutorPrefab, DirectoNight.MascotaPrefab, ArchivoNight.CoroPrefab })
            {
                if (pf == null) { Check("modelo", false); continue; }
                quien = pf.name; n = 0; peorE = 0; peorCm = 0f; peorDonde = "-";
                Vector3 ini = centro + new Vector3(-2f, 0f, 0f);
                go = ArchivoNight.Spawn(pf, ini, Quaternion.identity);
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.vertexBufferTarget |= GraphicsBuffer.Target.Raw; r.updateWhenOffscreen = true; }
                if (quien.Contains("coro")) CoroSpringBones.Setup(go.transform.GetChild(0).gameObject);
                cam.transform.position = ini + new Vector3(1f, 1.1f, 2.4f); cam.transform.LookAt(ini + Vector3.up * 0.9f);
                yield return null; yield return null; yield return new WaitForEndOfFrame();
                Check(quien + ": malla en reposo leída (" + (Reposo(go) ? aristas : 0) + " aristas)", aristas > 1000);
                ma = Marcha.On(go);
                float k = quien.Contains("coro") ? 4.2f : quien.Contains("mascota") ? 2f : 3.5f;
                tramo = "quieto"; lateral = false; yield return Graba(1f);
                tramo = "llega"; lateral = true; Marcha.LlegarDesde(go, ini + new Vector3(0f, 0f, -1.8f), 0f, 1f); yield return Graba(4f, () => !ma.Moving);
                tramo = "ladeado"; lateral = false; Quaternion q0 = go.transform.rotation; go.transform.rotation = Quaternion.AngleAxis(11f, Vector3.forward) * q0; yield return Graba(0.6f); go.transform.rotation = q0;
                tramo = "corre"; lateral = true;
                Marcha.Correr(go, new List<Vector3> { ini + new Vector3(0f, 0f, -3f), ini + new Vector3(2.5f, 0f, -3f), ini + new Vector3(2.5f, 0f, 1f) }, k); yield return Graba(5f, () => !ma.Moving);
                tramo = "se_va"; Marcha.IrseA(go, go.transform.position + new Vector3(-1.8f, 0f, 0.5f)); yield return Graba(4f, () => !go.activeSelf);
                if (quien.Contains("mascota"))
                {
                    go.SetActive(true); go.transform.SetPositionAndRotation(ini, Quaternion.identity); yield return null; Vigila();
                    tramo = "parada"; lateral = false; yield return Graba(9f);
                    tramo = "anda_puerta"; lateral = true; Marcha.LlegarDesde(go, ini + new Vector3(0f, 0f, -1.9f), 0f, 1f); yield return Graba(5f, () => !ma.Moving); yield return Graba(0.8f);
                    tramo = "anda_n8"; Marcha.Andar(go, new List<Vector3> { ini + new Vector3(0f, 0f, 2.2f) }, 0.6f); yield return Graba(6f, () => !ma.Moving); yield return Graba(0.8f);
                    tramo = "gira"; lateral = false; float y0 = go.transform.eulerAngles.y; Marcha.Clavar(go, true);
                    for (float t = 0f; t < 0.5f; t += Time.deltaTime) { go.transform.rotation = Quaternion.Euler(0f, y0 + 180f * Mathf.SmoothStep(0f, 1f, (t + Time.deltaTime) / 0.5f), 0f); yield return Graba(0.001f); }
                    go.transform.rotation = Quaternion.Euler(0f, y0 + 180f, 0f); yield return Graba(0.25f);
                    tramo = "clavada"; peorGiro = 0f; yield return Graba(1.2f); Check($"clavada no se mueve (gira {peorGiro:F2}° por fotograma como mucho)", peorGiro < 0.35f); Marcha.Clavar(go, false);
                    tramo = "salta"; lateral = true; Marcha.LlegarDesde(go, ma.Now + new Vector3(0.6f, 0f, -2.2f), 0.55f, 1f); yield return Graba(5f, () => !ma.Moving); yield return Graba(1f);
                    tramo = "corre2"; Vector3 c0 = ma.Now; Marcha.Correr(go, new List<Vector3> { c0 + new Vector3(0f, 0f, -3.5f) }, 2f); yield return Graba(5f, () => !ma.Moving); yield return Graba(1f);
                    Check($"el muñeco está siempre donde dice Marcha (a {peorSitio * 100f:F0} cm como mucho)", peorSitio < 0.25f);
                    File.WriteAllText(Path.Combine(dir, "kila_mov.csv"), movs.ToString()); hs = null;
                }
                // El Coro lleva tela con muelles (30-12): la tapa de debajo de la falda, que no se ve, va del bajo a los tobillos y se estira
                // hasta 17 cm con la falda al tope; en el juego, al girar corriendo,
                // la falda se abre y son 503 aristas de 121270 (0,41 %), revisadas en imagen sin roturas. Por eso su límite es más ancho que el de los rígidos.
                bool tela = quien.Contains("coro"); int maxE = tela ? aristas / 150 : aristas / 1000; float maxC = tela ? 20f : 6f;
                Check($"{quien}: ningún fotograma deformado de {n} (el peor, {peorE} aristas de {aristas} estiradas, +{peorCm:F1} cm, en {peorDonde})", peorE <= maxE && peorCm < maxC && n > 100);
                Destroy(go); yield return null;
            }
            Time.captureFramerate = 0;
            Check("sin errores (" + errores + ")", errores == 0);
            log.AppendLine("errores/excepciones en el log: " + errores);
            File.WriteAllText(Path.Combine(dir, "medidas.csv"), csv.ToString());
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            Application.Quit();
        }
    }
}
