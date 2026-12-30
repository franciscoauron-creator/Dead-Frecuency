// Probador, parte 2: juega enteras las noches 3, 6, 7, 8 y 9 solo con el ratón (ver Probador.cs).
// Entra andando desde donde empieza la noche, y a partir de ahí todo son clics, arrastres y rueda en los mandos de la pantalla.
// Sabe lo que pasa leyendo el estado de la noche, pero tarda en reaccionar (Reaction) y solo actúa con el ratón: si un botón no
// responde o no da tiempo, la noche se pierde y sale como fallo.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public partial class Probador
    {
        const float Reaction = 0.9f;   // segundos que tarda en darse cuenta de una amenaza
        MonoBehaviour night;
        readonly Dictionary<string, List<float>> margins = new Dictionary<string, List<float>>();   // segundos que sobran al echar a cada uno
        readonly HashSet<string> photographed = new HashSet<string>();

        string Phase => night == null ? "?" : Str(night, "phase");
        bool Playing => night != null && Phase == "Static";
        void Margin(string who, float left) { if (!margins.TryGetValue(who, out var l)) margins[who] = l = new List<float>(); l.Add(left); }
        IEnumerator PhotoOnce(string name) { if (photographed.Add(name)) yield return Photo(name); }

        MonoBehaviour FindNight(int n)
        {
            if (n == 3) return FindAnyObjectByType<ArchivoNight>();
            if (n == 6) return FindAnyObjectByType<ControlNight>();
            if (n == 8) return FindAnyObjectByType<CabinaNight>();
            return FindAnyObjectByType<AntenaNight>();
        }

        IEnumerator PlayNight(int n)
        {
            NightInMemory(n);
            Flow.StartNight();
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 60f && (SceneManager.GetActiveScene().name != Flow.WalkScene || FindNight(n) == null)) yield return null;
            yield return WaitReal(1.5f);
            night = FindNight(n);
            Check("arranca la noche " + n, night != null);
            if (night == null) yield break;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                yield return EnterNight(n);
                if (!Playing) { Check("la noche empieza al llegar andando", false); yield return Photo("no_empieza"); yield break; }
                yield return Photo("inicio");
                Time.timeScale = fast;
                float t0 = Time.time;
                while (Playing && Time.time - t0 < 700f)
                {
                    if (n == 3) yield return Step3(); else if (n == 6) yield return Step6(); else if (n == 8) yield return Step8(); else yield return Step9();
                    yield return null;
                }
                Input.VReset(); Time.timeScale = 1f;
                if (Phase == "Won") { Check($"noche {n} ganada a clics (intento {attempt}, {Time.time - t0:F0} s de juego)", attempt == 1); break; }
                Find("MUERTE", Phase + ": " + Str(night, "deathText") + " a los " + (Time.time - t0).ToString("F0") + " s", Vector3.one * attempt, 0.3f);
                yield return WaitReal(1.5f);
                yield return Photo("muerte" + attempt);
                if (Phase != "Dead" || attempt == 3) { Check($"noche {n} ganada a clics", false); yield break; }
                yield return WaitReal(1.8f);
                var old = night;
                yield return Click(new Vector2(GuiKit.W / 2f, GuiKit.H / 2f));
                t = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t < 40f && (old != null || FindNight(n) == null)) yield return null;
                yield return WaitReal(1.5f);
                night = FindNight(n);
                Check("tras morir, un clic repite la noche", night != null && Phase == "Walk");
                if (night == null) yield break;
            }
            foreach (var kv in margins)
            {
                float min = 99f; foreach (float m in kv.Value) min = Mathf.Min(min, m);
                checks.AppendLine($"margen al echar a {kv.Key}: {kv.Value.Count} veces, el más justo {min:F1} s");
                if (min < 2f) Find("MUY JUSTO", kv.Key + ": sobran " + min.ToString("F1") + " s", Vector3.zero, 0.001f);
            }
            if (n == 9) checks.AppendLine("calibraciones: " + Raw(night, "Calibrations"));
            if (n == 8) checks.AppendLine($"cinta escuchada: {100f * Get<float>(night, "Progress"):F0} %");
            if (n == 7) Check("los tres expedientes impresos", Get<TransmisorPC>(night, "PC").PrintedCount == 3);
            if (n == 6) Check("los cuatro bloques descifrados", System.Array.TrueForAll(Get<bool[]>(night, "decoded"), b => b));
            checks.AppendLine("banderas de la historia: " + string.Join(", ", Flow.Save.flags));
            yield return WaitReal(1f);
            yield return Photo("victoria");
            yield return WaitReal(2f);
            yield return Click(new Vector2(GuiKit.W / 2f, GuiKit.H / 2f));
            t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 20f && SceneManager.GetActiveScene().name == Flow.WalkScene) yield return null;
            Check("al ganar, un clic sigue con la historia (" + SceneManager.GetActiveScene().name + ", noche " + Flow.CurrentNight + ")",
                  SceneManager.GetActiveScene().name != Flow.WalkScene && Flow.CurrentNight == n + 1);
            yield return WaitReal(2f);
            yield return Photo("despues");
        }

        /// <summary>Del punto de partida a la sala de la noche, andando.</summary>
        IEnumerator EnterNight(int n)
        {
            walker = Get<FirstPersonWalker>(night, "walker");
            Vector3 start = walker.transform.position;
            BuildGrid(start);
            Vector3 goal = n == 3 ? (Get<Vector3>(night, "RoomMin") + Get<Vector3>(night, "RoomMax")) * 0.5f : Get<Vector3>(night, n == 6 ? "room" : "eye");
            goal.y = start.y;
            if (Phase == "Walk")
            {
                yield return Photo("empieza_andando");
                abortWalk = () => Phase != "Walk";
                walked = 0f; Time.timeScale = Mathf.Min(fast, 3f);
                // la sala puede tener la mesa justo en medio: se prueba el centro y alrededores
                foreach (var off in new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    if (Phase != "Walk") break;
                    if (PathTo(walker.transform.position, goal + off * 1.2f, 1.2f) != null) yield return WalkTo(NearestReach(goal + off * 1.2f), true);
                }
                Time.timeScale = 1f; abortWalk = null;
                Check($"se llega andando a la sala ({walked:F0} m, {stuckCount} atascos)", Phase != "Walk");
            }
            float t = Time.time;
            while (!Playing && Time.time - t < 20f) yield return null;
        }

        Vector3 NearestReach(Vector3 p) { var path = PathTo(walker.transform.position, p, 2f); return path == null ? p : PosOf(path[path.Count - 1]); }

        // ------------------------------------------------------------------ Piezas comunes
        Vector2 Mid(string rect, params object[] a) => Get<Rect>(night, rect, a).center;
        IEnumerator Tab(int i)
        {
            yield return Click(Mid("TabRect", i));
            yield return WaitGame(0.45f);   // lo que tarda la vista en girar
        }
        IEnumerator ViewTo(int v)
        {
            if (Get<int>(night, "view") != v) yield return Tab(v);
            if (Playing && Get<int>(night, "view") != v) Find("BOTÓN SIN RESPUESTA", "pestaña " + v, Vector3.right * v, 0.3f);
        }

        /// <summary>Mantiene pulsado ◀ o ▶ del walkie hasta dejar la frecuencia a menos de tol, y espera a que se vaya.</summary>
        IEnumerator Tune(string dialField, string freqField, string down, string up, float tol, System.Func<bool> there, System.Func<bool> urgent)
        {
            float t = Time.time;
            while (Playing && there() && !urgent() && Time.time - t < 30f)
            {
                float d = Get<float>(night, freqField) - Get<float>(night, dialField);
                Mouse(Mid(d > 0f ? up : down));
                Input.VButton(0, Mathf.Abs(d) > tol);
                yield return null;
            }
            Input.VButton(0, false);
            yield return null;
        }

        // ------------------------------------------------------------------ Noche 3 · el archivo
        IEnumerator Step3()
        {
            float coroAt = Get<float>(night, "coroOpenedAt"); int loc = Get<int>(night, "locDoor");
            if (coroAt >= 0f)
            {
                yield return WaitGame(Mathf.Max(0f, Reaction - (Time.time - coroAt)));
                yield return ViewTo(1);
                yield return PhotoOnce("coro");
                var cam = Get<Camera>(night, "cam");
                float left = 0f;
                while (Playing && Get<float>(night, "coroOpenedAt") >= 0f)
                {
                    left = 10f - (Time.time - coroAt);
                    Vector3 mask = Get<Vector3>(night, "MaskCenter", Get<int>(night, "coroFace"));
                    if (OnScreen(cam, mask, out var px)) Input.VMouse(px); else Find("NO SE VE", "la cabeza del Coro queda fuera de la pantalla", mask);
                    yield return null;
                }
                if (Playing) Margin("el Coro", left);
                yield break;
            }
            if (loc >= 0)
            {
                float since = Get<float>(night, "locSince");
                yield return WaitGame(Mathf.Max(0f, Reaction - (Time.time - since)));
                if (!Get<bool>(night, "walkie")) yield return Click(Mid("WalkieBtn"));
                yield return ViewTo(2 + loc);
                yield return PhotoOnce("locutor_puerta" + loc);
                yield return Tune("dial", "locFreq", "dialDownBtn", "dialUpBtn", 20f, () => Get<int>(night, "locDoor") >= 0, () => Get<float>(night, "coroOpenedAt") >= 0f);
                if (Playing && Get<int>(night, "locDoor") < 0) Margin("el Locutor", 22f - (Time.time - since));
                yield break;
            }
            yield return ViewTo(0);
            int open = Get<int>(night, "open"); var done = Get<HashSet<int>>(night, "done"); int total = Get<System.Array>(night, "Docs").Length;
            if (open >= 0 && !done.Contains(open)) yield break;
            for (int i = 0; i < total; i++)
                if (!done.Contains(i))
                {
                    yield return Click(Mid("DocRow", i));
                    if (Playing && Get<int>(night, "open") != i && !done.Contains(i)) Find("BOTÓN SIN RESPUESTA", "documento " + i, Vector3.forward * i, 0.3f);
                    yield return PhotoOnce("doc" + i);
                    yield break;
                }
            if (open >= 0) yield return Click(Mid("DocRow", open));   // todo leído: se cierra
        }

        /// <summary>El Coro en la puerta (noches 6 a 9): mantener la linterna sobre él hasta que se vaya.</summary>
        IEnumerator LightCoro(string atDoor)
        {
            var cam = Get<Camera>(night, "cam"); float t = Time.time, left = 0f;
            while (Playing && Get<bool>(night, atDoor) && Time.time - t < 8f)
            {
                left = 12f - (Time.time - Get<float>(night, "coroSince"));
                var coro = Get<GameObject>(night, "coro");
                if (coro == null) { Find("NO SE VE", "el Coro no tiene muñeco", Vector3.zero, 0.3f); yield break; }
                Vector3 chest = Marcha.On(coro).Now + Vector3.up * 1.3f;
                if (OnScreen(cam, chest, out var px)) Input.VMouse(px); else Find("NO SE VE", "el Coro queda fuera de la pantalla", chest, 0.4f);
                yield return null;
            }
            if (!Playing) yield break;
            if (Get<bool>(night, atDoor)) Find("SIN RESPUESTA", "la linterna no echa al Coro", Vector3.zero, 0.3f); else Margin("el Coro", left);
        }

        // ------------------------------------------------------------------ Noche 6 · sala de control
        IEnumerator Step6()
        {
            float coro = Get<bool>(night, "coroAtDoor") ? 12f - (Time.time - Get<float>(night, "coroSince")) : 999f;
            float loc = Get<bool>(night, "LocutorIn") ? 24f - (Time.time - Get<float>(night, "locSince")) : 999f;
            float kila = Get<bool>(night, "KilaIn") ? 18f - (Time.time - Get<float>(night, "kilaSince")) : 999f;
            if (coro < 999f && coro < loc + 3f && coro < kila + 3f)
            {
                yield return WaitGame(Mathf.Max(0f, coro - 12f + Reaction));
                yield return ViewTo(1);
                yield return PhotoOnce("coro");
                coro = 12f - (Time.time - Get<float>(night, "coroSince"));
                yield return LightCoro("coroAtDoor");
                yield break;
            }
            if (kila < 999f && kila < loc + 3f)
            {
                yield return ViewTo(2);
                yield return PhotoOnce("kila");
                var cam = Get<Camera>(night, "cam"); float t = Time.time;
                while (Playing && Get<bool>(night, "KilaIn") && Time.time - t < 5f)
                {
                    kila = 18f - (Time.time - Get<float>(night, "kilaSince"));
                    if (OnScreen(cam, Get<Vector3>(night, "kilaSpot"), out var px)) Input.VMouse(px); else Find("NO SE VE", "Kila queda fuera de la pantalla", Get<Vector3>(night, "kilaSpot"));
                    yield return null;
                }
                if (Playing && !Get<bool>(night, "KilaIn")) Margin("Kila", kila);
                yield break;
            }
            if (loc < 999f)
            {
                float since = Get<float>(night, "locSince");
                yield return PhotoOnce("locutor");
                yield return Tune("Walkie", "LocutorFreq", "DialDown", "DialUp", 5f, () => Get<bool>(night, "LocutorIn"), () => Get<bool>(night, "coroAtDoor"));
                if (Playing && !Get<bool>(night, "LocutorIn")) Margin("el Locutor", 24f - (Time.time - since));
                yield break;
            }
            var dec = Get<bool[]>(night, "decoded"); int b = System.Array.IndexOf(dec, false);
            if (b < 0) { yield return ViewTo(1); yield break; }   // todo leído: a vigilar la puerta
            yield return ViewTo(0);
            if (Get<int>(night, "openBlock") != b) yield return Click(Mid("BlockRow", b));
            Rect tr = Get<Rect>(night, "TrackRect");
            Mouse(new Vector2(tr.x + tr.width * Get<float>(night, "tracking"), tr.center.y)); yield return null;
            Input.VButton(0, true); yield return null;
            float t1 = Time.time;
            while (Playing && !dec[b] && Time.time - t1 < 6f && !Get<bool>(night, "coroAtDoor") && !Get<bool>(night, "KilaIn"))
            {
                Mouse(new Vector2(tr.x + tr.width * Mathf.MoveTowards(Get<float>(night, "tracking"), Get<float>(night, "trackTarget"), Time.deltaTime * 0.6f), tr.center.y));
                yield return null;
            }
            Input.VButton(0, false); yield return null;
            if (dec[b]) yield return PhotoOnce("bloque" + b);
        }

        // ------------------------------------------------------------------ Noche 8 · cabina del Estudio A
        bool brokeOnce;
        IEnumerator Step8()
        {
            if (Get<bool>(night, "coroAtDoor"))
            {
                float left = 12f - (Time.time - Get<float>(night, "coroSince"));
                yield return WaitGame(Mathf.Max(0f, left - 12f + Reaction));
                yield return ViewTo(3);
                yield return PhotoOnce("coro");
                left = 12f - (Time.time - Get<float>(night, "coroSince"));
                yield return LightCoro("coroAtDoor");
                yield break;
            }
            int row = Get<int>(night, "KilaRow");
            float prog = Get<float>(night, "Progress");
            if (row >= 3 || (row >= 1 && prog >= 1f))
            {
                yield return ViewTo(2);
                yield return PhotoOnce("kila_butacas");
                float t = Time.time;
                while (Playing && Get<int>(night, "KilaRow") > 0 && !Get<bool>(night, "coroAtDoor") && Time.time - t < 12f) yield return null;
                yield break;
            }
            if (prog >= 1f) { yield return ViewTo(2); yield break; }
            yield return ViewTo(0);
            if (Get<bool>(night, "Broken"))
            {
                yield return PhotoOnce("cinta_rota");
                Rect sp = Get<Rect>(night, "SpliceRect"); float x = Get<float>(night, "spliceX");
                Mouse(new Vector2(sp.x + sp.width * x, sp.center.y)); yield return null;
                Input.VButton(0, true); yield return null; yield return null;
                for (float k = x; k < 0.9f && Playing && Get<bool>(night, "Broken"); k += Time.deltaTime * 1.5f) { Mouse(new Vector2(sp.x + sp.width * k, sp.center.y)); yield return null; }
                Input.VButton(0, false); yield return null;
                if (Playing && Get<bool>(night, "Broken")) Find("BOTÓN SIN RESPUESTA", "empalme de la cinta", Vector3.zero, 0.3f);
                yield break;
            }
            // oír la cinta soltando antes del rojo; la primera vez se rompe a propósito para probar el empalme
            float limit = brokeOnce ? 0.75f : 1.1f;
            Mouse(Mid("PlayBtn")); yield return null;
            Input.VButton(0, true);
            while (Playing && !Get<bool>(night, "coroAtDoor") && Get<int>(night, "KilaRow") < 3 && Get<float>(night, "Tension") < limit && Get<float>(night, "Progress") < 1f && !Get<bool>(night, "Broken")) yield return null;
            if (Get<bool>(night, "Broken")) brokeOnce = true;
            Input.VButton(0, false); yield return null;
            while (Playing && !Get<bool>(night, "coroAtDoor") && Get<int>(night, "KilaRow") < 3 && !Get<bool>(night, "Broken") && Get<float>(night, "Tension") > 0.15f && Get<float>(night, "Progress") < 1f) yield return null;
        }

        // ------------------------------------------------------------------ Noches 7 y 9 · el transmisor
        bool doorTried;
        string View9 => Str(night, "CurrentView");
        IEnumerator View9To(int tab, string name)
        {
            if (View9 != name) yield return Tab(tab);
            if (Playing && View9 != name) Find("BOTÓN SIN RESPUESTA", "pestaña " + name + " (sigue en " + View9 + ")", Vector3.right * tab, 0.3f);
        }

        IEnumerator Step9()
        {
            var pc = Get<TransmisorPC>(night, "PC"); bool seven = pc != null;
            if (pc != null && pc.Paper != null) { yield return PhotoOnce("hoja_impresa" + pc.PrintedCount); yield return Click(Get<Rect>(pc, "PaperClose").center); yield break; }
            if (!doorTried) { doorTried = true; yield return TryDoor(); yield break; }
            if (Get<bool>(night, "CoroAtDoor"))
            {
                float left = 12f - (Time.time - Get<float>(night, "coroSince"));
                yield return WaitGame(Mathf.Max(0f, left - 12f + Reaction));
                if (View9 != "PuertaCerca") yield return View9To(1, "Puerta");
                yield return PhotoOnce("coro");
                left = 12f - (Time.time - Get<float>(night, "coroSince"));
                yield return LightCoro("CoroAtDoor");
                yield break;
            }
            if (!Get<bool>(night, "HasWalkie"))
            {
                yield return View9To(0, "Transmisor");
                yield return PhotoOnce("walkie_robado");
                yield return WaitGame(0.6f);
                var hidden = Get<GameObject>(night, "hiddenWalkie"); var cam = Get<Camera>(night, "cam");
                if (hidden != null && OnScreen(cam, hidden.transform.position, out var px))
                {
                    Vector2 gui = new Vector2((px.x - GuiKit.Offset.x) / GuiKit.Scale, (Screen.height - px.y - GuiKit.Offset.y) / GuiKit.Scale);
                    string over = Covered9(gui);
                    if (over != null) Find("TAPADO", "el walkie escondido queda debajo de " + over, hidden.transform.position, 0.4f);
                    Input.VMouse(px); yield return ClickHere();
                    if (Playing && !Get<bool>(night, "HasWalkie")) { Find("BOTÓN SIN RESPUESTA", "clic en el walkie escondido (" + gui.ToString("F0") + ")", hidden.transform.position, 0.4f); yield return PhotoOnce("walkie_sin_respuesta"); }
                }
                else if (hidden != null) { Find("NO SE VE", "el walkie escondido queda fuera de la pantalla", hidden.transform.position, 0.4f); yield return PhotoOnce("walkie_fuera"); yield return WaitGame(1f); }
                if (Get<bool>(night, "HasWalkie") || !Playing) yield break;
            }
            if (Get<bool>(night, "LocutorAtDoor") && Get<bool>(night, "HasWalkie"))
            {
                float since = Get<float>(night, "locSince"); bool closed = Get<bool>(night, "DoorClosed");
                float window = Get<float>(night, closed ? "LocClosedT" : "LocOpenT");
                if (!closed) yield return PhotoOnce("locutor");
                yield return Tune("Walkie", "LocutorFreq", "DialDown", "DialUp", seven ? 20f : 5f, () => Get<bool>(night, "LocutorAtDoor"), () => Get<bool>(night, "CoroAtDoor"));
                if (Playing && !Get<bool>(night, "LocutorAtDoor")) Margin("el Locutor (puerta " + (closed ? "cerrada" : "abierta") + ")", window - (Time.time - since));
                yield break;
            }
            int kila = Get<int>(night, "KilaPhase");
            if (kila >= 0)
            {
                float left = 20f - (Time.time - Get<float>(night, "kilaSince"));
                yield return WaitGame(Mathf.Max(0f, left - 20f + Reaction));
                yield return View9To(0, "Transmisor");
                yield return PhotoOnce("kila");
                yield return Click(Mid("SwitchRect", kila));
                if (Playing && Get<int>(night, "KilaPhase") == kila) Find("BOTÓN SIN RESPUESTA", "interruptor " + kila, Vector3.right * kila, 0.3f); else if (Playing) Margin("Kila", left);
                yield break;
            }
            if (pc != null && pc.State != TransmisorPC.Call.Done) { yield return StepPC(pc); yield break; }
            // calibrar: arrastrar cada mando a donde pide su aguja
            yield return View9To(0, "Transmisor");
            for (int i = 0; i < 3 && Playing; i++)
            {
                if (Mathf.Abs(Get<float>(night, "Needle", i)) < 0.05f) continue;
                Rect r = Get<Rect>(night, "SliderRect", i); var sl = Get<float[]>(night, "Slider");
                float Y(float v) => r.yMax - 20f - v * (r.height - 40f);
                float want = Mathf.Clamp01(Get<float>(night, "Drift", i));
                Mouse(new Vector2(r.center.x, Y(sl[i]))); yield return null;
                Input.VButton(0, true); yield return null; yield return null;
                for (int k = 0; k < 20 && Mathf.Abs(sl[i] - want) > 0.004f; k++) { Mouse(new Vector2(r.center.x, Y(Mathf.MoveTowards(sl[i], want, 0.08f)))); yield return null; }
                Input.VButton(0, false); yield return null; yield return null;
                if (Playing && Mathf.Abs(sl[i] - want) > 0.05f) Find("BOTÓN SIN RESPUESTA", $"mando de fase {i} (está en {sl[i]:F2}, se quiere {want:F2})", Vector3.right * i, 0.3f);
            }
            yield return PhotoOnce("fases");
        }

        string Covered9(Vector2 m)
        {
            for (int i = 0; i < 3; i++) { if (Get<Rect>(night, "SwitchRect", i).Contains(m)) return "un interruptor"; if (Get<Rect>(night, "SliderRect", i).Contains(m)) return "un mando de fase"; }
            var pc = Get<TransmisorPC>(night, "PC");
            if (pc != null && pc.State == TransmisorPC.Call.Talking && TransmisorPC.PanelRect.Contains(m)) return "el panel de la llamada";
            return null;
        }

        /// <summary>Acercarse a la puerta, cerrarla con un clic en la hoja y volver por el borde de abajo.</summary>
        IEnumerator TryDoor()
        {
            yield return View9To(1, "Puerta");
            yield return Click(new Vector2(GuiKit.W / 2f, GuiKit.H / 2f));
            Check("clic en la puerta: te acercas", View9 == "PuertaCerca");
            yield return WaitGame(1.2f);
            yield return Photo("puerta_cerca");
            var door = Get<GameObject>(night, "door"); var cam = Get<Camera>(night, "cam");
            bool seen = OnScreen(cam, door.GetComponent<Renderer>().bounds.center, out var px);
            Check("la hoja abierta se ve en pantalla", seen);
            if (seen) { Input.VMouse(px); yield return ClickHere(); }
            Check("clic en la hoja: se cierra", Get<bool>(night, "DoorClosed"));
            yield return Photo("puerta_cerrada");
            Mouse(new Vector2(GuiKit.W / 2f - 100f, GuiKit.Bottom - 8f)); yield return null; yield return null; yield return null;
            Check("con el ratón abajo se vuelve atrás", View9 == "Puerta");
        }

        static readonly string[][] RealDocs =
        {
            new[] { "EMISIONES", "1983", "ESCALETA_13-11.DOC" }, new[] { "PERSONAL", "R", "PLANO_ESTUDIO_A.IMG" }, new[] { "MANTENIMIENTO", "TRANSMISOR", "REGISTRO_FASES.LOG" },
        };

        /// <summary>Un clic cada vez en la llamada de R. o en el ordenador, según lo que toque.</summary>
        IEnumerator StepPC(TransmisorPC pc)
        {
            yield return View9To(2, "Ordenador");
            if (pc.State == TransmisorPC.Call.Talking)
            {
                if (Get<int>(pc, "asked") == 0) { yield return PhotoOnce("llamada"); yield return Click(Get<Rect>(pc, "QRect", 0).center); yield return PhotoOnce(pc.CallFake ? "respuesta_falsa" : "respuesta_real"); yield break; }
                yield return WaitGame(1f);
                yield return Click(Get<Rect>(pc, pc.CallFake ? "HangRect" : "FollowRect").center);
                if (pc.State == TransmisorPC.Call.Talking) Find("BOTÓN SIN RESPUESTA", pc.CallFake ? "COLGAR" : "SEGUIR", Vector3.zero, 0.3f);
                yield break;
            }
            if (Get<float>(pc, "printing") > 0f || pc.Task >= 3 || string.IsNullOrEmpty(pc.Instruction)) yield break;
            string[] path = RealDocs[pc.Task];
            object open = Raw(pc, "open");
            if (open != null && Str(open, "name") == path[2])
            {
                object doc = Raw(open, "doc");
                if (!Get<bool>(open, "unlocked"))
                {
                    yield return PhotoOnce("contraseña");
                    string pw = Get<string>(pc, "pw"), want = Str(doc, "password");
                    if (pw == want) yield return Click(Get<Rect>(pc, "OkRect").center);
                    else if (!want.StartsWith(pw)) yield return Click(Get<Rect>(pc, "DelRect").center);
                    else
                    {
                        yield return Click(Get<Rect>(pc, "KeyRect", "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".IndexOf(want[pw.Length])).center);
                        if (Get<string>(pc, "pw").Length != pw.Length + 1) Find("BOTÓN SIN RESPUESTA", "tecla " + want[pw.Length], Vector3.right * want[pw.Length], 0.3f);
                    }
                }
                else if (!Get<bool>(open, "repaired"))
                {
                    if (Get<int>(doc, "puzzle") == 0)
                    {
                        yield return PhotoOnce("fragmentos");
                        var order = Get<int[]>(pc, "order"); int i = 0; while (i < order.Length && order[i] == i) i++;
                        if (i >= order.Length) yield break;
                        int j = System.Array.IndexOf(order, i);
                        yield return Click(Get<Rect>(pc, "FragRect", i).center); yield return Click(Get<Rect>(pc, "FragRect", j).center);
                    }
                    else
                    {
                        yield return PhotoOnce("luces");
                        int tile = FirstLight(Get<bool[]>(pc, "lights"));
                        if (tile >= 0) yield return Click(Get<Rect>(pc, "TileRect", tile).center);
                    }
                }
                else { yield return PhotoOnce("documento" + pc.Task); yield return Click(Get<Rect>(pc, "PrintRect").center); }
                yield break;
            }
            // moverse por las carpetas
            object cwd = Raw(pc, "cwd"); var chain = new List<string>();
            for (object x = cwd; x != null && Raw(x, "parent") != null; x = Raw(x, "parent")) chain.Insert(0, Str(x, "name"));
            int depth = 0; while (depth < chain.Count && depth < 2 && chain[depth] == path[depth]) depth++;
            var list = Get<IList>(pc, "Listing"); int rowI = 0;   // 0 = «..»
            if (depth == chain.Count) for (int i = 0; i < list.Count; i++) if (list[i] != null && Str(list[i], "name") == path[depth]) rowI = i;
            yield return Click(Get<Rect>(pc, "Row", rowI).center);
        }

        static int FirstLight(bool[] l)
        {
            for (int bits = 0; bits < 512; bits++)
            {
                var x = (bool[])l.Clone(); int first = -1;
                for (int b = 0; b < 9; b++)
                    if ((bits & (1 << b)) != 0)
                    {
                        if (first < 0) first = b;
                        x[b] = !x[b]; if (b % 3 > 0) x[b - 1] = !x[b - 1]; if (b % 3 < 2) x[b + 1] = !x[b + 1]; if (b > 2) x[b - 3] = !x[b - 3]; if (b < 6) x[b + 3] = !x[b + 3];
                    }
                if (first >= 0 && System.Array.TrueForAll(x, v => v)) return first;
            }
            return -1;
        }
    }
}
