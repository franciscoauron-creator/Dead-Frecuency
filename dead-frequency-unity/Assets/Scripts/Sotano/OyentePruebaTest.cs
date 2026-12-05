// Prueba automática del entorno de pruebas de El Oyente (04-12-2026): -dfoyente <carpeta>. Carga «SotanoPrueba» y
// comprueba lo que pidió fran: que ninguna parte del cuerpo atraviese las paredes, que se asome en las esquinas
// agarrándose al canto con el brazo largo y que al perseguirte pueda caerse al suelo (y levantarse). También los
// objetos ruidosos. Capturas con una cámara de prueba y estado.txt.
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public class OyentePruebaTest : MonoBehaviour
    {
        public const string Scene = "SotanoPrueba";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfoyente");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<OyentePruebaTest>() != null) return;
            var go = new GameObject("OyentePruebaTest"); DontDestroyOnLoad(go);
            go.AddComponent<OyentePruebaTest>().dir = a[i + 1];
            UnityEngine.SceneManagement.SceneManager.LoadScene(Scene);
        }

        string dir;
        readonly StringBuilder log = new StringBuilder();
        int pass, fail, errors;
        Camera cam;
        SotanoDirector d; OyenteMind m; OyenteBody b;

        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }
        void OnLog(string msg, string st, LogType t)
        {
            if (t == LogType.Exception || t == LogType.Error) { errors++; if (errors < 6) log.AppendLine("   error: " + msg); }
        }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            log.AppendLine((ok ? "PASS  " : "FAIL  ") + what);
            Debug.Log("[Oyente] " + (ok ? "PASS " : "FAIL ") + what);
        }

        float nextTrace;
        IEnumerator Wait(float s, System.Func<bool> until = null)
        {
            float t0 = Time.time;
            while (Time.time - t0 < s)
            {
                if (m != null && Time.time > nextTrace) { nextTrace = Time.time + 1.5f; Debug.Log($"[Oyente] t={Time.time:F1} {m.Trace} caido={b.Fallen} agarra={b.Gripping} pen={b.MaxWallPen * 100f:F1}cm"); }
                if (until != null && until()) yield break;
                yield return null;
            }
        }

        bool shooting;
        IEnumerator Shot(string name, Vector3? from = null, Vector3? at = null)
        {
            while (shooting) yield return null;
            shooting = true;
            Vector3 chest = at ?? b.transform.position + Vector3.up * 1.1f;
            Vector3 want = from ?? FreeView(chest);
            if (Physics.Linecast(chest, want, out var hit, 1, QueryTriggerInteraction.Ignore)) want = hit.point + (chest - want).normalized * 0.25f;
            cam.transform.position = want;
            cam.transform.LookAt(chest);
            cam.enabled = true; DeadFrequency.DFFpsLog.SkipFrames(10);   // encender una cámara nueva cuesta un fotograma largo (solo en la prueba)
            for (int k = 0; k < 6; k++) yield return null;
            DeadFrequency.DFFpsLog.Shot(Path.Combine(dir, name + ".png"));
            yield return null; yield return null;
            cam.enabled = false;
            shooting = false;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            OyenteBody.MeasurePen = true;
            yield return new WaitForSeconds(2f);
            d = FindAnyObjectByType<SotanoDirector>(); m = FindAnyObjectByType<OyenteMind>(); b = m != null ? m.GetComponent<OyenteBody>() : null;
            Check(d != null && m != null && b != null && b.Ready && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == Scene,
                  "entorno de pruebas «SotanoPrueba» con El Oyente y su rig");
            if (d == null || m == null || b == null || !b.Ready) { Finish(); yield break; }
            var ruidosos = FindObjectsByType<SotanoRuidoso>(FindObjectsSortMode.None);
            int corners = 0; foreach (var n in SotanoGraph.All) if (n.kind == NodeKind.Corner) corners++;
            Check(corners >= 3 && ruidosos.Length >= 4, $"pasillos con {corners} esquinas y {ruidosos.Length} objetos que hacen ruido");

            var cg = new GameObject("CamPrueba");
            cam = cg.AddComponent<Camera>(); cam.depth = 50; cam.fieldOfView = 62f; cam.nearClipPlane = 0.05f; cam.enabled = false;
            DFRender.SetupPlayerCamera(cam);
            var l = DFLight.Add(new GameObject("LuzPrueba"), LightType.Spot, 1.6f);
            l.transform.SetParent(cg.transform, false); l.spotAngle = 70f; l.range = 14f; l.color = new Color(1f, 0.9f, 0.8f);

            // A · patrulla
            Vector3 p0 = b.transform.position;
            yield return Wait(8f);
            Check(Vector3.Distance(p0, b.transform.position) > 1.5f, $"patrulla: se ha movido {Vector3.Distance(p0, b.transform.position):F1} m");

            // B · contra la pared: se le obliga a andar de frente contra un muro y de lado pegado a él
            m.enabled = false;
            Vector3 wallPt = Vector3.zero, wallN = Vector3.zero;
            {
                Vector3 o = b.transform.position + Vector3.up * 1.2f; float bestD = 99f;
                for (int k = 0; k < 16; k++)
                {
                    Vector3 dd = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward;
                    if (Physics.Raycast(o, dd, out var h, 6f, 1, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.5f && h.distance < bestD) { bestD = h.distance; wallPt = h.point; wallN = h.normal; }
                }
            }
            wallN.y = 0f; wallN.Normalize();
            float pen0 = b.MaxWallPen;
            for (float t = 0f; t < 3.5f; t += Time.deltaTime) { b.Steer(-wallN * b.huntSpeed); yield return null; }
            Vector3 side = Vector3.Cross(Vector3.up, wallN);
            for (float t = 0f; t < 3f; t += Time.deltaTime) { b.Steer((side - wallN * 0.4f).normalized * b.walkSpeed); yield return null; }
            float gap = Physics.Raycast(b.transform.position + Vector3.up * 1.2f, -wallN, out var gh, 3f, 1, QueryTriggerInteraction.Ignore) ? gh.distance : 9f;
            b.Steer(Vector3.zero);
            yield return Shot("oyente_contra_la_pared", null, b.transform.position + Vector3.up * 1.2f);
            Check(b.MaxWallPen < 0.05f && gap > b.bodyRadius - 0.08f,
                  $"andando contra el muro no lo atraviesa: el cuerpo se queda a {gap:F2} m del muro, lo más que se mete una parte {b.MaxWallPen * 100f:F1} cm ({b.WallPushes} correcciones)");
            m.enabled = true;

            // C · esquinas: va a la sala del norte por el pasillo del oeste (dos recodos) y se asoma agarrado al canto
            SotanoNode north = null, south = null, start = null;
            foreach (var n in SotanoGraph.All)
            {
                if (n.name.Contains("sala_norte")) north = n;
                if (n.name.Contains("sala_sur")) south = n;
                if (n.name.Contains("inicio")) start = n;
            }
            int peeks0 = m.Peeks, grips0 = b.Grips; bool shotGrip = false;
            b.Teleport(start.Pos + Vector3.right * 1.5f, Quaternion.LookRotation(Vector3.right));
            m.Investigate(north.Pos, false);
            yield return Wait(60f, () =>
            {
                if (!shotGrip && b.Gripping && m.Now == OyenteMind.State.Peek) { shotGrip = true; StartCoroutine(GripShot()); }
                return shotGrip && !shooting && m.Peeks - peeks0 >= 2;
            });
            yield return Wait(0.5f);
            Check(m.Peeks - peeks0 >= 1 && b.Grips - grips0 >= 1 && b.MaxPeek > 0.6f,
                  $"se asoma en las esquinas ({m.Peeks - peeks0} veces) y se agarra al canto con el brazo largo ({b.Grips - grips0} veces)");

            // D · persecución y caída: corre hacia un ruido fuerte con la pierna corta fallando más de lo normal
            float fc = b.fallChance; b.fallChance = 0.6f;
            int falls0 = b.Falls; float downFor = 0f; bool shotFall = false, upAgain = false;
            // el ruido, en la sala más lejana (si las esquinas lo dejaron ya en la sala del sur, no habría carrera)
            SotanoNode far = south;
            foreach (var n in new[] { north, south, start })
                if (n != null && Vector3.Distance(n.Pos, b.transform.position) > Vector3.Distance(far.Pos, b.transform.position)) far = n;
            m.Investigate(far.Pos, true);
            yield return Wait(50f, () =>
            {
                if (b.Fallen) downFor += Time.deltaTime;
                if (!shotFall && b.Fallen && downFor > 0.9f) { shotFall = true; StartCoroutine(Shot("oyente_caido", null, b.transform.position + b.transform.forward * 0.6f + Vector3.up * 0.4f)); }
                if (b.Falls > falls0 && !b.Fallen) upAgain = true;
                return upAgain && !shooting;
            });
            b.fallChance = fc;
            Vector3 pUp = b.transform.position;
            yield return Wait(3f);
            Check(b.Falls > falls0 && downFor > 1.5f && upAgain, $"al perseguir se cae al suelo ({b.Falls - falls0} caída(s)), se queda {downFor:F1} s y se levanta");
            Check(b.MinHeadOverFloor > 0.15f && b.MinHeadOverFloor < 0.9f, $"al caer la radio llega a {b.MinHeadOverFloor:F2} m del suelo sin hundirse");
            Check(Vector3.Distance(pUp, b.transform.position) > 0.5f || m.Now != OyenteMind.State.Investigate, "tras levantarse sigue persiguiendo");

            // E · objetos ruidosos: el jugador pisa una lata y El Oyente lo oye
            SotanoRuidoso lata = null; float bd = 99f;
            foreach (var r in ruidosos) if (r.interval <= 0f) { float dd = Vector3.Distance(r.transform.position, b.transform.position); if (dd < bd) { bd = dd; lata = r; } }
            // El Oyente a unos 4 m de la lata, en el mismo pasillo (sin muros en medio)
            foreach (var dd in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                Vector3 lp = lata.transform.position + Vector3.up * 1f;
                if (!Physics.Raycast(lp, dd, 4.5f, 1, QueryTriggerInteraction.Ignore))
                {
                    m.enabled = false; yield return null;
                    b.Teleport(new Vector3(lp.x, 0f, lp.z) + dd * 4f, Quaternion.LookRotation(dd));
                    m.enabled = true; break;
                }
            }
            yield return Wait(1.5f);
            int heard0 = m.Heard, tot0 = SotanoRuidoso.Total;
            d.TeleportPlayer(lata.transform.position - Vector3.forward * 1.5f, Quaternion.identity);
            yield return null;
            d.TeleportPlayer(lata.transform.position, Quaternion.identity);
            yield return Wait(1f);
            Check(SotanoRuidoso.Total > tot0 && m.Heard > heard0, $"pisar «{lata.what}» hace ruido ({SotanoRuidoso.Total - tot0}) y El Oyente lo oye (estado {m.StateName})");
            d.TeleportPlayer(d.spawn.position, d.spawn.rotation);

            // F · un rato libre recorriendo pasillos y puertas
            yield return Wait(20f);
            // brazo largo con más movimiento (05-12): tantea muros y suelo, se lanza hacia ruidos y hacia lo que caza
            int g0 = b.Gropes;
            yield return Wait(25f, () => b.Gropes > g0 && b.Reaching);
            if (b.Reaching) yield return Shot("oyente_tantea_con_el_brazo");
            Check(b.Gropes > 0 && b.ArmReaches > 0, $"brazo largo: tantea paredes/suelo {b.Gropes} veces y se lanza hacia ruidos o lo que caza {b.ArmReaches} veces");
            Check(b.MaxWallPen < 0.05f, $"en toda la prueba ninguna parte (radio, brazos, cola, cables) entra en un muro más de {b.MaxWallPen * 100f:F1} cm");
            log.AppendLine($"INFO  peor caso: {b.WorstPenInfo}");
            log.AppendLine($"INFO  pasos {b.Steps}, tropiezos {b.Stumbles}, caídas {b.Falls}, esquinas {m.Peeks}, agarres {b.Grips}, correcciones de muro {b.WallPushes}");
            Finish();
        }

        /// <summary>Un sitio para la cámara con vista despejada (en los pasillos de 2 m, a lo largo del pasillo).</summary>
        Vector3 FreeView(Vector3 target)
        {
            Vector3 best = target + b.transform.forward * 2f + Vector3.up * 0.5f; float bestScore = -1f;
            for (int k = 0; k < 16; k++)
            {
                Vector3 d = Quaternion.Euler(0f, k * 22.5f, 0f) * b.transform.forward;
                float clear = Physics.Raycast(target + Vector3.up * 0.4f, d, out var h, 4f, 1, QueryTriggerInteraction.Ignore) ? h.distance : 4f;
                float useD = Mathf.Min(clear - 0.3f, 3.6f);
                float score = useD + 0.8f * Vector3.Dot(d, b.transform.forward) + 0.4f * Mathf.Abs(Vector3.Dot(d, b.transform.right));
                if (useD > 1.6f && score > bestScore) { bestScore = score; best = target + Vector3.up * 0.4f + d * useD; }
            }
            return best;
        }

        IEnumerator GripShot()
        {
            // desde el otro lado de la esquina: se ve la radio asomando y la mano en el canto
            Vector3 gp = b.GripPoint;
            Vector3 fromBody = gp - b.transform.position; fromBody.y = 0f; fromBody.Normalize();
            Vector3 from = gp + fromBody * 2.4f + Vector3.up * 0.4f;
            yield return Shot("oyente_asoma_esquina", from, gp + Vector3.up * 0.1f - fromBody * 0.4f);
            yield return Shot("oyente_asoma_esquina_lado");
        }

        void Finish()
        {
            OyenteBody.MeasurePen = false;
            log.AppendLine($"errores/excepciones: {errors}");
            if (errors > 0) fail++;
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            StartCoroutine(Quit());
        }

        IEnumerator Quit() { yield return new WaitForSecondsRealtime(1.5f); Application.Quit(); }
    }
}
