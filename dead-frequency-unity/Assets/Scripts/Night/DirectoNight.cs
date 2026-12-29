// Noche 5: EN DIRECTO, en 3D (decidido el 28-11-2026: las noches 5, 7 y 9 son minijuegos en 3D, como el archivo).
// Va sobre la escena del paseo (DFDirectoBuild la añade). Fases: paseo hasta el Estudio A → cinemática (Mikel se sienta
// en la silla del invitado, en el escenario) → cinco vistas fijas:
//   0 la mesa del invitado (monitor con la frecuencia + teclado) · 1 y 2 las puertas del fondo que dan al archivo (el Coro)
//   3 el Locutor en su micro · 4 el patio de butacas (Kila).
// El programa va por bloques: en cada uno el monitor da una frecuencia; con el walkie sintonizada, una voz de máquina
// dicta 4 cifras que hay que teclear en la mesa antes de que acabe el bloque. Tres fallos y el Locutor viene a por ti.
// Kila salta de fila en fila hacia el escenario mientras no la miras (mirarla un rato la hace retroceder).
// El Coro sale por una de las dos puertas del fondo (vienen de su sala, el archivo): linterna sobre la cabeza de ojos blancos.
// Pruebas: -dfdirecto -dfshot <dir> → capturas y estado.txt.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class DirectoNight : MonoBehaviour
    {
        public GameObject coroModel, locutorModel, mascotaModel;
        /// <summary>El modelo de Kila (asignado en la escena del paseo): también lo usa la noche 6 (ControlNight).</summary>
        public static GameObject MascotaPrefab;

        enum Phase { Walk, Cinematic, Static, Dead, Won }
        Phase phase = Phase.Walk;
        float phaseT;

        // Estudio A (coordenadas de Unity, medidas con DFDump): escenario a 0,5 m, borde en z 26,6, telón del fondo en
        // z 23,64, micro del Locutor en (-0,2, 25,9), butacas de z 27,3 a 33,3.
        Vector3 Eye = new Vector3(2.55f, 1.62f, 25.15f);
        static readonly Vector3 MicPos = new Vector3(-0.2f, 0.5f, 25.55f);
        static readonly float[] RowZ = { 33.0f, 32.0f, 31.0f, 30.0f, 29.0f, 28.0f, 27.2f };
        // Las dos puertas del fondo del estudio, a los lados del escenario, que dan al archivo (la sala del Coro).
        static readonly Vector3[] CoroDoors = { new Vector3(-5.5f, 0f, 23.95f), new Vector3(5.5f, 0f, 23.95f) };
        const int ViewDesk = 0, ViewDoorR = 1, ViewDoorL = 2, ViewLocutor = 3, ViewSeats = 4, Views = 5;
        int coroDoor;
        int CoroView => coroDoor == 0 ? ViewDoorL : ViewDoorR;
        static readonly string[] ViewNames = { "LA MESA DEL INVITADO", "PUERTA DERECHA (AL ARCHIVO)", "PUERTA IZQUIERDA (AL ARCHIVO)", "EL LOCUTOR", "EL PATIO DE BUTACAS" };
        Vector3[] viewTargets;
        int view;
        Quaternion camTarget;

        FirstPersonWalker walker;
        Camera cam;
        Light lamp, locSpot;
        AudioSource staticSrc, sfxSrc, boxSrc, chantSrc;
        readonly WalkieView walkieView = new WalkieView();
        bool walkie;
        float dial = 1030f;
        string sub; float subUntil;
        string deathText;
        readonly List<GameObject> props = new List<GameObject>();
        Material onAirMat;

        // ---- Programa (Locutor)
        const int Segments = 6, MaxStrikes = 3;
        const float SegLive = 32f, DigitEvery = 1.15f;
        int seg, strikes;
        bool live;
        float liveSince, nextSeg, freq, heardT, segPauseT;
        string code = "", typed = "";
        int heard;
        GameObject locutor;
        static readonly string[] DigitWords = { "cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve" };
        static readonly string[] LocLive =
        {
            "Locutor: «¡Volvemos en directo! Querido invitado, sintonice y díganos su número de la suerte.»",
            "Locutor: «Siguiente bloque. El público está impaciente... ¿verdad que sí?»",
            "Locutor: «Tres, dos, uno... ¡EN ANTENA!»",
            "Locutor: «Un concurso, querido oyente. Si acierta, se queda. Si falla... también se queda.»",
            "Locutor: «Silencio en la sala. Nuestro invitado va a concentrarse.»",
            "Locutor: «Último bloque. Como en el 83. Un aplauso para el invitado.»",
        };
        static readonly string[] LocOk =
        {
            "Locutor: «¡Correcto! ¡Un aplauso!» (Aplausos que nadie da.)",
            "Locutor: «Maravilloso. La audiencia le adora, invitado.»",
            "Locutor: «¡Exacto! Le dije que tenía buen oído.»",
        };
        static readonly string[] LocFail =
        {
            "Locutor: «Oh... qué pena. La audiencia se marcha.» (El cartel de APLAUSOS parpadea y se apaga.)",
            "Locutor: «Error. Error en antena. Eso no se perdona.»",
            "Locutor: «La emisión debe continuar... sin usted, si hace falta.»",
        };

        // ---- Kila
        GameObject kila;
        int kilaRow = -1;          // -1 aún no ha salido · 0..6 filas (0 = la última) · 7 el borde del escenario
        float kilaNext, kilaWatch, kilaX;
        const float KilaStep = 7.5f, KilaPushBack = 2.4f;

        // ---- Coro
        GameObject coro;
        Light coroLight;
        Transform[] heads, headEnd;
        Vector3[] faceLocal;
        Quaternion[] headBase;
        Quaternion coroBaseRot;
        GameObject[] eyes;
        int coroFace, dwellFace = -1;
        float coroNext, coroOpenedAt = -1f, dwellT, nextPose;
        float bodyYaw, bodyLean, bodyYawT, bodyLeanT;
        readonly float[] headYaw = new float[3], headPitch = new float[3], headYawT = new float[3], headPitchT = new float[3];
        Vector3 coroHome;
        AudioClip curtainClip, applause;
        const float CoroWindow = 10f;
        static readonly string[] CoroLines =
        {
            "Tres voces, muy bajito: «¿Nos miras?»",
            "Alguien tararea la sintonía del programa desde el pasillo.",
            "«Nosotros también queremos salir en antena.»",
            "Una respiración, luego tres, a destiempo.",
        };

        // ------------------------------------------------------------------ Arranque
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootFromArgs()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfdirecto") >= 0 && SceneManager.GetActiveScene().name != Flow.WalkScene)
                SceneManager.LoadScene(Flow.WalkScene);
        }

        public static bool ShouldRun()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfdirecto") >= 0) return true;
            return false;   // aparcada (30-11): la noche 5 vuelve a la oficina; solo se abre con -dfdirecto
        }

        string shotDir;

        void Start()
        {
            if (mascotaModel != null) MascotaPrefab = mascotaModel;
            if (!ShouldRun()) { Destroy(this); return; }
            walker = FindAnyObjectByType<FirstPersonWalker>();
            cam = walker != null ? walker.GetComponentInChildren<Camera>() : Camera.main;
            staticSrc = StationFind.MakeSource(gameObject, 0f, true);
            staticSrc.clip = Night.Clip("loop/static");
            sfxSrc = StationFind.MakeSource(gameObject, 0f, false);
            boxSrc = StationFind.MakeSource(gameObject, 0f, true);
            boxSrc.clip = Night.Clip("loop/musicbox");
            chantSrc = StationFind.MakeSource(gameObject, 0f, true);
            chantSrc.clip = Night.Clip("loop/coro_gregoriano");
            curtainClip = ArchivoNight.CurtainClip();
            applause = ApplauseClip();
            Say("Mikel: «El invitado. Me ha guardado el asiento del invitado.» (Ve al Estudio A.)", 6f);
            Transform entrada = StationFind.Find("Spawn_vestibulo_s") ?? StationFind.Find("Spawn_vestibulo");
            if (entrada != null && walker != null) Teleport(entrada.position + Vector3.up * 0.05f, new Vector3(0f, 0f, 30f));
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-dfshot");
            if (i >= 0 && i + 1 < args.Length) shotDir = args[i + 1];
            if (System.Array.IndexOf(args, "-dfdirecto") >= 0 && walker != null) Teleport(new Vector3(0f, 0.05f, 30.5f), new Vector3(0f, 1f, 25f));
            if (shotDir != null) StartCoroutine(SelfTest());
        }

        void Teleport(Vector3 pos, Vector3 lookAt)
        {
            var cc = walker.GetComponent<CharacterController>();
            cc.enabled = false;
            walker.transform.position = pos;
            walker.transform.rotation = Quaternion.LookRotation(StationFind.Flat(lookAt - pos));
            cc.enabled = true;
        }

        void OnDestroy() => DFBrightness.ExtraEV = 0f;

        void Say(string s, float secs) { sub = s; subUntil = Time.time + secs; }
        void Sfx(string id, float v = 1f) { if (AmbienceController.IsKeyClick(id)) return; StationFind.PlayOneShot(sfxSrc, Night.Clip(id), v); }

        void Update()
        {
            if (PauseMenu.Paused) return;
            phaseT += Time.deltaTime;
            switch (phase)
            {
                case Phase.Walk:
                    Vector3 p = walker != null ? walker.transform.position : Vector3.zero;
                    if (p.z > 26.9f && p.z < 34f && Mathf.Abs(p.x) < 5.5f) BeginCinematic();
                    break;
                case Phase.Cinematic: UpdateCinematic(); break;
                case Phase.Static: UpdateStatic(); break;
                case Phase.Dead:
                    UpdateDeathLunge();
                    goto case Phase.Won;
                case Phase.Won:
                    if (phaseT > 2.5f && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                    {
                        if (phase == Phase.Won) { if (Flow.Active) Flow.NightWon(); else Reload(); }
                        else if (Flow.Active) Flow.RetryNight(); else Reload();
                    }
                    break;
            }
        }

        static void Reload() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // ------------------------------------------------------------------ Cinemática
        Vector3 camFrom;
        Quaternion camFromRot;

        void BeginCinematic()
        {
            phase = Phase.Cinematic; phaseT = 0f;
            walker.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            cam.transform.SetParent(null, true);
            foreach (var fl in cam.GetComponentsInChildren<Light>(true))
            {
                fl.intensity *= 0.35f;
                fl.transform.localPosition = new Vector3(-0.15f, -0.12f, 0.1f);
            }
            cam.useOcclusionCulling = false;
            camFrom = cam.transform.position; camFromRot = cam.transform.rotation;
            viewTargets = new[]
            {
                Eye + new Vector3(0.5f, -0.55f, 0.4f),           // la mesa, a la derecha y abajo
                CoroDoors[1] + new Vector3(0f, 1.4f, -0.2f),     // puerta derecha del fondo (detrás, a la derecha)
                CoroDoors[0] + new Vector3(0f, 1.4f, -0.2f),     // puerta izquierda del fondo
                MicPos + new Vector3(0f, 1.15f, 0.1f),           // el Locutor
                new Vector3(0.8f, 0.9f, 30.2f),                  // el patio de butacas
            };
            SpawnSet();
            if (locutorModel != null)
            {
                locutor = ArchivoNight.Spawn(locutorModel, MicPos, Quaternion.LookRotation(new Vector3(0.55f, 0f, 1f)));
                var lg = new GameObject("directo_foco_locutor");
                lg.transform.position = MicPos + new Vector3(0.6f, 3.4f, 1.6f);
                lg.transform.LookAt(MicPos + Vector3.up * 1.2f);
                locSpot = DFLight.Add(lg, LightType.Spot, 3.2f);
                locSpot.spotAngle = 32f; locSpot.range = 7f; locSpot.color = new Color(1f, 0.85f, 0.62f);
            }
            if (mascotaModel != null) { kila = ArchivoNight.Spawn(mascotaModel, new Vector3(0f, 0f, 33.5f), Quaternion.identity); kila.SetActive(false); }
            SpawnCoro();
            var lgo = new GameObject("directo_linterna");
            lamp = DFLight.Add(lgo, LightType.Spot, 3f);
            lamp.spotAngle = 15f; lamp.innerSpotAngle = 7f; lamp.range = 12f; lamp.intensity *= 1.6f; lamp.enabled = false;
            lamp.color = new Color(1f, 0.92f, 0.78f);
            Transform glass = StationFind.Find("onair_glass");
            if (glass != null) onAirMat = glass.GetComponent<Renderer>().material;
            SetOnAir(false);
            // Luz de escenario (cálida) y un resto muy tenue sobre las butacas: se ve a Kila, pero apenas.
            Light Wash(string n, Vector3 at, Vector3 to, float i, float ang, Color c)
            {
                var g = new GameObject(n); g.transform.position = at; g.transform.LookAt(to);
                var l = DFLight.Add(g, LightType.Spot, i); l.spotAngle = ang; l.range = 14f; l.color = c; return l;
            }
            Wash("directo_escenario", new Vector3(0f, 5.2f, 28.5f), new Vector3(0f, 0.5f, 24.8f), 4.5f, 75f, new Color(1f, 0.82f, 0.6f));
            Wash("directo_butacas", new Vector3(0f, 4.2f, 26.4f), new Vector3(0f, 0f, 31f), 1.6f, 80f, new Color(0.55f, 0.62f, 0.85f));
            DFBrightness.ExtraEV = 0f;
            Say("(Sobre el escenario hay una silla con un cartel escrito a mano: «INVITADO». Te sientas.)", 6f);
        }

        void UpdateCinematic()
        {
            float k = Mathf.SmoothStep(0f, 1f, phaseT / 3.5f);
            cam.transform.position = Vector3.Lerp(camFrom, Eye, k);
            cam.transform.rotation = Quaternion.Slerp(camFromRot, Quaternion.LookRotation(viewTargets[ViewLocutor] - Eye), k);
            if (phaseT > 4.2f && phaseT - Time.deltaTime <= 4.2f)
                Say("Locutor: «¡Buenas noches, oyentes de Kilohercio! ¡BIENVENIDOS A LA HORA KILOHERCIO, en directo! Hoy tenemos un invitado muy especial.»", 6f);
            if (phaseT > 7.5f)
            {
                phase = Phase.Static; phaseT = 0f;
                SetView(ViewLocutor);
                nextSeg = Time.time + 6f;
                kilaNext = Time.time + 22f;
                coroNext = Time.time + 38f;
                Say("Locutor: «Cuando se encienda el cartel, mire el monitor de su mesa, sintonice y díganos lo que oiga. Si me deja sin audiencia... ya sabe.»", 7f);
            }
        }

        /// <summary>Silla y mesa del invitado (primitivas con materiales de la estación) en el lado derecho del escenario.</summary>
        void SpawnSet()
        {
            Material Mat(string n) { Transform t = StationFind.Find(n); return t != null ? t.GetComponent<Renderer>().sharedMaterial : null; }
            Material wood = Mat("coro_stool0"), skai = Mat("chair_seat"), dark = Mat("onair_box");
            GameObject Prim(Vector3 pos, Vector3 size, Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(g.GetComponent<Collider>());
                g.transform.position = pos; g.transform.localScale = size;
                if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
                props.Add(g);
                return g;
            }
            Vector3 seat = new Vector3(Eye.x, 0.5f, Eye.z - 0.05f);
            Prim(seat + new Vector3(0f, 0.45f, 0f), new Vector3(0.46f, 0.06f, 0.44f), skai);                 // asiento
            foreach (var o in new[] { new Vector3(-0.2f, 0f, -0.19f), new Vector3(0.2f, 0f, -0.19f), new Vector3(-0.2f, 0f, 0.19f), new Vector3(0.2f, 0f, 0.19f) })
                Prim(seat + o + new Vector3(0f, 0.22f, 0f), new Vector3(0.04f, 0.44f, 0.04f), dark);
            Vector3 desk = new Vector3(Eye.x + 0.5f, 0.5f, Eye.z + 0.4f);   // a la derecha: no tapa las butacas
            Prim(desk + new Vector3(0f, 0.72f, 0f), new Vector3(0.9f, 0.04f, 0.5f), wood);                  // tablero
            Prim(desk + new Vector3(0f, 0.36f, 0.22f), new Vector3(0.86f, 0.72f, 0.03f), wood);             // faldón
            Prim(desk + new Vector3(-0.22f, 0.86f, 0.12f), new Vector3(0.3f, 0.24f, 0.2f), dark);           // monitor
            Prim(desk + new Vector3(0.2f, 0.75f, -0.05f), new Vector3(0.18f, 0.02f, 0.22f), dark);          // teclado
            Prim(desk + new Vector3(0.35f, 0.8f, 0.12f), new Vector3(0.03f, 0.16f, 0.03f), Mat("mic"));     // micro de mesa
        }

        // ------------------------------------------------------------------ Vistas
        void SetView(int v)
        {
            view = (v + Views) % Views;
            camTarget = Quaternion.LookRotation(viewTargets[view] - Eye);
            Sfx("sfx/cam_" + Random.Range(0, 3), 0.35f);
        }

        void UpdateStatic()
        {
            cam.transform.position = Eye;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, camTarget, Time.deltaTime * 8f);
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) SetView(view - 1);
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) SetView(view + 1);
            if (view != ViewDesk) for (int i = 0; i < Views; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) SetView(i);
            if (Input.GetKeyDown(KeyCode.Tab)) { walkie = !walkie; Sfx("sfx/toggle_" + (walkie ? 0 : 1), 0.5f); }
            UpdateLamp();
            UpdateShow();
            UpdateKila();
            UpdateCoro();
            walkieView.Update(cam, walkie, dial, live, Signal);
        }

        void UpdateLamp()
        {
            if (lamp == null) return;
            lamp.enabled = true;
            Ray ray = shotDir != null ? new Ray(Eye, viewTargets[view] - Eye) : cam.ScreenPointToRay(Input.mousePosition);
            Vector3 from = Eye - cam.transform.right * 0.15f - Vector3.up * 0.1f + cam.transform.forward * 0.1f;
            Vector3 at = Physics.Raycast(ray, out RaycastHit hit, 30f) ? hit.point : ray.GetPoint(10f);
            lamp.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        }

        // ------------------------------------------------------------------ El programa
        float Signal => walkie && live ? Mathf.Clamp01(1f - Mathf.Abs(dial - freq) / 400f) : 0f;
        bool Tuned => walkie && live && Mathf.Abs(dial - freq) <= RadioController.LOCK_RANGE;

        void SetOnAir(bool on)
        {
            if (onAirMat != null && onAirMat.HasProperty("_EmissiveColor"))
                onAirMat.SetColor("_EmissiveColor", on ? new Color(1f, 0.08f, 0.04f) * 40f : new Color(0.1f, 0.01f, 0f));
            if (locSpot != null) locSpot.intensity = on ? 3.2f * 1.6f : 3.2f;
        }

        void StartSegment()
        {
            live = true; liveSince = Time.time;
            freq = NightBoss.SignalFreq(Random.Range(RadioController.FREQ_MIN + 40f, RadioController.FREQ_MAX - 40f));
            code = ""; for (int i = 0; i < 4; i++) code += Random.Range(0, 10).ToString();
            typed = ""; heard = 0; heardT = 0f;
            SetOnAir(true);
            Sfx("sfx/sting", 0.5f);
            Say(LocLive[seg % LocLive.Length], 5f);
        }

        void EndSegment(bool ok)
        {
            live = false;
            SetOnAir(false);
            if (ok)
            {
                seg++;
                StationFind.PlayOneShot(sfxSrc, applause, 0.6f);
                Say(LocOk[Random.Range(0, LocOk.Length)], 4f);
                if (seg >= Segments) { Win(); return; }
            }
            else
            {
                strikes++;
                Sfx("sfx/feedback", 0.5f);
                Say(LocFail[Mathf.Min(strikes - 1, LocFail.Length - 1)], 4.5f);
                if (strikes >= MaxStrikes) { Die("EL LOCUTOR TE HA SACADO EN ANTENA"); return; }
            }
            nextSeg = Time.time + Random.Range(9f, 13f);
        }

        void UpdateShow()
        {
            if (!live) { staticSrc.volume = walkie ? 0.1f : 0f; if (walkie && !staticSrc.isPlaying) staticSrc.Play(); if (Time.time >= nextSeg) StartSegment(); return; }

            // Sintonizar: rueda (10 kHz por paso), Q/R (barrido) y Mayús para afinar despacio.
            float fine = Input.GetKey(KeyCode.LeftShift) ? 0.25f : 1f;
            if (Input.mouseScrollDelta.y != 0f && walkie) dial = Mathf.Clamp(dial + Mathf.Sign(Input.mouseScrollDelta.y) * 10f, RadioController.FREQ_MIN, RadioController.FREQ_MAX);
            if (walkie && Input.GetKey(KeyCode.Q)) dial = Mathf.Max(RadioController.FREQ_MIN, dial - 160f * fine * Time.deltaTime);
            if (walkie && Input.GetKey(KeyCode.R)) dial = Mathf.Min(RadioController.FREQ_MAX, dial + 160f * fine * Time.deltaTime);
            float dist = Mathf.Abs(dial - freq);
            if (!staticSrc.isPlaying) staticSrc.Play();
            staticSrc.volume = walkie ? Mathf.Lerp(0.05f, 0.55f, Mathf.Clamp01(dist / 300f)) : 0.05f;

            // Dictado: mientras está sintonizado, una cifra cada DigitEvery s.
            if (Tuned && heard < 4)
            {
                heardT += Time.deltaTime;
                if (heardT >= DigitEvery)
                {
                    heardT = 0f;
                    int d = code[heard] - '0';
                    heard++;
                    StationFind.PlayOneShot(sfxSrc, Night.Clip("sfx/chime"), 0.35f);
                    sfxSrc.pitch = 0.8f + d * 0.06f;
                    Say("Voz de máquina (walkie): «" + string.Join("... ", System.Array.ConvertAll(code.Substring(0, heard).ToCharArray(), c => DigitWords[c - '0'])) + "...»", 6f);
                }
            }

            // Teclado de la mesa (solo mirándola): cifras, retroceso y Enter.
            if (view == ViewDesk)
            {
                for (int k = 0; k <= 9; k++)
                    if ((Input.GetKeyDown(KeyCode.Alpha0 + k) || Input.GetKeyDown(KeyCode.Keypad0 + k)) && typed.Length < 4) { typed += k; Sfx("sfx/click_" + Random.Range(0, 5), 0.4f); }
                if (Input.GetKeyDown(KeyCode.Backspace) && typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
                if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && typed.Length == 4) { EndSegment(typed == code); return; }
            }
            if (Time.time - liveSince > SegLive) EndSegment(false);
        }

        // ------------------------------------------------------------------ Kila
        void UpdateKila()
        {
            if (kila == null) return;
            float dist = kilaRow < 0 ? 99f : Vector3.Distance(Eye, kila.transform.position);
            boxSrc.volume = kilaRow < 0 ? 0f : Mathf.Lerp(0.45f, 0.06f, Mathf.InverseLerp(2f, 9f, dist)) * GameSettings.Music;
            if (kilaRow >= 0 && !boxSrc.isPlaying) boxSrc.Play();
            if (Time.time < kilaNext && kilaRow < 0) return;
            if (kilaRow < 0) { MoveKila(0); Say("(Una caja de música empieza a sonar al fondo del patio de butacas.)", 5f); return; }

            if (view == ViewSeats)
            {
                // Mirarla la para; mirarla un rato la hace retroceder una fila.
                kilaWatch += Time.deltaTime;
                kilaNext += Time.deltaTime;
                if (kilaWatch >= KilaPushBack && kilaRow > 0) { kilaWatch = 0f; MoveKila(kilaRow - 1); Say("(Kila se encoge y vuelve una fila atrás. No le gusta que la miren.)", 3.5f); }
                return;
            }
            kilaWatch = 0f;
            if (Time.time < kilaNext) return;
            if (kilaRow >= RowZ.Length) { Die("KILA HA SUBIDO AL ESCENARIO"); return; }
            MoveKila(kilaRow + 1);
            if (kilaRow == RowZ.Length) Say("(Algo pesado sube los peldaños del escenario. Tilín, tilín.)", 4f);
        }

        void MoveKila(int row)
        {
            kilaRow = row;
            kilaNext = Time.time + KilaStep * Mathf.Lerp(1f, 0.7f, seg / (float)Segments);
            kilaX = row >= RowZ.Length ? Random.Range(-1.5f, 1.5f) : Random.Range(-3.3f, 3.3f);
            Vector3 pos = row >= RowZ.Length ? new Vector3(kilaX, 0.5f, 26.25f) : new Vector3(kilaX, 0f, RowZ[row]);
            // 29-12: ya no aparece en la fila siguiente, va hasta ella a saltos por encima de las butacas.
            bool first = !kila.activeSelf;
            Vector3 from = first ? pos + Vector3.forward * 1.6f : Marcha.On(kila).Now;
            kila.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(StationFind.Flat(Eye - pos)));
            Marcha.LlegarDesde(kila, from, row >= RowZ.Length ? 0.3f : 0.55f, Mathf.Max(1f, Vector3.Distance(from, pos) / 3.2f));
            Sfx("sfx/knock_" + Random.Range(0, 2), 0.25f);
        }

        // ------------------------------------------------------------------ Coro (por las puertas del fondo, desde el archivo)
        void SpawnCoro()
        {
            if (coroModel == null) return;
            coroHome = CoroDoors[0];
            coro = ArchivoNight.Spawn(coroModel, coroHome, Quaternion.LookRotation(StationFind.Flat(Eye - coroHome)));
            heads = new Transform[3];
            for (int h = 0; h < 3; h++) heads[h] = StationFind.FindDeep(coro.transform, "head" + h);
            coroBaseRot = coro.transform.rotation;
            CoroSpringBones.Setup(coro.transform.GetChild(0).gameObject);
            headEnd = new Transform[3]; faceLocal = new Vector3[3]; headBase = new Quaternion[3];
            for (int h = 0; h < 3; h++)
            {
                if (heads[h] == null) continue;
                headEnd[h] = StationFind.FindDeep(heads[h], heads[h].name + "_end");
                faceLocal[h] = Quaternion.Inverse(heads[h].rotation) * coro.transform.forward;
                headBase[h] = Quaternion.Inverse(coroBaseRot) * heads[h].rotation;
            }
            var cl = new GameObject("coro_luz");
            cl.transform.SetParent(coro.transform, false);
            cl.transform.localPosition = new Vector3(0f, 2.0f, 0.6f);
            coroLight = DFLight.Add(cl, LightType.Point, 0.35f);
            coroLight.range = 1.6f; coroLight.color = new Color(1f, 0.6f, 0.45f);
            ShowCoro(false);
        }

        /// <summary>De dónde sale el Coro al abrirse su puerta: del archivo, por detrás del hueco.</summary>
        Vector3 CoroBack(int door) => StationFind.Flat(CoroDoors[door] - Eye).normalized * 1.8f;

        void ShowCoro(bool on)
        {
            foreach (var rr in coro.GetComponentsInChildren<Renderer>(true)) rr.enabled = on;
            if (coroLight != null) coroLight.enabled = on;
        }

        Vector3 HeadCenter(int h) => headEnd != null && headEnd[h] != null ? Vector3.Lerp(heads[h].position, headEnd[h].position, 0.45f) : heads[h].position + heads[h].up * 0.1f;

        void PoseCoro()
        {
            bodyYawT = Random.Range(-30f, 30f);
            bodyLeanT = Random.Range(-10f, 10f);
            for (int h = 0; h < 3; h++)
            {
                bool watcher = h == coroFace;
                headYawT[h] = watcher ? 0f : Random.Range(-70f, 70f);
                headPitchT[h] = watcher ? Random.Range(-8f, 8f) : Random.Range(20f, 45f);
            }
            nextPose = Time.time + Random.Range(2.2f, 3.5f);
        }

        void AnimateCoro()
        {
            if (coro == null || heads == null) return;
            if (Time.time >= nextPose) PoseCoro();
            float k = Time.deltaTime * 2.2f;
            bodyYaw = Mathf.Lerp(bodyYaw, bodyYawT, k);
            bodyLean = Mathf.Lerp(bodyLean, bodyLeanT, k);
            Quaternion body = coroBaseRot * Quaternion.Euler(bodyLean, bodyYaw, 0f);
            coro.transform.rotation = body;
            for (int h = 0; h < 3; h++)
            {
                if (heads[h] == null) continue;
                headYaw[h] = Mathf.Lerp(headYaw[h], headYawT[h], k);
                headPitch[h] = Mathf.Lerp(headPitch[h], headPitchT[h], k);
                Quaternion baseWorld = body * headBase[h];
                Quaternion turn = Quaternion.identity;
                if (h == coroFace)
                {
                    Vector3 to = (Eye - HeadCenter(h)).normalized, fwd = baseWorld * faceLocal[h];
                    turn = Quaternion.FromToRotation(StationFind.Flat(fwd).normalized, StationFind.Flat(to).normalized);
                }
                heads[h].rotation = turn * Quaternion.AngleAxis(headYaw[h], Vector3.up) * Quaternion.AngleAxis(headPitch[h], body * Vector3.right) * baseWorld;
            }
            PlaceEyes();
        }

        /// <summary>Centro de la máscara h en el mundo (para saber a qué cabeza apunta la linterna).</summary>
        Vector3 MaskCenter(int h) => coro.transform.GetChild(0).TransformPoint(CoroEyesData.Center[h]);

        void MakeEyes()
        {
            if (eyes != null) foreach (var e in eyes) Destroy(e);
            eyes = new GameObject[2];
            Transform bulb = StationFind.Find("ar_bulb_main");
            for (int i = 0; i < 2; i++)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(e.GetComponent<Collider>());
                e.transform.localScale = Vector3.one * 0.024f;
                if (bulb != null) e.GetComponent<Renderer>().sharedMaterial = bulb.GetComponent<Renderer>().sharedMaterial;
                eyes[i] = e;
            }
            PlaceEyes();
        }

        void PlaceEyes()
        {
            // La malla del Coro está pegada a «root»: las máscaras no siguen a los huesos de cabeza. Los ojos van sobre la
            // máscara medida en el modelo (Editor/DFCoroEyes → CoroEyesData), no sobre el hueso.
            if (eyes == null || eyes[0] == null || coro == null) return;
            Transform model = coro.transform.GetChild(0);
            for (int i = 0; i < eyes.Length; i++)
                if (eyes[i] != null) eyes[i].transform.position = model.TransformPoint(CoroEyesData.Eyes[coroFace][i]);
        }

        int FaceUnder(Ray ray)
        {
            if (heads == null) return -1;
            int best = -1; float bd = 0.25f;
            for (int h = 0; h < 3; h++)
            {
                if (heads[h] == null) continue;
                float dd = Vector3.Cross(ray.direction, MaskCenter(h) - ray.origin).magnitude;
                if (dd < bd) { bd = dd; best = h; }
            }
            return best;
        }

        void UpdateCoro()
        {
            if (coro == null) return;
            bool open = coroOpenedAt >= 0f;
            if (!open && Time.time >= coroNext)
            {
                coroOpenedAt = Time.time;
                coroFace = Random.Range(0, 3);
                coroDoor = Random.Range(0, 2);
                coroHome = CoroDoors[coroDoor];
                coro.transform.position = coroHome;
                coroBaseRot = Quaternion.LookRotation(StationFind.Flat(Eye - coroHome));
                ShowCoro(true); Marcha.LlegarDesde(coro, coroHome + CoroBack(coroDoor)); PoseCoro(); bodyYaw = bodyYawT; bodyLean = bodyLeanT; AnimateCoro(); MakeEyes();
                StationFind.PlayOneShot(sfxSrc, curtainClip, 0.9f);
                Sfx("sfx/door_open", 0.6f);
                Say("(Se abre la puerta " + (coroDoor == 0 ? "izquierda" : "derecha") + " del fondo, la del archivo.) " + CoroLines[Random.Range(0, CoroLines.Length)], 5f);
                open = true;
            }
            if (!open) return;
            AnimateCoro();
            if (view == CoroView && shotDir == null)
            {
                int face = FaceUnder(cam.ScreenPointToRay(Input.mousePosition));
                if (face != dwellFace) { dwellFace = face; dwellT = 0f; }
                else if (face >= 0) dwellT += Time.deltaTime;
                if (face == coroFace && dwellT >= 0.7f) ScareCoroAway();
                else if (face >= 0 && face != coroFace && dwellT >= 1.2f) Die("EL CORO TE HA ENCONTRADO");
            }
            else { dwellFace = -1; dwellT = 0f; }
            if (coroOpenedAt >= 0f && Time.time - coroOpenedAt > CoroWindow && shotDir == null) Die("EL CORO TE HA ENCONTRADO");
        }

        void ScareCoroAway()
        {
            coroOpenedAt = -1f;
            coroNext = Time.time + Random.Range(30f, 45f);
            Marcha.IrseA(coro, coroHome + CoroBack(coroDoor));   // vuelve por donde ha venido
            if (eyes != null) foreach (var e in eyes) Destroy(e);
            StationFind.PlayOneShot(sfxSrc, curtainClip, 0.7f);
            chantSrc.volume = 0.5f * GameSettings.Music; chantSrc.Play();
            Invoke(nameof(StopChant), 5f);
            Sfx("sfx/door_close", 0.5f);
            Say("(El Coro vuelve hacia el archivo. Canta para sí mismo.)", 4f);
        }

        void StopChant() => chantSrc.Stop();

        // ------------------------------------------------------------------ Final
        Vector3 dieFrom, dieAt;

        void Die(string text)
        {
            if (phase == Phase.Dead || phase == Phase.Won) return;
            phase = Phase.Dead; phaseT = 0f; deathText = text;
            staticSrc.Stop(); boxSrc.Stop(); chantSrc.Stop();
            bool byCoro = text.Contains("CORO"), byKila = text.Contains("KILA");
            dieFrom = cam.transform.position;
            dieAt = byCoro && coro != null ? MaskCenter(1)
                  : byKila && kila != null ? kila.transform.position + Vector3.up * 1.1f
                  : locutor != null ? locutor.transform.position + Vector3.up * 1.55f : cam.transform.position + cam.transform.forward * 2f;
            Marcha.Parar(coro); Marcha.Parar(kila);
            if (byCoro && coro != null) { coro.SetActive(true); ShowCoro(true); }
            if (byKila && kila != null) { kila.transform.position = Eye + StationFind.Flat(cam.transform.forward).normalized * 1.1f - Vector3.up * 1.12f; kila.transform.rotation = Quaternion.LookRotation(StationFind.Flat(Eye - kila.transform.position)); dieAt = kila.transform.position + Vector3.up * 1.1f; }
            Sfx(byCoro ? "sfx/stinger_coro" : byKila ? "sfx/stinger_mascota" : "sfx/stinger_locutor", 1f);
        }

        void UpdateDeathLunge()
        {
            if (phaseT > 0.9f) return;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(phaseT / 0.22f), 3f);
            Vector3 dir = (dieAt - dieFrom).normalized;
            cam.transform.position = Vector3.Lerp(dieFrom, dieAt - dir * 0.42f, k) + Random.insideUnitSphere * 0.03f * (1f - phaseT);
            cam.transform.rotation = Quaternion.LookRotation(dieAt - cam.transform.position) * Quaternion.Euler(Random.Range(-3f, 3f), Random.Range(-3f, 3f), Random.Range(-6f, 6f));
        }

        void Win()
        {
            phase = Phase.Won; phaseT = 0f;
            staticSrc.Stop(); boxSrc.Stop();
            SetOnAir(false);
            StationFind.PlayOneShot(sfxSrc, applause, 0.8f);
        }

        /// <summary>Aplausos sintetizados: palmadas de ruido filtrado a destiempo, que se apagan (nadie del público aplaude).</summary>
        static AudioClip ApplauseClip()
        {
            const int rate = 44100; const float len = 3f;
            var d = new float[(int)(rate * len)];
            var rnd = new System.Random(83);
            for (int c = 0; c < 140; c++)
            {
                int at = (int)(rnd.NextDouble() * (len - 0.2f) * rate);
                float amp = (float)(0.25 + rnd.NextDouble() * 0.5) * (1f - at / (len * rate)) ;
                float lp = 0f;
                for (int i = 0; i < 2200 && at + i < d.Length; i++)
                {
                    lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.35f;
                    d[at + i] += lp * amp * Mathf.Exp(-i / 380f);
                }
            }
            var clip = AudioClip.Create("aplausos", d.Length, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        // ------------------------------------------------------------------ Interfaz
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            Color ink = GuiKit.Hex("#e8e2c8"), dim = GuiKit.Hex("#8f8a76"), red = GuiKit.Hex("#d24030"), green = GuiKit.Hex("#9fe08a");
            float cx = GuiKit.W / 2f;
            if (phase == Phase.Dead || phase == Phase.Won)
            {
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, Mathf.Clamp01(phase == Phase.Dead ? (phaseT - 0.9f) * 3f : phaseT)));
                if (phase == Phase.Dead && phaseT < 0.9f) return;
                if (phase == Phase.Dead) DeathScreen.Draw(deathText, phaseT - 0.9f, "directo");   // 04-12: pantalla de muerte
                else GuiKit.Text("FIN DEL PROGRAMA", cx, GuiKit.H / 2f - 30f, 42, ink, 1, true);
                if (phase == Phase.Won && phaseT > 1f) GuiKit.Text("Locutor: «Gracias por acompañarnos. La emisión debe continuar.»", cx, GuiKit.H / 2f + 30f, 20, dim, 1);
                if (phaseT > 2.5f) GuiKit.Text("[ENTER] " + (phase == Phase.Won ? "continuar" : "reintentar la noche"), cx, GuiKit.Bottom - 48f, 18, dim, 1);
                return;
            }
            if (Time.time < subUntil && !string.IsNullOrEmpty(sub)) GuiKit.Wrapped(sub, cx - 420f, GuiKit.Bottom - 120f, 840f, 20, ink, 1f, 1);
            if (phase == Phase.Walk) { GuiKit.Text("Objetivo: ve al Estudio A", GuiKit.Left + 24f, GuiKit.Top + 24f, 18, dim); return; }
            if (phase != Phase.Static) return;

            GuiKit.Text(ViewNames[view], cx, GuiKit.Top + 22f, 22, ink, 1, true);
            GuiKit.Text("[A/D] o [1-5] vista · [TAB] walkie · [RATÓN] linterna" + (view == ViewDesk ? " · [0-9] teclear · [ENTER] enviar" : view == ViewSeats ? " · mirarla la frena" : view == ViewDoorL || view == ViewDoorR ? " · luz sobre la cabeza de ojos blancos" : ""),
                cx, GuiKit.Top + 52f, 15, dim, 1);
            // Marcador del programa: bloques superados y audiencia (fallos).
            GuiKit.Text("BLOQUE " + Mathf.Min(seg + 1, Segments) + "/" + Segments, GuiKit.Left + 24f, GuiKit.Top + 24f, 18, ink, 0, true);
            string aud = "AUDIENCIA ";
            for (int i = 0; i < MaxStrikes; i++) aud += i < MaxStrikes - strikes ? "●" : "○";
            GuiKit.Text(aud, GuiKit.Left + 24f, GuiKit.Top + 50f, 16, strikes > 0 ? red : green);
            if (live)
            {
                bool blink = GuiKit.Blink(Time.time, 1.5f);
                GuiKit.Text("● EN ANTENA", GuiKit.Right - 24f, GuiKit.Top + 24f, 18, blink ? red : new Color(red.r, red.g, red.b, 0.5f), 2, true);
                float left = Mathf.Max(0f, SegLive - (Time.time - liveSince));
                GuiKit.Fill(new Rect(GuiKit.Right - 224f, GuiKit.Top + 38f, 200f * left / SegLive, 5f), left < 8f ? red : ink);
            }

            if (view == ViewDesk)   // el monitor y el teclado de la mesa
            {
                var r = new Rect(cx - 260f, GuiKit.Top + 110f, 520f, 230f);
                GuiKit.Fill(r, new Color(0.02f, 0.04f, 0.03f, 0.9f));
                GuiKit.Stroke(r, new Color(0.35f, 0.6f, 0.4f), 2f);
                GuiKit.Text("MONITOR DEL ESCENARIO", r.center.x, r.y + 28f, 15, dim, 1, true);
                GuiKit.Text(live ? "EMITIENDO EN  " + freq.ToString("0") + " kHz" : "— PAUSA PUBLICITARIA —", r.center.x, r.y + 70f, 28, live ? green : dim, 1, true);
                string slots = "";
                for (int i = 0; i < 4; i++) slots += (i < typed.Length ? typed[i].ToString() : "_") + (i < 3 ? "  " : "");
                GuiKit.Text(slots, r.center.x, r.y + 140f, 46, ink, 1, true);
                GuiKit.Text(live ? (heard > 0 ? "Oído por el walkie: " + heard + "/4 cifras" : "Sintoniza el walkie en esa frecuencia") : "Espera al siguiente bloque", r.center.x, r.y + 185f, 15, dim, 1);
                GuiKit.Text("[0-9] cifra · [RETROCESO] borrar · [ENTER] enviar", r.center.x, r.y + 212f, 13, dim, 1);
            }
            Rect? wv = walkieView.Draw(cam, dial, live, Signal);
            if (wv != null)
            {
                Rect v = wv.Value; float u = v.width / 100f;
                float bx = v.x - 40f, by = v.yMax + 150f * u;
                if (live)
                {
                    var bar = new Rect(bx, by, v.width + 80f, 6f);
                    GuiKit.Fill(bar, new Color(0f, 0f, 0f, 0.5f));
                    GuiKit.Fill(new Rect(bar.x, bar.y, bar.width * heard / 4f, bar.height), green);
                    GuiKit.Text(Tuned ? "Escuchando el dictado..." : "Busca la frecuencia del monitor", bar.center.x, by + 10f, 14, dim, 1);
                }
                GuiKit.Text("[RUEDA] o [Q/R] dial · [MAYÚS] fino · [TAB] guardar", bx + (v.width + 80f) / 2f, by + 30f, 12, dim, 1);
            }
        }

        // ------------------------------------------------------------------ Prueba automática
        readonly List<string> report = new List<string>();
        void Check(string what, bool ok) { report.Add((ok ? "PASS  " : "FAIL  ") + what); Debug.Log("[DF] DIRECTO " + (ok ? "PASS " : "FAIL ") + what); }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, name + ".png"));
            yield return null;
        }

        IEnumerator SelfTest()
        {
            System.IO.Directory.CreateDirectory(shotDir);
            float limit = Time.time + 20f;
            while (phase != Phase.Static && Time.time < limit) yield return null;
            Check("del patio de butacas a la silla del invitado", phase == Phase.Static);
            Check("el Locutor está en su micro", locutor != null);
            Check("Kila y el Coro preparados", kila != null && coro != null);
            if (phase != Phase.Static) { Finish(); yield break; }

            // Bloque en antena: monitor + teclado; dictado sintonizado; código correcto → siguiente bloque.
            StartSegment();
            SetView(ViewDesk); walkie = true; dial = freq;
            yield return new WaitForSeconds(DigitEvery * 4.6f);
            Check("sintonizado, el walkie dicta las 4 cifras", heard == 4);
            typed = code.Substring(0, 3);
            yield return Shot("d0_mesa");
            int before = seg;
            typed = code; EndSegment(typed == code);
            Check("el código correcto supera el bloque", seg == before + 1 && !live);

            // Vista del Locutor con el cartel encendido.
            StartSegment(); SetView(ViewLocutor);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("d1_locutor");
            int s0 = strikes; EndSegment(false);
            Check("un fallo resta audiencia", strikes == s0 + 1);

            // Kila: sin mirarla avanza; mirándola retrocede.
            nextSeg = Time.time + 999f;
            MoveKila(2); SetView(ViewLocutor);
            kilaNext = Time.time + 0.2f;
            yield return new WaitForSeconds(0.5f);
            Check("Kila avanza si no la miras", kilaRow == 3);
            SetView(ViewSeats);
            kilaNext = Time.time + 999f;
            yield return new WaitForSeconds(KilaPushBack + 0.6f);
            Check("mirarla la hace retroceder", kilaRow == 2);
            MoveKila(5);
            yield return new WaitForSeconds(1f);
            yield return Shot("d2_butacas");

            // Coro por una de las puertas del archivo.
            coroNext = Time.time;
            yield return null; yield return null;
            SetView(CoroView);
            yield return new WaitForSeconds(2.2f);
            Check("el Coro sale por una de las puertas del archivo", coroOpenedAt >= 0f && Mathf.Abs(Mathf.Abs(coro.transform.position.x) - 5.5f) < 0.01f);
            yield return Shot("d3_coro_puerta");
            // De cerca: los ojos blancos sobre la cabeza que mira.
            Vector3 hc = MaskCenter(coroFace), fd = coro.transform.GetChild(0).TransformDirection(CoroEyesData.Front[coroFace]).normalized;
            Vector3 keepPos = cam.transform.position; Quaternion keepRot = cam.transform.rotation;
            float keepLamp = lamp.intensity; lamp.intensity = 0f;
            Vector3 keepEye = Eye; Eye = hc + fd * 0.6f;
            cam.transform.SetPositionAndRotation(Eye, Quaternion.LookRotation(hc - Eye));
            camTarget = cam.transform.rotation;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("d5_coro_ojos_cerca");
            Eye = keepEye; lamp.intensity = keepLamp; cam.transform.SetPositionAndRotation(keepPos, keepRot); SetView(CoroView);
            ScareCoroAway();
            Check("la linterna lo devuelve al archivo", coroOpenedAt < 0f);

            // Ganar: los 6 bloques.
            seg = Segments - 1; StartSegment(); typed = code; EndSegment(true);
            Check("seis bloques: fin del programa", phase == Phase.Won);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("d4_fin");
            Finish();
        }

        void Finish()
        {
            System.IO.File.WriteAllLines(System.IO.Path.Combine(shotDir, "estado.txt"), report);
            Application.Quit();
        }
    }
}
