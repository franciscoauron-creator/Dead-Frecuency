// Parte visual de OnAirBoss (noche 5): cartel ON AIR del Estudio A encendido (emisión + luz roja en la escena 3D),
// frecuencia del directo y panel numérico en la CAM 1A, aviso de cámara secuestrada y HUD "● EN DIRECTO"
// (la señal "EN DIRECTO" del dial la pinta la propia radio: RadioController.SetBossSignal).
// OnGUI en el lienzo virtual 1280x720 (GuiKit), por capas:
//   GUI.depth 4  encima del monitor (CctvController = 5)
//   GUI.depth -3 HUD del boss (el HUD general es -10 y queda encima)
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class OnAirBossUI : MonoBehaviour
    {
        public OnAirBoss boss;

        // Teclado numérico de la CAM 1A (coordenadas virtuales, las mismas que PAD en la web).
        const float PadX = 44f, PadY = 236f, KeyW = 76f, KeyH = 54f, Gap = 8f;

        int hoverKey = -1;
        CctvController cctv;
        HudController hud;
        Camera cctvCam;

        // Cartel 3D.
        readonly List<Renderer> signRenderers = new List<Renderer>();
        readonly List<int> signSlots = new List<int>();
        readonly List<bool> signIsText = new List<bool>();
        MaterialPropertyBlock block;
        Light signLight;
        Vector3 signPos;
        bool signFound, signLit;

        void Start()
        {
            block = new MaterialPropertyBlock();
            FindSign();
            // GUI.depth es por componente: la capa de radio + HUD va en un componente aparte.
            gameObject.AddComponent<OnAirBossHudLayer>().ui = this;
        }

        void OnDestroy()
        {
            SetSign(false, 0f);
        }

        CctvController Cctv
        {
            get
            {
                if (cctv == null && Night.Office is OfficeController o) cctv = o.GetComponent<CctvController>();
                if (cctv == null) cctv = FindAnyObjectByType<CctvController>();
                return cctv;
            }
        }

        HudController Hud
        {
            get
            {
                if (hud == null) hud = FindAnyObjectByType<HudController>();
                return hud;
            }
        }

        bool EndScreen { get { return Hud != null && Hud.ShowingEndScreen; } }

        static bool CamsFullyUp
        {
            get { OfficeController o = Night.Office as OfficeController; return o != null && o.CamerasUp && o.TabletRaise >= 1f; }
        }

        // ------------------------------------------------------------------ Cartel ON AIR (escena 3D)
        /// <summary>Busca las mallas con los materiales 'onair' / 'onair_txt' más cercanas a la cámara del estudio.</summary>
        void FindSign()
        {
            Transform camNode = StationFind.Find("CCTV_" + NightData.Estudio);
            Vector3 refPos = camNode != null ? camNode.position : Vector3.zero;
            var cand = new List<KeyValuePair<Renderer, int>>();
            float best = float.PositiveInfinity;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    if (!n.StartsWith("onair")) continue;
                    cand.Add(new KeyValuePair<Renderer, int>(r, i));
                    float d = (r.bounds.center - refPos).sqrMagnitude;
                    if (d < best) { best = d; signPos = r.bounds.center; }
                }
            }
            if (cand.Count == 0)
            {
                Debug.LogWarning("[OnAir] No encuentro el cartel ON AIR (materiales 'onair*'): solo se verá el rótulo de la CAM 1A.");
                return;
            }
            // Solo el cartel del estudio (el más cercano a su cámara y lo que esté pegado a él).
            foreach (var kv in cand)
            {
                if ((kv.Key.bounds.center - signPos).sqrMagnitude > 9f) continue;
                signRenderers.Add(kv.Key);
                signSlots.Add(kv.Value);
                signIsText.Add(kv.Key.sharedMaterials[kv.Value].name.Contains("txt"));
            }
            signFound = signRenderers.Count > 0;

            var go = new GameObject("OnAirSignLight");
            go.transform.SetParent(transform, false);
            Vector3 toCam = camNode != null ? (camNode.position - signPos) : Vector3.back;
            go.transform.position = signPos + (toCam.sqrMagnitude > 1e-4f ? toCam.normalized * 0.35f : Vector3.zero);
            signLight = DFLight.Add(go, LightType.Point, 0f);
            signLight.color = new Color(1f, 0.16f, 0.08f);
            signLight.range = 5f;
            signLight.intensity = 0f;
            signLight.shadows = LightShadows.None;
            signLight.enabled = false;
        }

        void SetSign(bool on, float t)
        {
            if (!signFound) return;
            bool strong = Mathf.FloorToInt(t * 3f) % 2 == 1;
            if (!on && !signLit) return;
            signLit = on;
            for (int i = 0; i < signRenderers.Count; i++)
            {
                Renderer r = signRenderers[i];
                if (r == null) continue;
                block.Clear();
                if (on)
                {
                    Color c = signIsText[i] ? new Color(1f, 0.85f, 0.75f) * (strong ? 2.2f : 1.6f)
                                            : new Color(1f, 0.2f, 0.1f) * (strong ? 1.8f : 1.2f);
                    block.SetColor("_EmissionColor", c);
                    // HDRP (Lit y triplanar): emisión en nits.
                    block.SetVector("_EmissiveColor", (Vector4)(c.linear * DFLight.EmissionNits(1f)));
                }
                r.SetPropertyBlock(block, signSlots[i]);
            }
            if (signLight != null)
            {
                signLight.enabled = on;
                DFLight.SetLegacy(signLight, on ? (strong ? 3.2f : 2.2f) : 0f);
            }
        }

        // ------------------------------------------------------------------ Entrada (ratón sobre el panel)
        static Rect KeyRect(int i)
        {
            int col = i % 3, row = i / 3;
            return new Rect(PadX + col * (KeyW + Gap), PadY + 70f + row * (KeyH + Gap), KeyW, KeyH);
        }

        static int KeyAt(Vector2 p)
        {
            for (int i = 0; i < OnAirBoss.Keys.Length; i++) if (KeyRect(i).Contains(p)) return i;
            return -1;
        }

        bool OnStudioCam
        {
            get { return Cctv != null && CamsFullyUp && Cctv.Current.room == NightData.Estudio; }
        }

        void Update()
        {
            if (boss == null) return;
            SetSign(boss.Live && !EndScreen, Time.time);

            hoverKey = -1;
            OfficeController o = Night.Office as OfficeController;
            if (!OnStudioCam || EndScreen || (o != null && o.Locked)) return;
            if (AutoShot.Active) return; // en pruebas solo cuentan las teclas simuladas
            hoverKey = KeyAt(GuiKit.Mouse);
            if (hoverKey >= 0 && !PauseMenu.Paused && Input.GetMouseButtonDown(0)) boss.Press(OnAirBoss.Keys[hoverKey]);
        }

        // ------------------------------------------------------------------ Dibujo
        void OnGUI()
        {
            // Capa del monitor (encima de la imagen de la cámara, debajo del HUD).
            GUI.depth = 4;
            if (boss == null || EndScreen) return;
            if (Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            float t = Time.time;
            if (CamsFullyUp && Cctv != null)
            {
                string room = Cctv.Current.room;
                if (room == NightData.Estudio)
                {
                    if (boss.Live) DrawOnAirSign(t);
                    DrawPad(t);
                }
                else if (boss.Live) DrawHijacked(t);
            }
        }

        /// <summary>Punto de pantalla (virtual) donde la cámara del estudio ve el cartel; false si no se ve.</summary>
        bool SignOnScreen(out Vector2 p)
        {
            p = new Vector2(GuiKit.W / 2f, 150f);
            if (!signFound) return false;
            if (cctvCam == null && Cctv != null)
            {
                Transform c = Cctv.transform.Find("CctvCamera");
                if (c != null) cctvCam = c.GetComponent<Camera>();
            }
            if (cctvCam == null) return false;
            Vector3 vp = cctvCam.WorldToViewportPoint(signPos);
            if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return false;
            float sw = Screen.width, sh = Screen.height, m = Mathf.Round(sh * 0.018f);
            Rect feed = new Rect(m, m, sw - 2 * m, sh - 2 * m);
            Rect v = GuiKit.ScreenToVirtual(new Rect(feed.x + vp.x * feed.width, feed.y + (1f - vp.y) * feed.height, 0f, 0f));
            p = new Vector2(v.x, v.y);
            return true;
        }

        void DrawOnAirSign(float t)
        {
            Vector2 p;
            bool seen = SignOnScreen(out p);
            float cx = Mathf.Clamp(p.x, 200f, GuiKit.W - 200f);
            float cy = Mathf.Clamp(p.y, 150f, GuiKit.H - 160f);
            bool strong = Mathf.FloorToInt(t * 3f) % 2 == 1;
            if (!seen)
            {
                // Sin cartel visible: rótulo luminoso dibujado (como el de la web).
                Rect r = new Rect(cx - 90f, cy - 30f, 180f, 60f);
                GuiKit.Fill(new Rect(r.x - 10, r.y - 10, r.width + 20, r.height + 20), new Color(1f, 0.2f, 0.1f, strong ? 0.25f : 0.15f));
                GuiKit.Fill(r, strong ? new Color(1f, 0.24f, 0.12f, 0.75f) : new Color(0.78f, 0.12f, 0.06f, 0.6f));
                GuiKit.Text("ON AIR", cx, r.y + r.height * 0.72f, 34, GuiKit.Hex("#ffe0d0"), 1, true);
            }
            else
            {
                // Halo sobre el cartel 3D (ya se ilumina con la emisión).
                GuiKit.Fill(new Rect(cx - 70f, cy - 26f, 140f, 52f), new Color(1f, 0.25f, 0.12f, strong ? 0.22f : 0.12f));
            }
            float by = cy + 44f;
            GuiKit.Fill(new Rect(cx - 170f, by, 340f, 50f), new Color(10 / 255f, 10 / 255f, 10 / 255f, 0.92f));
            GuiKit.Text("SINTONIZA " + boss.Freq.ToString("0") + " kHz", cx, by + 34f, 26, GuiKit.Hex("#f0f0e0"), 1, true);
        }

        void DrawHijacked(float t)
        {
            float cx = GuiKit.W / 2f, cy = GuiKit.H / 2f;
            GuiKit.Fill(new Rect(cx - 260f, cy - 54f, 520f, 108f), new Color(0f, 0f, 0f, 0.7f));
            GuiKit.Text(GuiKit.Blink(t, 2f) ? "● EN DIRECTO" : "○ EN DIRECTO", cx, cy - 12f, 30, GuiKit.Hex("#ff4a30"), 1, true);
            GuiKit.Text("LA HORA KILOHERCIO · solo emite la CAM 1A", cx, cy + 26f, 18, GuiKit.Hex("#d8d2b8"), 1);
        }

        static void Osd(string text, float x, float y, int size, Color c, int align = 1)
        {
            GuiKit.Text(text, x, y, size, c, align, true);
        }

        void DrawPad(float t)
        {
            float w = 3 * KeyW + 2 * Gap;
            float h = 70f + 4 * KeyH + 3 * Gap;
            Rect bg = new Rect(PadX - 14f, PadY - 34f, w + 28f, h + 50f);
            GuiKit.Fill(bg, new Color(0f, 0f, 0f, 0.7f));
            GuiKit.Stroke(bg, new Color(240 / 255f, 240 / 255f, 230 / 255f, 0.6f), 2f);
            Osd("CÓDIGO DE AUDIENCIA", PadX + w / 2f, PadY - 10f, 16, GuiKit.Hex("#f2f2e8"));

            // Pantallita del código.
            bool flash = Time.time < boss.FlashUntil;
            Color screen = flash ? (boss.FlashOk ? new Color(60 / 255f, 140 / 255f, 60 / 255f, 0.8f) : new Color(160 / 255f, 40 / 255f, 30 / 255f, 0.8f))
                                 : new Color(20 / 255f, 30 / 255f, 24 / 255f, 0.95f);
            GuiKit.Fill(new Rect(PadX, PadY, w, 54f), screen);
            string shown;
            if (!boss.Live) shown = flash ? (boss.FlashOk ? "CORRECTO" : "SIN EMISIÓN") : "- EN ESPERA -";
            else if (flash) shown = boss.FlashOk ? "CORRECTO" : "ERROR";
            else
            {
                string cursor = Mathf.FloorToInt(t * 2f) % 2 == 1 ? "_" : " ";
                string s = (boss.Entered + cursor).PadRight(OnAirCode.CodeLength, '·');
                if (s.Length > OnAirCode.CodeLength) s = s.Substring(0, OnAirCode.CodeLength);
                shown = string.Join(" ", s.ToCharArray());
            }
            Osd(shown, PadX + w / 2f, PadY + 38f, boss.Live && !flash ? 34 : 22, boss.Live ? GuiKit.Hex("#f2f2e8") : GuiKit.Hex("#8a8a80"));

            for (int i = 0; i < OnAirBoss.Keys.Length; i++)
            {
                Rect r = KeyRect(i);
                string k = OnAirBoss.Keys[i];
                GuiKit.Fill(r, hoverKey == i ? new Color(240 / 255f, 240 / 255f, 230 / 255f, 0.35f) : new Color(30 / 255f, 30 / 255f, 30 / 255f, 0.92f));
                GuiKit.Stroke(r, new Color(240 / 255f, 240 / 255f, 230 / 255f, 0.55f), 1.5f);
                Color c = k == "OK" ? GuiKit.Hex("#9fe08a") : k == "C" ? GuiKit.Hex("#ffb070") : GuiKit.Hex("#f2f2e8");
                Osd(k, r.x + r.width / 2f, r.y + r.height / 2f + 10f, 26, c);
            }
            Osd("teclado: 0-9 · ⌫ borra · ↵ envía · [TAB] otra cámara", PadX + w / 2f, Mathf.Min(GuiKit.H - 20f, PadY + h + 6f), 13, GuiKit.Hex("#a8a89c"));
        }

        // ------------------------------------------------------------------ Capas encima de la radio / HUD
        internal void DrawHudLayer()
        {
            if (boss == null || EndScreen) return;
            DirectorStarted();
            if (!started) return;
            float t = Time.time;
            float x = GuiKit.Left + 36f;
            float y = boss.HudTop();
            if (boss.Live)
            {
                GuiKit.Text(GuiKit.Blink(t, 2f) ? "● EN DIRECTO" : "○ EN DIRECTO", x, y, 26, GuiKit.Hex("#ff4a30"), 0, true);
                float p = boss.TimeLeft / OnAirBoss.SegmentTime;
                GuiKit.Fill(new Rect(x, y + 12f, 220f, 14f), new Color(0f, 0f, 0f, 0.6f));
                GuiKit.Fill(new Rect(x, y + 12f, 220f * Mathf.Clamp01(p), 14f), p < 0.3f ? GuiKit.Hex("#d84a30") : GuiKit.Hex("#d8b040"));
                bool tuned = boss.Tuned;
                GuiKit.Text((tuned ? "Escuchando el código" : "Sin sintonizar") + " · " + Mathf.CeilToInt(boss.TimeLeft) + "s",
                    x, y + 46f, 16, tuned ? GuiKit.Hex("#9fe08a") : GuiKit.Hex("#d8d2b8"));
                y += 70f;
            }
            GuiKit.Text("Fallos de audiencia: " + boss.Strikes + "/" + OnAirBoss.MaxStrikes, x, y, 18, GuiKit.Hex("#c07060"));
        }

        bool started;
        void DirectorStarted()
        {
            NightDirector d = NightDirector.Instance;
            started = d != null && d.Started && !d.Resolved;
        }
    }

    /// <summary>Capas extra de OnAirBossUI (cada componente tiene su propio GUI.depth).</summary>
    public class OnAirBossHudLayer : MonoBehaviour
    {
        public OnAirBossUI ui;

        void OnGUI()
        {
            GUI.depth = -3;
            if (ui == null || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            ui.DrawHudLayer();
        }
    }
}
