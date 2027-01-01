// Mandos físicos de la oficina con el ratón (pedido el 30-11-2026):
//  · clic en la pantalla de la tele de la mesa → sube el monitor de cámaras (se baja con clic derecho);
//  · clic en la radio → la abre (se guarda con su ✕ o con clic derecho);
//  · botonera junto a cada puerta (04-12): botón de arriba → abre/cierra esa persiana; botón de abajo → luz de ese
//    pasillo. El interruptor de la pared ya no está (se ocultan sus piezas).
// Durante la noche no se usa el teclado: solo estos mandos y el clic. Se añade solo a escenas con oficina.
// No hace falta que la estación tenga colisores: se apunta a la caja de cada pieza (ampliada en las pequeñas).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class OfficeClicks : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (FindAnyObjectByType<OfficeController>() == null || FindAnyObjectByType<OfficeClicks>() != null) return;
            new GameObject("OfficeClicks").AddComponent<OfficeClicks>();
        }

        class Target
        {
            public string label;
            public Renderer[] renderers;
            public float grow;             // margen (m) para que las piezas pequeñas se puedan pulsar
            public Action run;
            public Transform press;        // se hunde un momento al pulsar
            public Vector3 pressDir;
            public Vector3 home;           // posición local de reposo, tomada una sola vez (05-12: los clics rápidos lo hundían)
            public float pressedAt = -1f;
            public DFOutline.Handle outline;   // contorno de lo clicable (02-12-2026)
            public Bounds? zone;               // zona de clic propia (botonera, 04-12)
        }

        /// <summary>Solo pruebas: este mando se pinta como si tuviera el ratón encima.</summary>
        public string DebugHover;

        readonly List<Target> targets = new List<Target>();
        OfficeController office;
        RadioController radio;
        Target hovered;
        HudController hud;
        bool built;
        const float MaxDistance = 6f;

        void Build()
        {
            built = true;
            // Lados: los objetos «-1» están en la pared de la persiana izquierda (x +2,55), los «1» en la derecha.
            foreach (var (suffix, side, name, inward) in new[] { ("-1", Side.Left, "izquierda", Vector3.left), ("1", Side.Right, "derecha", Vector3.right) })
            {
                Side s = side;
                // Noche 10 con la corrupción ≥ 50 %: el verde y el rojo se intercambian (DeadFrequencyBoss.DoorsSwapped).
                // 04-12 (fran): botonera de dos botones. El de ARRIBA abre/cierra la puerta y el de ABAJO enciende/apaga la luz
                // del pasillo; el interruptor de la pared se quita. Zonas de clic más grandes (cada una llega hasta la mitad
                // entre los dos botones, para que no se pisen). Con la corrupción ≥ 50 % (noche 10) los botones se intercambian.
                Transform bA = StationFind.Find("door_btn_subir" + suffix), bB = StationFind.Find("door_btn_bajar" + suffix);
                Renderer rA = bA != null ? bA.GetComponent<Renderer>() : null, rB = bB != null ? bB.GetComponent<Renderer>() : null;
                if (rA != null && rB != null && rB.bounds.center.y > rA.bounds.center.y + 0.02f) { var tr = rA; rA = rB; rB = tr; }
                Target top = AddR(PanelTop(name), () => { if (DeadFrequencyBoss.DoorsSwapped) PressLight(s); else office.PressDoor(s); }, inward, rA);
                Target bottom = AddR(PanelBottom(name), () => { if (DeadFrequencyBoss.DoorsSwapped) office.PressDoor(s); else PressLight(s); }, inward, rB);
                if (top != null && bottom != null) SplitZones(top, bottom, rA.bounds, rB.bounds);
                foreach (string n in new[] { "light_switch" + suffix, "light_switch_toggle" + suffix, "light_switch_label" + suffix })
                {
                    Transform sw = StationFind.Find(n);
                    if (sw != null) foreach (var r in sw.GetComponentsInChildren<Renderer>()) r.enabled = false;
                }
            }
            Add("Radio", 0.01f, OpenRadio, Vector3.zero, "radio_body", "radio_dial", "radio_dial_glass", "radio_knob_tune", "radio_knob_volume",
                "radio_knob_squelch", "radio_meter_face", "radio_meter_glass", "radio_toggle_power", "radio_toggle_band", "radio_toggle_agc", "radio_pilot");
            Add("Monitor de cámaras", 0.01f, () => office.SetTablet(true), Vector3.zero, "tv_screen", "tv_glass", "tv_body");
            // Libreta de los códigos del Coro (02-12-2026): la tablilla con papeles de la mesa.
            Add("Libreta", 0.01f, CodeNotebook.Toggle, Vector3.zero, "clipboard");
        }

        public static string PanelTop(string side) => "Puerta " + side + " (botón de arriba)";
        public static string PanelBottom(string side) => "Luz " + side + " (botón de abajo)";

        Target AddR(string label, Action run, Vector3 pressDir, Renderer r)
        {
            if (r == null) { Debug.LogWarning("[Office] Mando sin pieza en la escena: " + label); return null; }
            var t = new Target { label = label, renderers = new[] { r }, grow = 0.03f, run = run, press = r.transform, pressDir = -pressDir, home = r.transform.localPosition,
                                 outline = DFOutline.Add(new List<Renderer> { r }) };
            targets.Add(t);
            return t;
        }

        /// <summary>Zona de clic grande para los dos botones de la botonera: 9 cm de margen a los lados y hacia fuera, y en
        /// vertical cada uno hasta la mitad entre los dos.</summary>
        static void SplitZones(Target top, Target bottom, Bounds a, Bounds b)
        {
            float mid = (a.center.y + b.center.y) * 0.5f;
            Bounds Zone(Bounds s, float yMin, float yMax)
            {
                var z = new Bounds(s.center, s.size);
                z.Expand(new Vector3(0.18f, 0f, 0.18f));
                z.SetMinMax(new Vector3(z.min.x, yMin, z.min.z), new Vector3(z.max.x, yMax, z.max.z));
                return z;
            }
            top.zone = Zone(a, mid + 0.005f, Mathf.Max(a.max.y + 0.09f, mid + 0.06f));
            bottom.zone = Zone(b, Mathf.Min(b.min.y - 0.09f, mid - 0.06f), mid - 0.005f);
        }

        void Add(string label, float grow, Action run, Vector3 pressDir, params string[] names)
        {
            var rs = new List<Renderer>();
            foreach (string n in names)
            {
                Transform t = StationFind.Find(n);
                Renderer r = t != null ? t.GetComponent<Renderer>() : null;
                if (r != null) rs.Add(r);
            }
            if (rs.Count == 0) { Debug.LogWarning("[Office] Mando sin pieza en la escena: " + label); return; }
            targets.Add(new Target { label = label, renderers = rs.ToArray(), grow = grow, run = run, press = pressDir != Vector3.zero ? rs[0].transform : null, pressDir = -pressDir, home = rs[0].transform.localPosition,
                                     outline = DFOutline.Add(rs) });
        }

        /// <summary>El contorno se ve siempre que se puede jugar en la oficina; no en sustos, con el monitor subido ni en
        /// la pantalla final. Más marcado en el mando bajo el ratón.</summary>
        void UpdateOutlines()
        {
            bool show = office.ViewCamera != null && !office.Locked && !office.IsDisabled && !office.CamerasUp && !Jumpscare.Cinematic;
            if (show) { if (hud == null) hud = FindAnyObjectByType<HudController>(); if (hud != null && hud.ShowingEndScreen) show = false; }
            foreach (Target t in targets)
                if (t.outline != null) t.outline.Set(show, show && (t == hovered || (DebugHover != null && t.label == DebugHover)));
        }

        /// <summary>Solo pruebas: piezas con contorno de cada mando.</summary>
        public List<KeyValuePair<string, int>> DebugOutlines()
        {
            if (!built && office != null) Build();
            var l = new List<KeyValuePair<string, int>>();
            foreach (Target t in targets) l.Add(new KeyValuePair<string, int>(t.label, t.outline != null ? t.outline.Parts : 0));
            return l;
        }

        /// <summary>Solo pruebas: ¿se ve ahora el contorno de ese mando (y resaltado)?</summary>
        public bool DebugOutlineState(string label, out bool hover)
        {
            hover = false;
            foreach (Target t in targets)
                if (t.label == label && t.outline != null) { hover = t.outline.Hovered; return t.outline.Visible && t.outline.Parts > 0; }
            return false;
        }

        Side? lightHeld;   // botón de la luz que se está pulsando: al soltar el ratón suena su segundo clic

        void PressLight(Side s) { office.PressLight(s); lightHeld = s; }

        void OpenRadio()
        {
            if (radio == null || radio.Open || !radio.CanToggle()) return;
            radio.Toggle();
        }

        void Update()
        {
            if (office == null) office = Night.Office as OfficeController;
            if (radio == null) radio = Night.Radio as RadioController;
            if (office == null) return;
            if (!built) Build();
            AnimateParts();
            if (lightHeld.HasValue && !Input.GetMouseButton(0)) { office.ReleaseLight(lightHeld.Value); lightHeld = null; }

            hovered = CanInteract() ? Pick(Input.mousePosition) : null;
            UpdateOutlines();
            if (hovered == null || PauseMenu.Paused || !Input.GetMouseButtonDown(0)) return;
            Run(hovered);
        }

        void Run(Target t)
        {
            AmbienceController.PlayClick(1.05f);
            if (t.press != null) t.pressedAt = Time.time;
            t.run();
        }

        /// <summary>El botón pulsado se hunde 5 mm un instante y vuelve siempre a su sitio de reposo, aunque se pulse muy
        /// seguido (05-12: antes cada clic rápido tomaba como reposo la posición ya hundida y el botón acababa dentro de la
        /// pared, con el led y el contorno tapados).</summary>
        void AnimateParts()
        {
            foreach (Target t in targets)
            {
                if (t.press == null || t.pressedAt < 0f) continue;
                bool down = Time.time - t.pressedAt < 0.15f;
                Vector3 off = Vector3.zero;
                if (down) off = t.press.parent != null ? t.press.parent.InverseTransformVector(t.pressDir * 0.005f) : t.pressDir * 0.005f;
                t.press.localPosition = t.home + off;
                if (!down) t.pressedAt = -1f;
            }
        }

        /// <summary>Solo pruebas: cuánto se ha separado ese mando de su posición de reposo (m).</summary>
        public float DebugPressOffset(string label)
        {
            foreach (Target t in targets) if (t.label == label && t.press != null) return Vector3.Distance(t.press.localPosition, t.home);
            return -1f;
        }

        bool CanInteract()
        {
            if (AutoShot.Active) return false;
            if (office.Locked || office.IsDisabled || office.CamerasUp || office.ViewCamera == null) return false;
            // 29-12 (fran: «el botón de cerrar pantalla no funciona»): al bajar el monitor la vista sigue un momento pegada a la
            // tele, y el mismo clic de BAJAR MONITOR la volvía a abrir. Sin clics hasta que la vista está de vuelta.
            if (office.TabletRaise > 0.02f) return false;
            if (radio != null && radio.PointerOverPanel) return false;
            if (CodeNotebook.IsOpen) return false;
            if (hud == null) hud = FindAnyObjectByType<HudController>();
            return hud == null || !hud.ShowingEndScreen;
        }

        Target Pick(Vector3 mp)
        {
            if (mp.x < 0 || mp.y < 0 || mp.x > Screen.width || mp.y > Screen.height) return null;
            Ray ray = office.ViewCamera.ScreenPointToRay(mp);
            Target best = null;
            float bestD = MaxDistance;
            foreach (Target t in targets)
            {
                if (t.zone.HasValue)
                {
                    if (t.zone.Value.IntersectRay(ray, out float dz) && dz < bestD) { bestD = dz; best = t; }
                    continue;
                }
                foreach (Renderer r in t.renderers)
                {
                    if (r == null) continue;
                    Bounds b = r.bounds;
                    b.Expand(t.grow * 2f);
                    if (b.IntersectRay(ray, out float d) && d < bestD) { bestD = d; best = t; }
                }
            }
            return best;
        }

        /// <summary>Solo pruebas: pulsa el mando con esa etiqueta como si se hiciera clic.</summary>
        public bool DebugPress(string label)
        {
            if (!built && office != null) Build();
            foreach (Target t in targets) if (t.label == label) { Run(t); return true; }
            return false;
        }

        /// <summary>Solo pruebas: qué mando hay bajo ese punto de la pantalla.</summary>
        public string DebugPick(Vector2 screenPoint)
        {
            if (!built && office != null) Build();
            Target t = office != null && office.ViewCamera != null ? Pick(screenPoint) : null;
            return t != null ? t.label : null;
        }

        void OnGUI()
        {
            if (hovered == null) return;
            GuiKit.BeginVirtual();
            GUI.depth = -20;
            Vector2 m = GuiKit.Mouse;
            string label = hovered.label + "  (clic)";
            float tw = GuiKit.TextWidth(label, 16) + 20f;
            var r = new Rect(m.x + 16f, m.y + 12f, tw, 28f);
            GuiKit.Fill(r, new Color(0.03f, 0.03f, 0.02f, 0.82f));
            GuiKit.Text(label, r.x + 10f, r.y + 20f, 16, GuiKit.Hex("#e8e0c0"), 0, false, false);
        }
    }
}
