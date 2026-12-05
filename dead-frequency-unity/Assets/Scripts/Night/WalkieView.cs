// Walkie en la mano (modelo 3D colgado de la cámara + lectura de su pantalla en GUI).
// Sacado de ArchivoNight para usarlo también en la noche 5 (DirectoNight).
using UnityEngine;

namespace DeadFrequency
{
    public class WalkieView
    {
        // Se monta con piezas sencillas colgadas de la cámara: carcasa, rejilla, pantalla verde retroiluminada,
        // botón de sintonía que gira con el dial, antena, LED rojo con luz real y botón PTT. La lectura de la
        // pantalla (frecuencia, barras, escala) se dibuja en GUI justo encima de la pantalla del modelo.
        Transform root, knob, screen, antenna;
        Renderer led;
        Light ledLight;
        Material ledOn, ledOff, lcdMat;
        float up, baseGlow = 1f;
        const float WalkieYaw = 0f;   // el frente del modelo descargado mira a +Z: se gira hacia la cámara

        public float Up => up;

        internal static Material LitMat(string from, Color c, Color emit)
        {
            Transform t = StationFind.Find(from);
            Material src = t != null ? t.GetComponent<Renderer>().sharedMaterial : null;
            var m = src != null ? new Material(src) : new Material(Shader.Find("HDRP/Lit"));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_DFTint")) m.SetColor("_DFTint", c);
            if (m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", emit);
            return m;
        }

        public void Build(Camera cam)
        {
            root = new GameObject("walkie").transform;
            root.SetParent(cam.transform, false);
            Material body = LitMat("ar_phones_band", new Color(0.09f, 0.095f, 0.085f), Color.black), rubber = LitMat("ar_phones_band", new Color(0.03f, 0.03f, 0.03f), Color.black),
                     metal = LitMat("ar_phones_band", new Color(0.5f, 0.5f, 0.47f), Color.black);
            lcdMat = LitMat("ar_bulb_main", new Color(0.45f, 0.6f, 0.3f), new Color(0.6f, 1f, 0.35f));
            ledOn = LitMat("ar_bulb_main", new Color(1f, 0.2f, 0.1f), new Color(1f, 0.15f, 0.05f) * 4f);
            ledOff = LitMat("ar_phones_band", new Color(0.2f, 0.03f, 0.02f), Color.black);
            Transform Part(PrimitiveType t, string n, Vector3 pos, Vector3 size, Material m, Transform parent = null)
            {
                var g = GameObject.CreatePrimitive(t);
                g.name = n;
                Object.Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(parent != null ? parent : root, false);
                g.transform.localPosition = pos; g.transform.localScale = size;
                g.GetComponent<Renderer>().sharedMaterial = m;
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return g.transform;
            }
            Part(PrimitiveType.Cube, "carcasa", Vector3.zero, new Vector3(0.068f, 0.17f, 0.034f), body);
            Part(PrimitiveType.Cube, "lateral_goma_i", new Vector3(-0.036f, -0.01f, 0f), new Vector3(0.006f, 0.13f, 0.03f), rubber);
            Part(PrimitiveType.Cube, "lateral_goma_d", new Vector3(0.036f, -0.01f, 0f), new Vector3(0.006f, 0.13f, 0.03f), rubber);
            Part(PrimitiveType.Cube, "ptt", new Vector3(-0.04f, 0.035f, 0f), new Vector3(0.006f, 0.04f, 0.016f), metal);
            for (int k = 0; k < 6; k++)   // rejilla del altavoz
                Part(PrimitiveType.Cube, "rejilla" + k, new Vector3(0f, -0.065f + k * 0.008f, -0.0175f), new Vector3(0.05f, 0.003f, 0.002f), rubber);
            screen = Part(PrimitiveType.Cube, "pantalla", new Vector3(0f, 0.035f, -0.0175f), new Vector3(0.052f, 0.04f, 0.002f), lcdMat);
            Part(PrimitiveType.Cube, "marco_pantalla", new Vector3(0f, 0.035f, -0.0168f), new Vector3(0.058f, 0.046f, 0.001f), rubber);
            knob = Part(PrimitiveType.Cylinder, "boton_sintonia", new Vector3(0.018f, 0.092f, 0f), new Vector3(0.018f, 0.008f, 0.018f), metal);
            Part(PrimitiveType.Cube, "marca_boton", new Vector3(0f, 1.05f, 0.35f), new Vector3(0.15f, 0.2f, 0.4f), ledOn, knob);
            antenna = Part(PrimitiveType.Cylinder, "antena", new Vector3(-0.018f, 0.15f, 0f), new Vector3(0.007f, 0.065f, 0.007f), rubber);
            Part(PrimitiveType.Sphere, "punta_antena", new Vector3(0f, 1.05f, 0f), new Vector3(1.6f, 0.12f, 1.6f), rubber, antenna);
            led = Part(PrimitiveType.Sphere, "led", new Vector3(0.022f, 0.072f, -0.017f), Vector3.one * 0.006f, ledOff).GetComponent<Renderer>();
            var lg = new GameObject("led_luz");
            lg.transform.SetParent(led.transform, false);
            lg.transform.localPosition = new Vector3(0f, 0f, -2f);
            ledLight = DFLight.Add(lg, LightType.Point, 0.15f);
            ledLight.range = 0.4f; ledLight.color = new Color(1f, 0.2f, 0.1f); ledLight.enabled = false;
            var fg = new GameObject("walkie_relleno");   // luz tenue de la pantalla sobre la carcasa: se lee el walkie en la oscuridad
            fg.transform.SetParent(root, false);
            fg.transform.localPosition = new Vector3(-0.05f, 0.05f, -0.12f);
            var fill = DFLight.Add(fg, LightType.Point, 0.5f);
            fill.range = 0.35f; fill.color = new Color(0.75f, 1f, 0.7f);
            // Walkie descargado (CC-BY, ver Resources/Props/ATRIBUCIONES.txt): sustituye a la carcasa de piezas; se quedan la
            // pantalla y el LED, encajados en su frente.
            GameObject wm = Resources.Load<GameObject>("Props/walkie");
            if (wm != null)
            {
                foreach (Transform t in root) if (t != screen && t != led.transform) t.gameObject.SetActive(false);
                var g = Object.Instantiate(wm, root, false);
                g.transform.localPosition = new Vector3(0f, -0.085f, 0f);
                g.transform.localRotation = Quaternion.Euler(0f, WalkieYaw, 0f);
                foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
                ArchivoNight.FixImportedMaterials(g, "Props/walkie");
                foreach (var rr in g.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                screen.localPosition = new Vector3(-0.004f, 0.005f, -0.0285f);
                screen.localScale = new Vector3(0.042f, 0.03f, 0.002f);
                led.transform.localPosition = new Vector3(0.022f, 0.035f, -0.0285f);
            }
            baseGlow = 1f;
            root.gameObject.SetActive(false);
        }

        public void Update(Camera cam, bool shown, float dial, bool tx, float signal)
        {
            if (root == null) Build(cam);
            up = Mathf.MoveTowards(up, shown ? 1f : 0f, Time.deltaTime * 4f);
            root.gameObject.SetActive(up > 0.001f);
            if (up <= 0.001f) return;
            float e = Mathf.SmoothStep(0f, 1f, up);
            float sway = Mathf.Sin(Time.time * 1.3f) * 0.004f;
            root.localPosition = new Vector3(0.16f, Mathf.Lerp(-0.42f, -0.08f, e) + sway, 0.33f);
            root.localScale = Vector3.one * 1.1f;
            root.localRotation = Quaternion.Euler(-8f + sway * 200f, -18f, 6f);
            knob.localRotation = Quaternion.Euler(0f, Mathf.InverseLerp(RadioController.FREQ_MIN, RadioController.FREQ_MAX, dial) * 300f, 0f);
            antenna.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.1f) * 2f, 0f, Mathf.Sin(Time.time * 1.7f) * 2f);
            bool on = tx && Mathf.Repeat(Time.time * (1.5f + signal * 6f), 1f) < 0.5f;
            led.sharedMaterial = on ? ledOn : ledOff;
            ledLight.enabled = on;
            // Pantalla: más brillo con más señal, parpadeo de interferencia lejos de la frecuencia.
            float glow = 0.35f + 0.65f * signal + (tx && signal < 0.3f ? Random.Range(-0.15f, 0.15f) : 0f);
            lcdMat.SetColor("_EmissiveColor", new Color(0.6f, 1f, 0.35f) * Mathf.Max(0.1f, glow) * baseGlow);
        }


