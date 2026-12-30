// Llegada a la oficina (29-12-2026, fran: «cuando termine no aparezcas en la oficina sino que tengas que ir tú hasta ella»).
// Al acabar la intro se carga la escena del paseo con el jugador en el vestíbulo, en el mismo sitio y mirando a lo mismo que
// el último plano de la película, y hay que ir andando hasta la oficina. La radio de la mesa suena desde allí y guía.
// Al entrar, Mikel se sienta y empieza la noche. Morir y repetir va directo a la oficina (Flow.RetryNight).
// Lo crea Flow.StartArrival(); el paseo libre del menú de pausa no lo lleva.
using UnityEngine;

namespace DeadFrequency
{
    public class LlegadaOficina : MonoBehaviour
    {
        // Final del plano J de la intro (Story/Editor/DFIntroFilm.cs: última clave de «pos» y de «mira»). Si cambia allí, cambia aquí.
        public static readonly Vector3 FilmEye = new Vector3(-13.3f, 1.62f, 20.42f), FilmLook = new Vector3(-13.14f, 1.75f, 13.27f);
        static readonly Vector3 RoomMin = new Vector3(-2.2f, -1f, -2.4f), RoomMax = new Vector3(2.2f, 3.5f, 2.6f);   // por dentro de las persianas (x ±2,54)
        /// <summary>EV del paseo hasta la oficina. La película graba el vestíbulo con este mismo valor: así no cambia la luz al empezar a andar.</summary>
        public const float EntradaEV = 1.3f;
        const float SitTime = 2.2f;
        const float OjosI = 2.2f, LetreroI = 1.1f;

        /// <summary>Lo único que se añade al mapa en la llegada, igual en la película y andando: el letrero de la radio encendido a medias y los ojos
        /// hechos a la oscuridad (un relleno muy flojo que va con la cámara, porque Mikel aún no lleva linterna). Devuelve la de los ojos.</summary>
        public static Light Luces(Transform camara)
        {
            Light Luz(string n, Transform padre, Vector3 p, float i, Color col, float rango)
            { var g = new GameObject(n); g.transform.SetParent(padre, false); g.transform.localPosition = p; var l = DFLight.Add(g, LightType.Point, i); l.color = col; l.range = rango; return l; }
            Luz("Llegada_letrero", null, new Vector3(-13.14f, 3.2f, 15.2f), LetreroI, new Color(1f, 0.78f, 0.5f), 6f);
            return Luz("Llegada_ojos", camara, new Vector3(0.35f, 0.45f, -0.2f), OjosI, new Color(1f, 0.93f, 0.84f), 16f);
        }

        FirstPersonWalker walker;
        Camera cam;
        AudioSource amb, radio, radioVoice;
        Vector3 from, last; Quaternion fromRot;
        float t, moved, sitT = -1f, ojosI;
        Light ojos;
        bool gone;

        /// <summary>Para las pruebas: ya está dentro (sentándose o cargando la noche).</summary>
        public bool Arrived => sitT >= 0f;
        public FirstPersonWalker Walker => walker;

        void Start()
        {
            walker = FindAnyObjectByType<FirstPersonWalker>();
            if (walker == null) { Flow.StartNight(); gone = true; return; }
            cam = walker.GetComponentInChildren<Camera>();
            ojos = Luces(cam.transform); ojosI = ojos.intensity;
            var cc = walker.GetComponent<CharacterController>();
            cc.enabled = false;
            walker.transform.SetPositionAndRotation(new Vector3(FilmEye.x, 0.05f, FilmEye.z), Quaternion.LookRotation(StationFind.Flat(FilmLook - FilmEye)));
            cc.enabled = true;
            last = walker.transform.position;

            amb = StationFind.MakeSource(gameObject, 0f, true);
            amb.clip = Night.Clip("loop/ambience"); amb.volume = 0.3f;
            if (amb.clip != null) amb.Play();
            Transform r = StationFind.Find("hero_radio_root") ?? StationFind.Find("Radio");
            var go = new GameObject("Llegada_radio");
            go.transform.SetParent(transform, false);
            go.transform.position = r != null ? r.position : new Vector3(-0.5f, 0.8f, -0.88f);
            radio = Spatial(go, "loop/static", 0.35f);
            radioVoice = Spatial(go, "loop/musicbox", 0.5f);
        }

        static AudioSource Spatial(GameObject go, string clip, float vol)
        {
            var s = StationFind.MakeSource(go, 0f, true);
            s.clip = Night.Clip(clip); s.volume = vol;
            s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 2f; s.maxDistance = 34f; s.dopplerLevel = 0f;
            if (s.clip != null) s.Play();
            return s;
        }

        void Update()
        {
            if (gone || PauseMenu.Paused) return;
            t += Time.deltaTime;
            DFBrightness.ExtraEV = sitT < 0f ? EntradaEV : Mathf.Lerp(EntradaEV, -0.6f, sitT / SitTime);   // al sentarse baja a la de la noche
            if (sitT < 0f)
            {
                Vector3 p = walker.transform.position;
                moved += StationFind.Flat(p - last).magnitude; last = p;
                if (p.x > RoomMin.x && p.x < RoomMax.x && p.z > RoomMin.z && p.z < RoomMax.z) Sit();
                return;
            }
            sitT += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, sitT / SitTime);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(from, seatEye, k), Quaternion.Slerp(fromRot, seatRot, k));
            ojos.intensity = ojosI * (1f - k);
            cam.fieldOfView = Mathf.Lerp(fromFov, 72f, k);   // OfficeController.fieldOfView
            if (sitT < SitTime) return;
            gone = true;
            Flow.StartNight();
        }

        Vector3 seatEye = new Vector3(0f, 1.3f, 0.6f);
        Quaternion seatRot = Quaternion.Euler(8f, 180f, 0f);
        float fromFov;

        void Sit()
        {
            sitT = 0f;
            walker.enabled = false;
            var hands = walker.GetComponent<FirstPersonHands>();
            if (hands != null && walker.Flashlight != null && walker.Flashlight.isActiveAndEnabled) hands.Toggle();   // guarda la linterna
            from = cam.transform.position; fromRot = cam.transform.rotation; fromFov = cam.fieldOfView;
            // El mismo puesto que en la noche (OfficeController.SetupView).
            Transform eye = StationFind.Find("OfficeCam"), mon = StationFind.Find("Monitor");
            if (eye == null || mon == null) return;
            seatEye = eye.position;
            Vector3 dir = StationFind.BestAxis(eye, StationFind.Flat(mon.position - seatEye), true).normalized;
            if (StationFind.Flat(dir).sqrMagnitude < 0.05f) dir = StationFind.Flat(mon.position - seatEye).normalized;
            seatRot = Quaternion.Euler(Mathf.Clamp(-Mathf.Asin(dir.y) * Mathf.Rad2Deg, -25f, 25f), Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
        }

        void OnGUI()
        {
            if (gone || PauseMenu.Paused || walker == null || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            // El objetivo, siempre arriba a la izquierda (30-12, fran); los controles, abajo hasta que ande un poco.
            if (sitT < 0f && t > 1.5f) Objetivo.Pintar("Ve a la oficina. La radio está encendida.");
            float b = sitT >= 0f || moved > 2.5f ? 0f : Mathf.Clamp01((t - 2.5f) / 0.8f);
            if (b > 0f) GuiKit.Text("W A S D · andar      Ratón · mirar      Mayús · correr", GuiKit.W * 0.31f, 644f, 15, new Color(0.75f, 0.74f, 0.68f, b * 0.9f), 1);
        }
    }
}
