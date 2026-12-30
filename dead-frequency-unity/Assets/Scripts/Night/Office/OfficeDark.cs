// Todo el edificio a oscuras cuando el circuito de la luz no tiene corriente (fran, 29-12-2026: «quiero que la luz se vaya en todo el
// edificio y lo único que ilumine la oficina sean las cámaras»). Pasa con la sobretensión del cuadro de detrás y con cualquier
// fundido o reinicio de ese fusible; vuelve en cuanto se rearma en la CAM 6. Se apagan las lámparas en tiempo real, las bombillas,
// tubos y rótulos de todas las salas, y se anula la luz horneada (DFBrightness.Blackout). Quedan el resplandor del monitor sobre la
// mesa, los pilotos de los mandos y, en las cámaras, su propia luz de relleno: lo justo para intuir a quien haya.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadFrequency
{
    public class OfficeDark : MonoBehaviour
    {
        static readonly string[] LightNames = { "lamp_spot", "lamp_bounce", "ceiling_fluo", "vestibulo_parpadeo", "bombilla_parpadeo" };
        // Lo que no depende de ese fusible o hace falta para jugar: pantallas, teclado, pilotos de las puertas y de los fusibles, radio,
        // rótulos del directo (los lleva el jefe de la noche 5) y el cielo de la ventana.
        static readonly string[] Keep = { "tv_", "kb_", "door_led", "fuse_", "radio_", "cuadro_", "gen_gauge", "onair", "endirecto", "window_night" };

        /// <summary>0 = con luz · 1 = a oscuras.</summary>
        public static float Dark { get; private set; }

        class Lamp { public Renderer r; public MaterialPropertyBlock before; public LightProbeUsage probes; public bool desk; }
        readonly List<Light> lights = new List<Light>();
        readonly List<Lamp> lamps = new List<Lamp>();
        MaterialPropertyBlock off;
        OfficeController office;
        Light screen;   // el resplandor del monitor sobre la mesa
        bool wasOut, lampsOff;
        float backAt = -1f;

        void Start()
        {
            office = GetComponent<OfficeController>();
            off = new MaterialPropertyBlock();
            off.SetColor("_EmissiveColor", Color.black);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (System.Array.IndexOf(LightNames, l.name) >= 0) lights.Add(l);
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (System.Array.Exists(Keep, k => r.name.StartsWith(k)) || r.GetComponentInParent<Animator>() != null) continue;
                bool glows = false;
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.HasProperty("_EmissiveColor") && m.GetColor("_EmissiveColor").maxColorComponent > 0.01f) glows = true;
                bool desk = r.name.StartsWith("desk_lamp");
                if (glows || desk) lamps.Add(new Lamp { r = r, probes = r.lightProbeUsage, desk = desk });
            }
            Transform tv = StationFind.Find("tv_screen");
            var glass = tv != null ? tv.GetComponent<Renderer>() : null;
            if (glass != null && office != null)
            {
                var g = new GameObject("monitor_resplandor");
                g.transform.SetParent(transform, false);
                // Justo detrás del cristal y sin sombras: alumbra la mesa, las paredes y el cuadro de detrás, pero no su propia pantalla.
                Vector3 back = glass.bounds.center - office.EyePos; back.y = 0f;
                g.transform.position = glass.bounds.center + back.normalized * 0.12f;
                screen = DFLight.Add(g, LightType.Point, 1.1f);
                screen.range = 7f; screen.color = new Color(0.62f, 0.8f, 1f); screen.shadows = LightShadows.None; screen.enabled = false;
            }
            Debug.Log("[Office] dependen del fusible de la luz: " + lights.Count + " luces y " + lamps.Count + " lámparas y rótulos");
        }

        void OnDestroy() { Dark = 0f; DFBrightness.Blackout = 0f; }

        void LateUpdate()
        {
            bool isOut = Night.Power != null && Night.Power.Blown(Fuse.LightsCams);
            if (wasOut && !isOut) backAt = Time.time;
            wasOut = isOut;
            // Al volver, los tubos parpadean un momento antes de quedarse encendidos.
            float back = Time.time - backAt;
            bool dark = isOut || (backAt >= 0f && back < 0.7f && Mathf.PerlinNoise(back * 14f, 0.7f) < 0.5f);
            Dark = Mathf.MoveTowards(Dark, dark ? 1f : 0f, Time.deltaTime * 9f);
            foreach (var l in lights) if (l != null && l.enabled == dark) l.enabled = !dark;
            if (dark != lampsOff) SetLamps(dark);
            if (screen != null)
            {
                bool on = Dark > 0.5f;
                if (screen.enabled != on) screen.enabled = on;
            }
            DFBrightness.Blackout = Dark;
        }

        void SetLamps(bool dark)
        {
            lampsOff = dark;
            foreach (var l in lamps)
            {
                if (l.r == null) continue;
                if (dark)
                {
                    l.before = null;
                    if (l.r.HasPropertyBlock()) { l.before = new MaterialPropertyBlock(); l.r.GetPropertyBlock(l.before); }
                    l.r.SetPropertyBlock(off);
                }
                else l.r.SetPropertyBlock(l.before);
                // El flexo toma la luz de las sondas, que se hornearon con él encendido.
                if (l.desk) l.r.lightProbeUsage = dark ? LightProbeUsage.Off : l.probes;
            }
        }
    }
}