        /// <summary>Lectura de la pantalla del walkie, encajada sobre la pantalla del modelo. Devuelve su rectángulo
        /// en el lienzo virtual (null si el walkie está guardado).</summary>
        public Rect? Draw(Camera cam, float dial, bool tx, float signal)
        {
            if (screen == null || up < 0.6f) return null;
            Vector3 a = cam.WorldToScreenPoint(screen.TransformPoint(new Vector3(-0.5f, 0.5f, -0.6f)));
            Vector3 b = cam.WorldToScreenPoint(screen.TransformPoint(new Vector3(0.5f, -0.5f, -0.6f)));
            var sr = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Screen.height - Mathf.Max(a.y, b.y), Mathf.Max(a.x, b.x), Screen.height - Mathf.Min(a.y, b.y));
            Rect v = GuiKit.ScreenToVirtual(sr);
            Color ink = GuiKit.Hex("#1f2a14"), dim = GuiKit.Hex("#bdb9a5");
            float u = v.width / 100f;   // escala relativa al tamaño de la pantalla en el lienzo virtual
            string freq = tx && signal < 0.15f && Random.value < 0.25f ? "8888" : dial.ToString("0");
            GuiKit.Text(tx ? "RX" : "--", v.x + 6f * u, v.y + 4f * u, Mathf.RoundToInt(11 * u), ink);
            GuiKit.Text(freq, v.center.x, v.y + 16f * u, Mathf.RoundToInt(30 * u), ink, 1, true, false);
            GuiKit.Text("kHz", v.xMax - 20f * u, v.y + 50f * u, Mathf.RoundToInt(9 * u), ink);
            for (int k = 0; k < 5; k++)
            {
                float h = (4f + k * 3f) * u;
                bool lit = signal > (k + 0.5f) / 5.5f;
                GuiKit.Fill(new Rect(v.x + (6f + k * 6f) * u, v.yMax - 6f * u - h, 4f * u, h), lit ? ink : new Color(ink.r, ink.g, ink.b, 0.18f));
            }
            var scale = new Rect(v.x + 40f * u, v.yMax - 12f * u, v.width - 46f * u, 5f * u);
            GuiKit.Fill(scale, new Color(ink.r, ink.g, ink.b, 0.25f));
            GuiKit.Fill(new Rect(scale.x + Mathf.InverseLerp(RadioController.FREQ_MIN, RadioController.FREQ_MAX, dial) * scale.width - u, scale.y - 2f * u, 2f * u, scale.height + 4f * u), ink);
            return v;
        }
    }
}
