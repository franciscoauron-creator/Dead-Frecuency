// Prueba -dfoperador <carpeta> (con -dfnight 4 o 10): el Operador en sus siete salas visto por la cámara de cada una, y sus reglas:
// tira la cámara, si se reinicia con él dentro cae otra vez, si se reinicia cuando se ha ido aguanta, nunca entra en el generador ni en las cámaras de las puertas,
// no pasa de dos cámaras caídas y no mata.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class OperadorTest : MonoBehaviour
    {
        string dir; int errs; readonly StringBuilder log = new StringBuilder();
        CamPanel panel; CctvController cctv; OfficeController office; Operador op;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dfoperador");
            if (i < 0 || i + 1 >= a.Length) return;
            var g = new GameObject("OperadorTest"); DontDestroyOnLoad(g); var t = g.AddComponent<OperadorTest>(); t.dir = a[i + 1]; Directory.CreateDirectory(t.dir);
        }

        void Check(string n, bool b) { string l = (b ? "PASS  " : "FAIL  ") + n; log.AppendLine(l); Debug.Log("[OperadorTest] " + l); }
        void Fin()
        {
            Time.timeScale = 1f;
            Check("errores/excepciones: " + errs, errs == 0);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString()); Application.Quit();
        }
        IEnumerator Foto(string n)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, n + ".jpg"), t.EncodeToJPG(88)); Destroy(t);
        }
        /// <summary>Espera (en tiempo de juego) a que se cumpla algo.</summary>
        IEnumerator Hasta(Func<bool> f, float max) { float t = Time.time + max; while (!f() && Time.time < t) yield return null; }
        /// <summary>Reinicia una cámara como lo haría el jugador: de cara al cuadro y con su pulsador.</summary>
        IEnumerator Reiniciar(string room)
        {
            office.SetTablet(false); yield return Hasta(() => !office.CamerasUp && office.TabletRaise <= 0f, 3f);
            office.DebugSetYaw(180f); yield return new WaitForSeconds(0.3f);
            bool hecho = false; Action<string> on = r => hecho |= r == room; panel.Restarted += on;
            panel.DebugPress(CctvMap.Cameras.First(c => c.room == room).id);
            yield return Hasta(() => hecho, CamPanel.RestartTime + 3f); panel.Restarted -= on;
            Check("el cuadro reinicia la cámara de " + room, hecho);
            office.DebugSetYaw(0f);
        }
        IEnumerator Mirar(string room)
        {
            office.SetTablet(true); cctv.Select(CctvMap.Cameras.First(c => c.room == room).id);
            yield return Hasta(() => office.TabletRaise >= 1f, 3f); yield return new WaitForSeconds(0.5f);
        }

        PowerSystem power; Vector3 dondePeor;
        // la prueba no baja al generador: sin esto se funden los fusibles y la noche acaba en «Sin energía»
        void Update() { if (power != null) foreach (Fuse f in Enum.GetValues(typeof(Fuse))) power.DebugSetWear(f, 0f); }
        /// <summary>-dfmitad 1 / 2: medias salas cada una, para pasarlas a la vez. 3: solo suelto. Sin ella, todo.</summary>
        static int Mitad { get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dfmitad"); return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int n) ? n : 0; } }

        /// <summary>Graba los huesos (15 por segundo) mientras llega, filma, te mira y se va, para revisar la animación en Blender sin tarjeta
        /// gráfica (herramientas/operador_anim.py).</summary>
        IEnumerator Huesos()
        {
            Time.captureDeltaTime = 1f / 30f;
            var sm = op.Cuerpo.GetComponentInChildren<SkinnedMeshRenderer>(true); var bs = sm.bones; var bp = sm.sharedMesh.bindposes;
            op.DebugEntrar(NightData.Vestibulo, false, 5f); cctv.CamPose(NightData.Vestibulo, out Vector3 cam, out _);
            using (var w = new StreamWriter(Path.Combine(dir, "huesos.txt")))
            {
                var c = System.Globalization.CultureInfo.InvariantCulture; w.WriteLine(string.Join("|", bs.Select(x => x.name))); w.WriteLine(string.Format(c, "{0} {1} {2}", cam.x, cam.y, cam.z));
                bool salio = false; float t0 = Time.time, fuera0 = 0f;
                while (Time.time - t0 < 45f)
                {
                    yield return new WaitForEndOfFrame();
                    if (op.State == Operador.Fase.Dentro && !salio) { salio = true; yield return new WaitForSeconds(1.5f); op.DebugSalir(); fuera0 = Time.time; }
                    if (salio && Time.time - fuera0 > 4f) break;
                    if (Time.frameCount % 2 != 0) continue;
                    var p = op.Cuerpo.transform.position; var s = new StringBuilder(string.Format(c, "{0} {1:F4} {2:F4} {3:F4} {4:F2}", op.State, p.x, p.y, p.z, op.Cuerpo.Piloto));
                    for (int i = 0; i < bs.Length; i++) { var m = bs[i].localToWorldMatrix * bp[i]; for (int k = 0; k < 12; k++) s.Append(' ').Append(m[k / 4, k % 4].ToString("F5", c)); }
                    w.WriteLine(s);
                }
            }
            Time.captureDeltaTime = 0f; Check("huesos grabados", true);
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) { if (errs++ < 5) log.AppendLine("error: " + m + "\n" + s); } };
            float t0 = Time.realtimeSinceStartup;
            while ((NightDirector.Instance == null || !NightDirector.Instance.Started) && Time.realtimeSinceStartup - t0 < 200f) yield return null;
            op = Operador.Current; panel = CamPanel.Current; cctv = FindAnyObjectByType<CctvController>(); office = Night.Office as OfficeController;
            Check("la noche arranca con el Operador", op != null && op.Cuerpo != null);
            if (op == null || op.Cuerpo == null || panel == null || cctv == null || office == null) { Fin(); yield break; }
            var ai = FindAnyObjectByType<AISystem>(); power = FindAnyObjectByType<PowerSystem>(); int mitad = Mitad, num = 0;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
           
            yield return new WaitForSeconds(0.6f);
            Check("las cámaras no se caen solas: las tira él", !panel.RandomFalls);

            yield return Hasta(() => op.Ruta.Lista, 60f); Check("calcula por dónde puede andar", op.Ruta.Lista);
            if (mitad == 4)
            {
                yield return null; yield return null;
                foreach (var c in CctvMap.Cameras.Where(x => !Operador.Vetadas.Contains(x.room))) Check(c.room + ": " + op.DebugSitios(c.room) + " sitios", op.DebugSitios(c.room) > 0);
                var m = new System.Collections.Generic.List<Vector3>(); var l = new System.Collections.Generic.List<Vector3>();
                foreach (var a in CctvMap.Cameras) foreach (var c in CctvMap.Cameras)
                    {
                        if (string.CompareOrdinal(a.room, c.room) >= 0 || Operador.Vetadas.Contains(a.room) || Operador.Vetadas.Contains(c.room)) continue;
                        var p = op.DebugSitio(a.room); var q = op.DebugSitio(c.room); if (p == null || q == null) continue;
                        m.Add(p.Value); m.Add(q.Value); var r = op.Ruta.Camino(p.Value, q.Value); Check("se va andando de " + a.room + " a " + c.room, r != null); if (r == null) continue;
                        for (int i = 1; i < r.Count; i++) for (float f = 0f; f < 1f; f += 0.05f) l.Add(Vector3.Lerp(r[i - 1], r[i], f));
                    }
                { var t = op.Ruta.Plano(m, l, op.Zona); File.WriteAllBytes(Path.Combine(dir, "plano.png"), t.EncodeToPNG()); }
                Fin(); yield break;
            }
            if (mitad == 5) { yield return Hasta(() => op.Zona > 0, 10f); yield return new WaitForSeconds(1f); yield return Huesos(); Fin(); yield break; }
            // 1) Las siete salas: se le ve entero por la cámara de cada una, y al acabar está mirando a esa cámara
            foreach (var c in CctvMap.Cameras.Where(x => !Operador.Vetadas.Contains(x.room)))
            {
                num++; if (mitad == 3 || (mitad == 1 && num > 4) || (mitad == 2 && num <= 4)) continue;
                yield return Mirar(c.room);
                op.DebugEntrar(c.room); for (int k = 0; k < 4; k++) { yield return new WaitForSeconds(1.3f); if (op.State == Operador.Fase.Anda) yield return Foto("anda_" + c.id + "_" + k); }
                yield return Hasta(() => op.State == Operador.Fase.Filma, 25f); yield return new WaitForSeconds(1.5f);
                Vector3 cara = op.Cuerpo.Lente, vp = cctv.FeedCamera.WorldToViewportPoint(cara), cam = cctv.FeedCamera.transform.position;
                bool cuadro = vp.z > 0f && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.97f, libre = !Physics.Linecast(cam, cara, out RaycastHit h);
                bool mapa = vp.x > 0.66f && vp.y < 0.5f; Check($"CAM {c.id}: no lo tapa el mapa del monitor", !mapa);
                Check($"CAM {c.id} ({c.room}): se le ve {vp.ToString("F2")}{(libre ? "" : ", tapado por " + h.collider.name)}, {op.DebugSitios(c.room)} sitios", cuadro && libre);
                yield return Foto("sala_" + c.id + "_filma");
                op.DebugSalir(); yield return Hasta(() => op.State == Operador.Fase.Mira, 2f);
                yield return new WaitForSeconds(1.7f);
                float ang = Vector3.Angle(op.Cuerpo.LenteDir, cam - op.Cuerpo.Lente);
                Check($"CAM {c.id}: gira la cabeza hacia la cámara (a {ang:F0}° del centro)", ang < 14f);
                bool on = false, off = false; for (float t = Time.time + 0.7f; Time.time < t;) { on |= op.Cuerpo.Piloto > 0.9f; off |= op.Cuerpo.Piloto < 0.1f; if (on && op.Cuerpo.Piloto > 0.9f) { yield return Foto("sala_" + c.id + "_mira"); on = true; } yield return null; }
                Check("CAM " + c.id + ": el piloto parpadea", on && off);
                yield return Hasta(() => panel.IsDown(c.room), 3f);
                Check("CAM " + c.id + ": la cámara se cae", panel.IsDown(c.room));
                yield return new WaitForSeconds(0.4f);
                if (c.id == "1C") yield return Foto("caida_" + c.id);

                if (c.id == "1C" || c.id == "3A")
                {
                    // 2) Reiniciarla con él dentro: vuelve la imagen, se le ve, y cae otra vez
                    int r0 = op.Redrops; yield return Reiniciar(c.room);
                    Check("vuelve la imagen con él dentro", !panel.IsDown(c.room));
                    yield return Mirar(c.room); yield return Foto("reinicio_" + c.id);
                    yield return Hasta(() => op.Redrops > r0, 12f);
                    Check("y se vuelve a caer porque sigue ahí", op.Redrops == r0 + 1 && panel.IsDown(c.room));
                }
                // 3) Cuando se ha ido, reiniciarla sirve
                op.DebugSalir(); yield return Hasta(() => op.Room != c.room, 20f);
                Check("CAM " + c.id + ": se va de la sala", op.Room != c.room);
                yield return Reiniciar(c.room); yield return new WaitForSeconds(2f);
                Check("CAM " + c.id + ": reiniciada sin él, aguanta", !panel.IsDown(c.room));
            }

            if (mitad == 1 || mitad == 2) { Fin(); yield break; }
            // 4) Suelto y deprisa: recorre las salas por su cuenta, andando
            office.SetTablet(false); op.Visitadas.Clear(); float tapadoT = 0f, racha = 0f, peorRacha = 0f, totalT = 0f; int d0 = op.Drops, maxDown = 0, sinVer = 0, apariciones = 0; bool estaba = op.Cuerpo.gameObject.activeSelf;
            var rastro = new System.Collections.Generic.List<Vector3>(); Vector3 ult = op.Cuerpo.transform.position; float mira = 0f;
            Time.timeScale = 6f; float fin = Time.time + 420f, otra = 0f;
            var clock = FindAnyObjectByType<NightClock>();
            while (Time.time < fin && clock != null && clock.Running && NightDirector.Instance.Playing)
            {
                maxDown = Mathf.Max(maxDown, panel.DownCount);
                bool esta = op.Cuerpo.gameObject.activeSelf;
                if (esta && !estaba) { apariciones++; Check("aparece donde no lo ve ninguna cámara", !op.Ruta.AlgunaCamaraLoVe(op.Cuerpo.transform.position)); }
                estaba = esta;
                if (clock.Hour >= 1f)
                {
                    totalT += Time.deltaTime; bool ve = esta && op.Ruta.Localizable(op.Cuerpo.transform.position);
                    if (ve) racha = 0f; else { racha += Time.deltaTime; tapadoT += Time.deltaTime; if (racha > peorRacha) { peorRacha = racha; dondePeor = op.Cuerpo.transform.position; } }
                }
                if (esta && Time.time > mira) { mira = Time.time + 0.4f; Vector3 p = op.Cuerpo.transform.position; rastro.Add(p); foreach (string z in Operador.Vetadas) if (op.LoVe(z, p)) sinVer++; }
                // un jugador que reinicia lo que puede de vez en cuando
                if (Time.time > otra) { otra = Time.time + 12f; office.DebugSetYaw(180f); var x = CctvMap.Cameras.FirstOrDefault(c => panel.IsDown(c.room) && !panel.IsRestarting(c.room)); if (x.id != null) panel.DebugPress(x.id); }
                // noche 5: el código del directo se teclea a los pocos segundos, y el Locutor sigue apartado cuando el jefe lo suelta
                if (NightDirector.Instance.Boss is OnAirBoss jefe5)
                {
                    foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
                    if (jefe5.Live && jefe5.TimeLeft < OnAirBoss.SegmentTime - 15f) { foreach (char k in jefe5.DebugCode) jefe5.Press(k.ToString()); jefe5.Press("OK"); }
                }
                yield return null;
            }
            Debug.Log($"[OperadorTest] fin del rato suelto: quedaban {fin - Time.time:F0} s, hora {clock.Hour:F1}, jugando {NightDirector.Instance.Playing}, muerte {NightDirector.DeathCause}");
            { var t = op.Ruta.Plano(op.Visitadas.Count > 0 ? new[] { op.Cuerpo.transform.position } : new Vector3[0], rastro); File.WriteAllBytes(Path.Combine(dir, "plano.png"), t.EncodeToPNG()); Destroy(t); }
            Check($"desde la 1 AM está en alguna cámara: fuera de la vista {tapadoT:F1} s de {totalT:F0} s, lo más {peorRacha:F1} s seguidos", totalT > 30f && peorRacha < 3f);
            Debug.Log("[OperadorTest] el peor pie: " + op.Cuerpo.PeorPie);
            Debug.Log($"[OperadorTest] el peor hueco, en {dondePeor}");
            Check("solo aparece una vez en toda la noche (" + apariciones + ")", apariciones <= 1);
            Check("nunca se le ve por las cámaras de las puertas ni la del generador (" + sinVer + ")", sinVer == 0);
            Check($"anda sin saltos (lo más, {op.Cuerpo.Salto * 100f:F0} cm de golpe) y sin patinar (lo más, {op.Cuerpo.Patinazo * 100f:F1} cm; {op.Cuerpo.Pasos} pasos)", op.Cuerpo.Salto < 0.12f && op.Cuerpo.Patinazo < 0.06f && op.Cuerpo.Pasos > 50);
            Time.timeScale = 1f;
            Check($"suelto: pasa por {op.Visitadas.Distinct().Count()} salas en {op.Visitadas.Count} visitas y tira {op.Drops - d0} cámaras", op.Visitadas.Distinct().Count() >= 4 && op.Drops - d0 >= 2);
            Check("no tira cámaras durante el directo (" + op.EnElDirecto + ")", op.EnElDirecto == 0);
            Check("nunca tira la CAM 1A en la noche 5", NightDirector.Instance.Config.NightNumber != 5 || !op.Tiradas.Contains(NightData.Estudio));
            foreach (string v in Operador.Vetadas) { op.DebugEntrar(v); Check("nunca está en " + v, !op.Visitadas.Contains(v) && op.Room != v); }
            Check("como mucho dos cámaras caídas a la vez (" + maxDown + ")", maxDown <= CamPanel.MaxDown);
            Check("no mata: la noche sigue o se ha ganado (muerte: " + (NightDirector.DeathCause ?? "ninguna") + ")", NightDirector.DeathCause == null);
            Debug.Log("[OperadorTest] recorrido: " + string.Join(" > ", op.Visitadas));
            Fin();
        }
    }
}
