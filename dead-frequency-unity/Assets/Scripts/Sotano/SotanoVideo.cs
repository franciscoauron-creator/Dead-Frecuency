// Vídeo del sótano (04-12-2026): -dfsotanovideo <carpeta>. Graba fotogramas a 30 fps de tiempo de juego
// (Time.captureFramerate, así sale fluido aunque el PC vaya lento) con una cámara de espectador que sigue a El Oyente
// y luces de apoyo para que se vea. Escenas: patrulla, se para a escuchar, se asoma en una esquina, se agacha en el
// conducto y revisa un escondite (te atrapa). Luego Blender monta el mp4 (Arte\nuevo\scripts\sotano_video.py).
using System.Collections;
using System.IO;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public class SotanoVideo : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfsotanovideo");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<SotanoVideo>() != null) return;
            var go = new GameObject("SotanoVideo"); DontDestroyOnLoad(go);
            go.AddComponent<SotanoVideo>().dir = a[i + 1];
            UnityEngine.SceneManagement.SceneManager.LoadScene(Flow.CellarScene);
        }

        string dir;
        int frame;
        bool recording;
        Camera cam;
        SotanoDirector d; OyenteMind m; OyenteBody b;
        Vector3 camPos;
        bool snap = true;
        float side = 1f;
        readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
        const int MaxFrames = 30 * 50;

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "f_*.png")) File.Delete(f);
            yield return new WaitForSeconds(2f);
            d = FindAnyObjectByType<SotanoDirector>(); m = FindAnyObjectByType<OyenteMind>(); b = m != null ? m.GetComponent<OyenteBody>() : null;
            if (d == null || m == null || b == null) { File.WriteAllText(Path.Combine(dir, "estado.txt"), "FAIL  falta la escena\n"); Application.Quit(); yield break; }
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;

            var cg = new GameObject("CamVideo");
            cam = cg.AddComponent<Camera>(); cam.depth = 50; cam.fieldOfView = 58f; cam.nearClipPlane = 0.05f;
            DFRender.SetupPlayerCamera(cam);
            var spot = DFLight.Add(new GameObject("LuzVideo"), LightType.Spot, 3.2f);
            spot.transform.SetParent(cg.transform, false); spot.spotAngle = 75f; spot.range = 16f; spot.color = new Color(1f, 0.88f, 0.78f);
            var fill = DFLight.Add(new GameObject("LuzRelleno"), LightType.Point, 1.4f);
            fill.range = 6f; fill.color = new Color(1f, 0.6f, 0.5f);
            fill.transform.SetParent(b.transform, false); fill.transform.localPosition = new Vector3(0.8f, 3.0f, 0.6f);

            var nodes = SotanoGraph.All;
            Time.captureFramerate = 30;
            recording = true;

            // 1 · patrulla
            Cut(-1f);
            yield return Until(7f, null);
            log.AppendLine($"patrulla: {m.StateName}");

            // 2 · un ruido flojo cerca: se para a escuchar y luego va a mirar
            Vector3 np = b.transform.position + b.transform.right * 3.5f + b.transform.forward * 2f;
            SotanoNoise.Emit(np, 5f, "video");
            yield return Until(6f, null);
            log.AppendLine($"escucha: {m.StateName}");

            // 2b · primer plano (animación v3): quieto, respira, olfatea; un golpe detrás le hace girar la radio de golpe
            close = true; Cut(1f);
            yield return Until(4f, null);
            SotanoNoise.Emit(b.transform.position - b.transform.forward * 3f + b.transform.right * 1.5f, 6f, "video");
            yield return Until(5f, null);
            close = false;
            log.AppendLine($"primer plano: espasmos {b.Spasms}, olfateos {b.Sniffs}, giros {b.Alerts}");

            // 3 · esquina: le pongo antes de una y le mando al otro lado
            SotanoNode corner = null, from = null, to = null;
            foreach (var n in nodes)
            {
                if (n.kind != NodeKind.Corner || n.links.Count < 2) continue;
                corner = n; from = n.links[0]; to = n.links[1]; break;
            }
            if (corner != null)
            {
                m.ResetAfterCatch(from.Pos, Quaternion.LookRotation(Flat(corner.Pos - from.Pos)));
                m.Investigate(to.Pos, false);
                Cut(1f);
                int p0 = m.Peeks;
                yield return Until(9f, () => m.Peeks > p0 && m.Now != OyenteMind.State.Peek);
                yield return Until(1f, null);
                log.AppendLine($"esquina: asomadas {m.Peeks - p0}");
            }

            // 4 · conducto de techo bajo
            SotanoNode low = null;
            foreach (var n in nodes) if (n.kind == NodeKind.Low && n.links.Count >= 2) { low = n; break; }
            if (low != null)
            {
                SotanoNode a = low.links[0], c2 = low.links[low.links.Count - 1];
                m.ResetAfterCatch(a.Pos, Quaternion.LookRotation(Flat(low.Pos - a.Pos)));
                m.Investigate(c2.Pos, false);
                Cut(-1f);
                yield return Until(9f, () => b.Crouch01 > 0.6f && Vector3.Distance(Flat(b.transform.position), Flat(low.Pos)) < 0.8f);
                yield return Until(2.5f, null);
                log.AppendLine($"conducto: agachado {b.MaxCrouch * 100f:F0} %");
            }

            // 5 · escondite: estás dentro, haces ruido, lo revisa y te atrapa
            SotanoNode hide = null;
            foreach (var n in nodes) if (n.kind == NodeKind.Hide) { hide = n; break; }
            if (hide != null)
            {
                Vector3 outside = hide.Pos - hide.peek.normalized * 4.5f;
                var near = SotanoGraph.Nearest(outside, true, 1, true);
                m.ResetAfterCatch(near.Pos, Quaternion.LookRotation(Flat(hide.Pos - near.Pos)));
                d.TeleportPlayer(hide.Pos, Quaternion.identity);
                SotanoNoise.Emit(hide.Pos - hide.peek.normalized * 1.4f, 12f, "video");   // el ruido, delante del escondite
                Cut(1f);
                int c0 = d.PlayerCaughtCount;
                yield return Until(14f, () => d.PlayerCaughtCount > c0);
                yield return Until(0.7f, null);
                log.AppendLine($"escondite: revisados {m.HidesChecked}, atrapado {d.PlayerCaughtCount > c0}");
            }

            recording = false;
            Time.captureFramerate = 0;
            log.Insert(0, (frame > 300 ? "PASS" : "FAIL") + $"  {frame} fotogramas a 30 fps ({frame / 30f:F1} s)\n");
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        void Cut(float s) { snap = true; side = s; }
        bool close;

        IEnumerator Until(float seconds, System.Func<bool> done)
        {
            float t0 = Time.time;
            while (Time.time - t0 < seconds && frame < MaxFrames)
            {
                if (done != null && done()) yield break;
                yield return null;
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 1e-4f ? Vector3.forward : v; }

        void LateUpdate()
        {
            if (!recording || b == null) return;
            Vector3 chest = b.transform.position + Vector3.up * 1.25f;
            // varias posiciones posibles (delante-lado, lado, detrás...): la que quede más lejos sin muro en medio
            Vector3 f = b.transform.forward, r = b.transform.right * side;
            float k = close ? 0.6f : 1f;   // primer plano: más cerca
            Vector3[] offs = { (f * 3.6f + r * 2.6f) * k, (r * 3.8f + f * 1.2f) * k, f * 4.2f * k, (-f * 3.6f + r * 2.2f) * k, (-r * 3.6f + f * 1.5f) * k, -f * 4f * k };
            Vector3 want = chest; float bestD = -1f;
            foreach (var o in offs)
            {
                Vector3 p = b.transform.position + o + Vector3.up * 1.8f;
                float dist = Vector3.Distance(chest, p);
                if (Physics.Linecast(chest, p, out var hit, 1, QueryTriggerInteraction.Ignore)) { p = hit.point + (chest - p).normalized * 0.3f; dist = Vector3.Distance(chest, p); }
                if (dist > bestD + 0.4f) { bestD = dist; want = p; }
                if (dist > 3.4f * k) break;   // la primera buena basta (así no salta de un sitio a otro)
            }
            bool cut = snap; snap = false;
            camPos = cut ? want : Vector3.Lerp(camPos, want, 1f - Mathf.Exp(-Time.deltaTime * 2.5f));
            // al moverse suavemente no puede quedarse detrás de un muro: si algo tapa al Oyente, se acerca
            if (Physics.Linecast(chest, camPos, out var block, 1, QueryTriggerInteraction.Ignore))
                camPos = block.point + (chest - camPos).normalized * 0.3f;
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(chest - camPos), cut ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 6f));
            DeadFrequency.DFFpsLog.Shot(Path.Combine(dir, $"f_{frame:0000}.png"));
            frame++;
        }
    }
}
