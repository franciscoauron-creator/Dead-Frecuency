// Probador · marcha de El Oyente (29-12-2026): -dfprobador <carpeta> -dfplan marcha. Lo pone en una pista lisa, le hace
// andar, parar, girar y correr, y mide desde fuera (mirando los huesos) lo natural que es el movimiento: si los pies
// resbalan, cuánto tiempo apoya los dos, si algo pega tirones. Deja marcha.csv, medidas y tiras de fotos de lado.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DeadFrequency.Sotano;
using UnityEngine;

namespace DeadFrequency
{
    public partial class Probador
    {
        struct Gait { public float t, yaw; public Vector3 root, pelvis, head, l, r, hand; public string part; }
        readonly List<Gait> gait = new List<Gait>();

        static Transform Bone(Transform r, string n) { foreach (var t in r.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }

        IEnumerator MeasureGait()
        {
            yield return Load(OyentePruebaTest.Scene);
            yield return WaitGame(1.5f);
            var mind = FindAnyObjectByType<OyenteMind>(); var b = mind != null ? mind.GetComponent<OyenteBody>() : null;
            if (b == null || !b.Ready) { Check("El Oyente está en la sala de pruebas con su rig", false); yield break; }
            mind.enabled = false; b.stumbleChance = 0f; b.fallChance = 0f;
            Random.InitState(7);
            // pista lisa lejos de todo
            Vector3 o = new Vector3(400f, 0f, 400f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = o + Vector3.down * 0.5f; floor.transform.localScale = new Vector3(60f, 1f, 60f);
            floor.GetComponent<Renderer>().sharedMaterial = FindAnyObjectByType<MeshRenderer>().sharedMaterial;
            var cg = new GameObject("CamMarcha"); var cam = cg.AddComponent<Camera>(); cam.depth = 60; cam.fieldOfView = 40f;
            DFRender.SetupPlayerCamera(cam);
            var l = DFLight.Add(new GameObject("LuzMarcha"), LightType.Spot, 5f);
            l.transform.SetParent(cg.transform, false); l.spotAngle = 80f; l.range = 20f;
            Transform pelvis = Bone(b.transform, "pelvis"), head = b.Head, fl = Bone(b.transform, "leg_L_knuckle"), fr = Bone(b.transform, "leg_R_knuckle"), tip = Bone(b.transform, "arm_long_06");

            Time.captureDeltaTime = 1f / 60f;   // siempre igual, vaya como vaya el equipo
            var strip = new List<Texture2D>();
            var parts = new (string n, float s, System.Func<float, Vector3> v)[]
            {
                ("quieto", 2f, t => Vector3.zero),
                ("andar", 9f, t => Vector3.forward * b.walkSpeed),
                ("parar", 2f, t => Vector3.zero),
                ("girar", 6f, t => (t < 3f ? Vector3.right : Vector3.back) * b.walkSpeed),
                ("correr", 7f, t => Vector3.left * b.huntSpeed),
                ("frenar", 1.5f, t => Vector3.zero),
            };
            b.Teleport(o + new Vector3(0f, 0f, -8f), Quaternion.identity);
            float ikMax = 0f;
            foreach (var p in parts)
            {
                b.SetMood(p.n == "correr" ? OyenteBody.Mood.Hunt : OyenteBody.Mood.Calm);
                int n = Mathf.RoundToInt(p.s * 60f);
                for (int f = 0; f < n; f++)
                {
                    b.Steer(p.v(f / 60f));
                    yield return new WaitForEndOfFrame();
                    gait.Add(new Gait { t = Time.time, yaw = b.transform.eulerAngles.y, root = b.transform.position, pelvis = pelvis.position, head = head.position, l = fl.position, r = fr.position, hand = tip.position, part = p.n });
                    ikMax = Mathf.Max(ikMax, b.LastIkError);
                    // cámara de lado
                    Vector3 dir = b.Velocity.sqrMagnitude > 0.2f ? b.Velocity.normalized : b.transform.forward;
                    cg.transform.position = b.transform.position + Vector3.Cross(Vector3.up, dir) * 4.6f + Vector3.up * 1.2f;
                    cg.transform.LookAt(b.transform.position + Vector3.up * 1.05f);
                    if ((p.n == "andar" || p.n == "correr" || p.n == "girar") && f >= 150 && f < 150 + 12 * 7 && (f - 150) % 7 == 0) strip.Add(DFFpsLog.ShotTex());
                }
                if (strip.Count > 0) { Strip("tira_" + p.n, strip); strip.Clear(); }
            }
            Time.captureDeltaTime = 0f;

            var ci = CultureInfo.InvariantCulture;
            var csv = new StringBuilder("parte;t;yaw;x;z;pelvis_y;cabeza_y;pieI_x;pieI_y;pieI_z;pieD_x;pieD_y;pieD_z;mano_y\n");
            foreach (var g in gait) csv.AppendLine(string.Join(";", new[] { g.part }.Concat(new[] { g.t, g.yaw, g.root.x, g.root.z, g.pelvis.y, g.head.y, g.l.x, g.l.y, g.l.z, g.r.x, g.r.y, g.r.z, g.hand.y }.Select(v => v.ToString("F4", ci)))));
            File.WriteAllText(Path.Combine(dir, "marcha.csv"), csv.ToString());

            float lowL = gait.Min(g => g.l.y), lowR = gait.Min(g => g.r.y);
            foreach (var part in new[] { "andar", "girar", "correr" })
            {
                var g = gait.Where(x => x.part == part).Skip(part == "girar" ? 0 : 90).ToList();
                int stance = 0, both = 0, air = 0; float slide = 0f, worst = 0f, bobMin = 9f, bobMax = -9f, headA = 0f, yawA = 0f, armA = 0f; int na = 0;
                for (int i = 1; i < g.Count; i++)
                {
                    Vector3 dl = g[i].l - g[i - 1].l, dr = g[i].r - g[i - 1].r; dl.y = dr.y = 0f;
                    bool sl = g[i].l.y < lowL + 0.05f && dl.magnitude * 60f < 0.6f, sr = g[i].r.y < lowR + 0.05f && dr.magnitude * 60f < 0.6f;
                    if (sl) { stance++; slide += dl.magnitude * 60f; worst = Mathf.Max(worst, dl.magnitude * 60f); }
                    if (sr) { stance++; slide += dr.magnitude * 60f; worst = Mathf.Max(worst, dr.magnitude * 60f); }
                    if (sl && sr) both++; if (!sl && !sr) air++;
                    bobMin = Mathf.Min(bobMin, g[i].pelvis.y); bobMax = Mathf.Max(bobMax, g[i].pelvis.y);
                    if (i < 2) continue;
                    headA += ((g[i].head - 2f * g[i - 1].head + g[i - 2].head) * 3600f).sqrMagnitude;
                    float ya = (Mathf.DeltaAngle(g[i - 1].yaw, g[i].yaw) - Mathf.DeltaAngle(g[i - 2].yaw, g[i - 1].yaw)) * 3600f; yawA += ya * ya;
                    armA += ((g[i].hand - 2f * g[i - 1].hand + g[i - 2].hand) * 3600f).sqrMagnitude; na++;
                }
                int m = g.Count - 1; float dist = 0f; for (int i = 1; i < g.Count; i++) dist += Vector3.Distance(g[i].root, g[i - 1].root);
                checks.AppendLine($"MEDIDA {part}: velocidad {dist / (m / 60f):F2} m/s, pie resbala {slide / Mathf.Max(1, stance) * 100f:F1} cm/s (peor {worst * 100f:F0}), dos apoyos {both * 100f / m:F0} %, ninguno {air * 100f / m:F0} %, " +
                               $"la cadera sube y baja {(bobMax - bobMin) * 100f:F1} cm, sacudida de cabeza {Mathf.Sqrt(headA / na):F0} m/s², de mano {Mathf.Sqrt(armA / na):F0} m/s², de giro {Mathf.Sqrt(yawA / na):F0} °/s²");
            }
            checks.AppendLine($"MEDIDA error máximo de la pierna {ikMax * 100f:F1} cm");
            Check("marcha medida entera, sin valores rotos", gait.Count > 1500 && !gait.Any(g => float.IsNaN(g.head.x + g.l.x + g.r.x)));
        }

        /// <summary>Junta las fotos recortadas en una hoja de 6 por fila.</summary>
        void Strip(string name, List<Texture2D> shotsIn)
        {
            const int W = 320, H = 360, C = 6; int rows = (shotsIn.Count + C - 1) / C;
            var sheet = new Texture2D(W * C, H * rows, TextureFormat.RGB24, false);
            for (int k = 0; k < shotsIn.Count; k++)
            {
                var s = shotsIn[k]; float sc = s.height / (float)H; var px = new Color[W * H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) px[y * W + x] = s.GetPixel(Mathf.RoundToInt(s.width / 2f + (x - W / 2) * sc), Mathf.RoundToInt(y * sc));
                sheet.SetPixels((k % C) * W, (rows - 1 - k / C) * H, W, H, px); Destroy(s);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), sheet.EncodeToJPG(88)); Destroy(sheet); shots++;
        }
    }
}
