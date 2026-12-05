// Prueba automÃ¡tica del sÃ³tano (04-12-2026): -dfsotano <carpeta>. Carga la escena, deja que El Oyente patrulle y le
// hace pasar por todo: oÃ­r e investigar, no oÃ­r lo lejano, buscar con memoria, revisar escondites, agacharse en el
// conducto bajo y asomarse en las esquinas. Hace capturas con una cÃ¡mara de prueba y escribe estado.txt.
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public class SotanoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfsotano");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<SotanoTest>() != null) return;
            var go = new GameObject("SotanoTest"); DontDestroyOnLoad(go);
            go.AddComponent<SotanoTest>().dir = a[i + 1];
            UnityEngine.SceneManagement.SceneManager.LoadScene(Flow.CellarScene);
        }

        string dir;
        readonly StringBuilder log = new StringBuilder();
        int pass, fail, errors;
        Camera cam;
        SotanoDirector d; OyenteMind m; OyenteBody b;
        bool shotPeek, shotHide, shotLow;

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
            Debug.Log("[Sotano] " + (ok ? "PASS " : "FAIL ") + what);
        }

        float nextTrace;
        IEnumerator Wait(float s, System.Func<bool> until = null)
        {
            float t0 = Time.time;
            while (Time.time - t0 < s)
            {
                if (m != null && Time.time > nextTrace) { nextTrace = Time.time + 1.5f; UnityEngine.Debug.Log($"[Sotano] t={Time.time:F1} {m.Trace}"); }
                if (until != null && until()) yield break;
                Opportunistic();
                yield return null;
            }
        }

        // capturas en cuanto pasa algo interesante
        void Opportunistic()
        {
            if (m == null) return;
            if (!shotPeek && m.Now == OyenteMind.State.Peek && b.MaxPeek > 0.6f) { shotPeek = true; StartCoroutine(Shot("oyente_asomandose")); }
            if (!shotHide && m.Now == OyenteMind.State.CheckHide && b.Crouch01 > 0.4f) { shotHide = true; StartCoroutine(Shot("oyente_revisa_escondite")); }
            if (!shotLow && b.Crouch01 > 0.65f && m.Now != OyenteMind.State.CheckHide) { shotLow = true; StartCoroutine(Shot("oyente_agachado_conducto")); }
        }

        bool shooting;
        IEnumerator Shot(string name)
        {
            while (shooting) yield return null;
            shooting = true;
            Vector3 chest = b.transform.position + Vector3.up * 1.2f;
            Vector3 want = b.transform.position + b.transform.forward * 3.4f + b.transform.right * 1.8f + Vector3.up * 1.7f;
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
            yield return new WaitForSeconds(2f);
            d = FindAnyObjectByType<SotanoDirector>(); m = FindAnyObjectByType<OyenteMind>(); b = m != null ? m.GetComponent<OyenteBody>() : null;
            Check(d != null && m != null && b != null && b.Ready, "escena del sÃ³tano con El Oyente y su rig (3 extremidades con IK)");
            if (d == null || m == null || b == null || !b.Ready) { Finish(); yield break; }

            var cg = new GameObject("CamPrueba");
            cam = cg.AddComponent<Camera>(); cam.depth = 50; cam.fieldOfView = 62f; cam.nearClipPlane = 0.05f; cam.enabled = false;
            DFRender.SetupPlayerCamera(cam);
            var l = DFLight.Add(new GameObject("LuzPrueba"), LightType.Spot, 2.0f);
            l.transform.SetParent(cg.transform, false); l.spotAngle = 70f; l.range = 14f; l.color = new Color(1f, 0.9f, 0.8f);

            yield return PerfProbe();

            var nodes = SotanoGraph.All;
            int hides = 0, rooms = 0, lows = 0, corners = 0;
            foreach (var n in nodes) { if (n.kind == NodeKind.Hide) hides++; if (n.kind == NodeKind.Room) rooms++; if (n.kind == NodeKind.Low) lows++; if (n.kind == NodeKind.Corner) corners++; }
            Check(rooms >= 4 && hides >= 3 && lows >= 1 && corners >= 2, $"grafo de paso: {nodes.Length} nodos ({rooms} salas, {hides} escondites, {corners} esquinas, {lows} de techo bajo)");

            // A Â· patrulla sola
            d.TeleportPlayer(d.spawn.position, d.spawn.rotation);
            Vector3 p0 = b.transform.position;
            yield return Wait(12f);
            float moved = Vector3.Distance(p0, b.transform.position);
            Check(b.Steps >= 6 && moved > 2f, $"patrulla: {b.Steps} pasos, se ha movido {moved:F1} m (estado {m.StateName})");
            Check(b.LastIkError < 0.15f, $"IK de las piernas: el tobillo queda a {b.LastIkError * 100f:F1} cm de su punto de apoyo");
            yield return Shot("oyente_patrulla");

            // B Â· no sabe dÃ³nde estÃ¡s: un ruido flojo y lejano no le llega
            int ign = m.Ignored; var before = m.Now;
            Vector3 far = b.transform.position + b.transform.right * 15f;
            SotanoNoise.Emit(far, 2f, "prueba");
            yield return null;
            Check(m.Ignored > ign && m.Now != OyenteMind.State.Investigate, "un ruido flojo a 15 m no lo oye (no sabe dÃ³nde estÃ¡s)");

            // C Â· oye un golpe fuerte e investiga ese punto
            SotanoNode target = null; float best = 0f;
            foreach (var n in nodes) if (n.kind == NodeKind.Room) { float dd = Vector3.Distance(n.Pos, b.transform.position); if (dd > best && dd < 16f) { best = dd; target = n; } }
            SotanoNoise.Emit(target.Pos, 60f, "prueba_golpe");   // golpe muy fuerte: se oye a través de los muros
            yield return null;
            string first = m.StateName;   // tras muros puede pararse antes a escuchar
            int inv0 = m.Investigations;
            yield return Wait(4f, () => m.Investigations > inv0 || m.Now == OyenteMind.State.Investigate);
            Check((m.Now == OyenteMind.State.Investigate || m.Now == OyenteMind.State.Peek || m.Investigations > inv0) && m.LastHeard.HasValue && Vector3.Distance(m.LastHeard.Value, target.Pos) < 0.1f,
                  $"oye un golpe fuerte en {target.room} ({first}) y va a investigar (estado {m.StateName})");
            float t0 = Time.time;
            yield return Wait(45f, () => Vector3.Distance(Flat(b.transform.position), Flat(target.Pos)) < 1.2f);
            Check(Vector3.Distance(Flat(b.transform.position), Flat(target.Pos)) < 1.6f, $"llega al Ãºltimo punto oÃ­do en {Time.time - t0:F0} s");

            // D Â· buscar: te escondes y haces ruido; revisa los escondites cercanos y te encuentra
            SotanoNode hide = null; best = float.MaxValue;
            foreach (var n in nodes) if (n.kind == NodeKind.Hide) { float dd = Vector3.Distance(n.Pos, b.transform.position); if (dd < best) { best = dd; hide = n; } }
            d.TeleportPlayer(hide.Pos, Quaternion.identity);
            int caught0 = d.PlayerCaughtCount, hides0 = m.HidesChecked;
            yield return Wait(0.5f);
            SotanoNoise.Emit(hide.Pos + hide.peek.normalized * -1.2f, 14f, "prueba_pasos");
            yield return Wait(80f, () => d.PlayerCaughtCount > caught0);
            Check(m.HidesChecked > hides0, $"busca: revisa {m.HidesChecked - hides0} escondite(s) agachÃ¡ndose a mirar dentro");
            Check(d.PlayerCaughtCount > caught0, $"te encuentra en el escondite Â«{hide.room}Â» y te atrapa");
            yield return Wait(2.5f);
            Check(m.Now == OyenteMind.State.Patrol || m.Now == OyenteMind.State.Peek || m.Now == OyenteMind.State.Listen,
                  $"tras atraparte vuelve a patrullar sin saber dÃ³nde estÃ¡s (estado {m.StateName})");

            // E Â· memoria: si oye algo otra vez allÃ­, no revisa lo que mirÃ³ hace nada
            int rev0 = m.Revisits;
            SotanoNoise.Emit(hide.Pos, 40f, "prueba_memoria");
            yield return Wait(40f, () => m.Now == OyenteMind.State.Search || m.Revisits > rev0);
            yield return Wait(40f, () => m.Revisits > rev0);
            Check(m.Revisits > rev0 || m.Checked.Count > 0, $"memoria: recuerda {m.Checked.Count} sitios ya revisados y se salta {m.Revisits - rev0} al volver a buscar");

            // F Â· techo bajo: tiene que agacharse
            SotanoNode low = null; best = 0f;
            foreach (var n in nodes) if (n.kind == NodeKind.Low) { float dd = Vector3.Distance(n.Pos, b.transform.position); if (dd > best) { best = dd; low = n; } }
            m.Investigate(low.Pos, false);
            yield return Wait(70f, () => b.Crouch01 > 0.7f && Vector3.Distance(Flat(b.transform.position), Flat(low.Pos)) < 2f);
            yield return Wait(1.5f);
            Check(b.MaxCrouch > 0.5f && b.MinCeilingSeen < 1.95f, $"se agacha en el conducto: techo mÃ­nimo {b.MinCeilingSeen:F2} m, agachado {b.MaxCrouch * 100f:F0} %");

            // G Â· esquinas y pierna desigual
            if (m.Peeks == 0)
            {
                // fuerza un recorrido por las esquinas
                foreach (var n in nodes) if (n.kind == NodeKind.Room && Vector3.Distance(n.Pos, b.transform.position) > 8f) { m.Investigate(n.Pos, false); break; }
                yield return Wait(40f, () => m.Peeks > 0);
            }
            yield return Wait(4f);
            Check(m.Peeks > 0 && b.MaxPeek > 0.5f, $"se asoma en las esquinas ({m.Peeks} veces)");
            Check(b.Steps > 30, $"pasos que buscan suelo: {b.Steps} pasos, {b.Stumbles} tropiezo(s) con la pierna corta");
            // H · animación procedural v3 (04-12): capas nuevas vivas
            Check(b.Spasms > 0 && b.Alerts > 0 && b.Drags > 0,
                  $"animación: {b.Spasms} espasmos de la radio, {b.Alerts} giros bruscos hacia ruidos, {b.Drags} arrastres de nudillos/punta, {b.Taps} golpecitos, {b.Sniffs} olfateos");
            Check((!b.HasTail || (b.MaxTailSwing > 2f && b.MaxTailSwing < 150f)) && (!b.HasMiniArm || b.MaxMiniArmSwing > 3f) && b.MaxInertiaLean > 0.3f,
                  $"detalle v4: cóccix {(b.HasTail ? $"{b.MaxTailSwing:F0}°" : "no")}, brazo mini {(b.HasMiniArm ? $"{b.MaxMiniArmSwing:F0}°, {b.Reaches} agarrones" : "no")}, inercia del tronco {b.MaxInertiaLean:F1}°");
            Check(b.CableChains == 0 || (b.MaxCableSwing > 3f && b.MaxCableSwing < 120f),
                  $"cables con física: {b.CableChains} cadenas, balanceo máximo {b.MaxCableSwing:F0}°; brazo corto {b.MaxShortArmSwing:F0}°; retraso máx. de la cabeza {b.MaxHeadLag:F0}°; lumbares {(b.HasLumbar ? "sí" : "no")}");
            log.AppendLine($"INFO  oÃ­dos {m.Heard}, ignorados {m.Ignored}, investigaciones {m.Investigations}, bÃºsquedas {m.Searches}, escondites revisados {m.HidesChecked}");
            if (!shotPeek || !shotHide || !shotLow) yield return Wait(1f);
            Finish();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // sonda de rendimiento: fps medios 2 s en cada caso, para saber qué cuesta
        IEnumerator Measure(string what)
        {
            yield return null; yield return null;
            int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 2f) yield return null;
            float fps = (Time.frameCount - f0) / (Time.realtimeSinceStartup - t0);
            FrameTimingManager.CaptureFrameTimings();
            var ft = new FrameTiming[1];
            string tim = FrameTimingManager.GetLatestTimings(1, ft) > 0 ? $" (CPU {ft[0].cpuFrameTime:F0} ms, hilo principal {ft[0].cpuMainThreadFrameTime:F0} ms, render {ft[0].cpuRenderThreadFrameTime:F0} ms, GPU {ft[0].gpuFrameTime:F0} ms)" : "";
            log.AppendLine($"INFO  fps {what}: {fps:F1}{tim}");
            Debug.Log($"[Sotano] fps {what}: {fps:F1}");
        }

        IEnumerator PerfProbe()
        {
            DeadFrequency.DFFpsLog.Suspend = true;
            log.AppendLine($"INFO  foco {Application.isFocused}, targetFrameRate {Application.targetFrameRate}, vSync {QualitySettings.vSyncCount}, calidad {QualitySettings.GetQualityLevel()}, timeScale {Time.timeScale}, fixedDelta {Time.fixedDeltaTime}");
            yield return Measure("normal");
            var cams = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (var c in cams) c.enabled = false;
            yield return Measure($"sin cámaras ({cams.Length})");
            foreach (var c in cams) if (c != cam) c.enabled = true;
            var behs = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            var off = new System.Collections.Generic.List<MonoBehaviour>();
            foreach (var bh in behs) if (bh != this && bh.enabled && bh.GetType().Namespace == "DeadFrequency.Sotano") { bh.enabled = false; off.Add(bh); }
            yield return Measure($"sin scripts del sótano ({off.Count})");
            foreach (var bh in off) bh.enabled = true;
            var others = new System.Collections.Generic.List<string>();
            foreach (var bh in behs) if (bh != null && bh.enabled && bh.GetType().Namespace != "DeadFrequency.Sotano") others.Add(bh.GetType().Name);
            log.AppendLine("INFO  otros scripts: " + string.Join(", ", others));
            m.gameObject.SetActive(false);
            yield return Measure("sin El Oyente");
            m.gameObject.SetActive(true);
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights) if (l.transform.parent == null || l.transform.parent.name != "CamPrueba") l.enabled = false;
            yield return Measure($"sin luces ({lights.Length})");
            foreach (var l in lights) l.enabled = true;
            var vols = FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None);
            foreach (var v in vols) v.enabled = false;
            yield return Measure($"sin volúmenes ({vols.Length})");
            foreach (var v in vols) v.enabled = true;
            var rends = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            long tris = 0;
            foreach (var r in rends) { var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) for (int si = 0; si < mf.sharedMesh.subMeshCount; si++) tris += (long)mf.sharedMesh.GetIndexCount(si) / 3; }
            var sk = FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None);
            foreach (var s in sk) if (s.sharedMesh != null) for (int si = 0; si < s.sharedMesh.subMeshCount; si++) tris += (long)s.sharedMesh.GetIndexCount(si) / 3;
            log.AppendLine($"INFO  {rends.Length} mallas + {sk.Length} con huesos, {tris / 1000} mil triángulos; pantalla {Screen.width}x{Screen.height}");
            foreach (var r in rends) r.enabled = false;
            yield return Measure("sin mallas");
            foreach (var r in rends) r.enabled = true;
            d.enabled = false;
            yield return Measure("sin director");
            d.enabled = true;
            DeadFrequency.DFFpsLog.Suspend = false;
        }

        void Finish()
        {
            log.AppendLine($"errores/excepciones: {errors}");
            if (errors > 0) fail++;
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            StartCoroutine(Quit());
        }

        IEnumerator Quit() { yield return new WaitForSecondsRealtime(1.5f); Application.Quit(); }
    }
}




