// Noche 8 · La cinta: el escondite inglés de Kila (31-12-2026, fran: «un miedo distinto por noche»).
// Mikel pone la cinta del directo del 83 en la cabina del Estudio A y baja por el pasillo lateral, junto a las filas, hasta las
// puertas del auditorio, de donde vienen los golpes. Solo ratón: un clic en la marca del suelo (DFOutline) = un paso.
// · Las luces (31-12, fran): mientras no mira, la sala está apagada; al girarse se encienden todas de golpe, y al volverse se apagan (Luces).
// · Kila, al fondo, cuenta de espaldas («un, dos, tres»): mientras cuenta se puede avanzar. Al callarse se gira; hay un margen
//   (Warn + TurnT + Grace, más largo que un paso ya empezado) y después no se puede mover el ratón ni pulsar nada.
// · Si te ve moverte, viene hacia ti andando: tres fallos y te alcanza. Quedarse parado mucho rato también la acerca.
// · Desde la mitad ya no cuenta: solo suena su cajita de música, que se para justo antes de girarse, con ritmo irregular.
// · La cinta es la última emisión de R. y el Locutor (Emision; fran, 31-12): avanza con los pasos en tres tramos, de la broma a los gritos.
//   En las puertas: un golpe, aplausos iguales, «Gracias, R.» y Kila se va. La señal de Kila manda: la emisión baja mientras cuenta y
//   casi calla en el silencio que avisa del giro; un grito solo empieza si cabe antes. Oírla entera deja n8_cara_a.
// · El Coro no sale nunca (31-12, fran). Si se cazó su sombra en la noche 4 (SombraCazada), en la segunda mitad Prieto canta 873 de
//   fondo, desde la oscuridad, y al ganar queda coro_media; se apunta en la libreta (T). Si no, la noche se termina igual, sin número.
//   La hora va con el recorrido, no con el reloj.
// Va sobre la escena del paseo (Flow.IsWalkNight incluye la 8). Prueba: CabinaTest (-dfcabina -dfshot <carpeta>).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class CabinaNight : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfcabina") >= 0 && SceneManager.GetActiveScene().name != Flow.WalkScene)
            {
                SceneManager.LoadScene(Flow.WalkScene);
                return;
            }
            Ensure();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (!ShouldRun() || SceneManager.GetActiveScene().name != Flow.WalkScene || FindAnyObjectByType<CabinaNight>() != null) return;
            new GameObject("CabinaNight").AddComponent<CabinaNight>();
        }

        public static bool ShouldRun()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfcabina") >= 0) return true;
            return Flow.Active && Flow.CurrentNight == 8;
        }

        internal enum Phase { Walk, Enter, Static, Dead, Won }
        internal Phase phase = Phase.Walk;
        float phaseT;
        FirstPersonWalker walker;
        internal Camera cam;
        // Las lámparas del Estudio A se apagan y encienden solo en esta noche y en memoria: ni la escena ni las demás noches cambian.
        const float Encendida = 260f;                    // luz general propia al encenderse; las lámparas del mapa se suman
        const float SilhouetteK = 0.16f;                 // a oscuras, lo que queda del foco de Kila: apenas la silueta
        internal bool luces;                             // ¿está la sala encendida?
        internal float lucesAt;                          // cuándo se encendió por última vez
        readonly System.Collections.Generic.List<Light> lamps = new System.Collections.Generic.List<Light>();
        readonly System.Collections.Generic.List<Renderer> shades = new System.Collections.Generic.List<Renderer>();   // las tulipas de los apliques: el cristal brilla aunque su luz esté apagada
        Light booth, sala; AudioSource switchSrc;
        Light lamp, kilaLight; float kilaLux0;
        Vector3 eye, camFrom;
        Quaternion camFromRot;
        AudioSource sfxSrc, stepSrc, roomSrc, tapeSrc, clapSrc, doorSrc, countSrc, boxSrc, chantSrc;

        // ------------------------------------------------------------------ Recorrido (medido con DFEstudioPlano)
        // El pasillo lateral de la cabina va recto junto a las siete filas (una cada 1,15 m) hasta las puertas del público (x -7, z 22,8).
        const float EyeH = 1.5f, LaneX = -5.6f, StartZ = 30.35f, StepLen = 0.575f;
        const int Aisle = 2, Steps = 12;                 // paradas: 0 la pletina, 1 la puerta de la cabina, 2 el pasillo, y 12 pasos
        const int Half = Aisle + Steps / 2, Last = Aisle + Steps;
        const float StepT = 1.2f, SettleT = 0.35f;
        static readonly Vector3 BoothDoor = new Vector3(-3.95f, EyeH, 32.72f), Corner = new Vector3(-3.75f, EyeH, 30.85f);
        static readonly Vector3 Doors = new Vector3(-7f, 0f, 22.77f), KilaHome = new Vector3(LaneX, 0f, 21.4f);

        internal int stop;                               // parada en la que está Mikel
        internal bool tapeOn, walking;
        Vector3[] path; float pathLen, walkT, walkDur, settle;
        Vector3 pos;
        int lastFoot;
        public float Progress => Mathf.Clamp01((stop - Aisle) / (float)Steps);
        /// <summary>La hora va con el recorrido: 12 AM en la cabina, 5 AM en las puertas.</summary>
        public float Hour => phase == Phase.Won ? 6f : stop < Aisle ? 0f : Progress * 5f;

        Vector3 StopPos(int i) => i <= 0 ? eye : i == 1 ? BoothDoor : new Vector3(LaneX, EyeH, StartZ - (i - Aisle) * StepLen);

        // Lo que se puede clicar: una caja invisible con el contorno de siempre.
        Transform mark; DFOutline.Handle markLine; int markFor = -1;
        internal bool Hot { get; private set; }

        // ------------------------------------------------------------------ Kila
        internal enum Juego { Nada, Cuenta, Gira, Mira, Vuelve, Viene, SeVa }
        internal Juego kilaDo = Juego.Nada;
        internal GameObject kila;
        internal int fails;                              // veces que se ha acercado (0..3)
        internal float kilaT;
        float signalAt, lookFor, idleT, turnFrom, turnTo;
        readonly float[] says = new float[3];
        int said; internal bool musicCount;       // esta cuenta va con la cajita de música
        internal bool lethal;
        const float Warn = 0.75f, TurnT = 0.5f, Grace = 0.5f;   // avisa (el «tres» o la cajita que calla), se encienden las luces al empezar a girarse y mira de verdad 1 s después; un paso ya empezado se deja acabar
        const float Tolerance = 0.018f;                  // temblor permitido, en alturas de pantalla (unos 19 px a 1080)
        const float IdleMax = 16f;                       // segundos de cuenta sin dar un paso hasta que se acerca
        static readonly float[] Near = { 99f, 3.7f, 2f }; // a qué distancia se queda tras cada fallo
        const float Reach = 0.85f, MinGap = 1.2f;       // MinGap: no se empieza un paso que acabe más cerca de ella
        const float KilaLux = 5.5f, KilaLuxNear = 1.8f;   // de lejos se distingue si está de espaldas; de cerca, más en penumbra
        Vector3 mouseRef; bool mouseSet;
        internal bool MusicOnly => stop >= Half;
        internal bool Strict => kilaDo == Juego.Mira;
        internal bool Signalled => kilaDo != Juego.Cuenta || kilaT >= signalAt;
        internal Vector3 KilaPos => kila != null ? Marcha.On(kila).Now : KilaHome;
        internal float KilaDist => StationFind.Flat(KilaPos - pos).magnitude;

        // ------------------------------------------------------------------ La cinta
        // Voces: voice/n8_em_<nn>. at = parte del recorrido desde la que puede sonar; opt = se salta si el jugador ya va por el tramo siguiente; grito = R. a voces.
        static readonly (float at, string text, bool opt, bool grito)[] Emision =
        {
            // Tramo 1: una noche normal
            (0.00f, "Locutor (cinta): «¡Buenas noches, Kilohercio! ¡Cuánta gente! No se me vaya nadie.»", false, false),
            (0.00f, "R. (cinta): «Buenas noches. Son las once y cincuenta y ocho, y esto es La Hora Kilohercio. La hacemos con válvulas, con préstamos y con él.»", false, false),
            (0.08f, "Locutor (cinta): «Conmigo, sobre todo.» (Risas.)", true, false),
            (0.08f, "R. (cinta): «Se nota que no tiene abuela.» (Aplausos sueltos, de personas.)", true, false),
            // Tramo 2: se tuerce
            (0.25f, "Locutor (cinta): «Caballero de la fila cuatro, siéntese. ¿No? Entonces cerremos, que hay corriente.»", false, false),
            (0.33f, "R. (cinta): «Deja que se vaya, hombre. La gente se va.»", true, false),
            (0.33f, "Locutor (cinta): «Esta noche no, R.»", true, false),
            (0.41f, "R. (cinta, lejos del micro): «¿Qué has hecho con las puertas?»", false, false),
            (0.41f, "Locutor (cinta): «No se preocupen. Solo he ampliado al personal.»", false, false),
            // Entre medias canta Prieto, si se cazó su sombra. Tramo 3: la discusión
            (0.58f, "R. (cinta): «Ábrelas. Ahora.»", false, false),
            (0.58f, "Locutor (cinta): «Estamos en el aire, R. Sonría.»", true, false),
            (0.66f, "R. (cinta): «¡Te enseñé a hablar! ¡No te enseñé esto!»", false, true),
            (0.66f, "Locutor (cinta): «Me enseñó una sola cosa. Que no se nos vaya nadie.»", true, false),
            (0.75f, "R. (cinta, gritando): «¡Corta! ¡Que cortes!»", false, true),
            (0.83f, "R. (cinta, gritando): «¡Hay sesenta y cuatro personas ahí dentro! ¡Abre las puertas!»", false, true),
            (0.91f, "Locutor (cinta): «La emisión debe continuar.»", false, false),
        };
        const int Tramo2 = 4, Tramo3 = 9;
        internal readonly List<string> emitido = new List<string>();   // lo que ha sonado, en orden (para la prueba)
        internal AudioSource emSrc; internal bool gritando; float gritoFin, emVol;
        bool caza;
        internal int tapeCue;
        float cueFree, nextBang, nextClap, clapVol, bangVol;
        bool finalOn;
        internal bool sideA, sangMedia;

        // ------------------------------------------------------------------ El 873 de fondo
        /// <summary>LA condición para que Prieto cante: haber cazado su sombra (bandera de la noche 4). Solo se lee aquí.
        /// -dfsombramedia la da por cumplida: el lanzador abre así la noche suelta.</summary>
        internal static bool SombraCazada => Flow.HasFlag("coro_sombra_media") || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfsombramedia") >= 0;
        internal bool singing;            // Prieto está cantando: Mikel se queda escuchando y Kila sigue de espaldas con su cajita
        bool singStarted; float singAt, singEnd;
        AudioClip clapLoose, clapEqual;
        StoryTalk talk;
        string sub;
        float subUntil;
        internal string kilaSub; internal float kilaSubUntil;
        internal string deathText;

        void Start()
        {
            walker = FindAnyObjectByType<FirstPersonWalker>();
            cam = walker != null ? walker.GetComponentInChildren<Camera>() : Camera.main;
            eye = new Vector3(-5.2f, EyeH, 32.35f);
            Transform top = StationFind.Find("booth_console_top");
            if (top == null) Debug.LogWarning("[Cabina] no está la consola de la cabina");
            sfxSrc = StationFind.MakeSource(gameObject, 0f, false);
            stepSrc = StationFind.MakeSource(gameObject, 0f, false);
            Vector3 speakers = new Vector3(0.06f, 3.2f, 24f);
            caza = SombraCazada;
            emSrc = Source("cabina_emision", speakers, false, 7f, 40f, 0.6f);
            roomSrc = Source("cabina_altavoz", speakers, false, 7f, 40f, 0.6f);
            tapeSrc = Source("cabina_cinta", speakers, true, 6f, 40f, 0.6f); tapeSrc.clip = Clip("voice/n8_em_ruido", "loop/static"); tapeSrc.volume = tapeSrc.clip != null && tapeSrc.clip.name == "n8_em_ruido" ? 0.9f : 0.1f;
            clapSrc = Source("cabina_aplausos", speakers, false, 5f, 40f, 0.6f);
            doorSrc = Source("cabina_golpes", Doors + Vector3.up * 1.2f, false, 2.2f, 26f, 1f);
            clapLoose = Resources.Load<AudioClip>("Audio/voice/n8_em_aplausos") ?? Applause(false); clapEqual = Resources.Load<AudioClip>("Audio/voice/n8_em_aplausos_iguales") ?? Applause(true);
            N8Drips.Ensure(gameObject).Eye = eye;   // goteras del estudio (N8_Gotera_*), 04-12-2026
            Say("Mikel: «Desde aquí los contó.»" + (Flow.Active && Flow.HasFlag("n7_doc0_real") ? " «Sesenta y cuatro, ponía en la escaleta que imprimí.»" : Flow.Active && Flow.HasFlag("n7_doc0_falso") ? " «La escaleta decía que todo acabó a la una, sin incidencias. Entonces, ¿por qué está esta cinta aquí?»" : ""), 7f);
            StoryTalk.Voice(sfxSrc, "n8_mikel");
            talk = new StoryTalk(gameObject, "n8_charla", 3f, Say, new[]
            {
                "R. (walkie): «Estás en mi silla. La oigo crujir.»",
                "R. (walkie): «Está vieja, la cinta. Si la fuerzas, se parte. Yo la he partido cuatro veces, siempre en el mismo sitio.»",
            });
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfcabina") >= 0 && walker != null)
            {
                var cc = walker.GetComponent<CharacterController>();
                cc.enabled = false; walker.transform.position = new Vector3(eye.x, 0.05f, eye.z); cc.enabled = true;
            }
            if (!CabinaVideo.Boot()) CabinaTest.Boot();
        }

        static AudioClip Clip(string id, string other) { AudioClip c = Resources.Load<AudioClip>("Audio/" + id); return c != null ? c : Night.Clip(other); }

        AudioSource Source(string n, Vector3 at, bool loop, float min, float max, float blend)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); g.transform.position = at;
            var s = StationFind.MakeSource(g, 0f, loop);
            s.spatialBlend = blend; s.minDistance = min; s.maxDistance = max;
            return s;
        }

        void OnDestroy() { DFBrightness.ExtraEV = 0f; DFBrightness.Blackout = 0f; if (kila != null) Destroy(kila); }
        void Say(string s, float secs) { sub = s; subUntil = Time.time + secs; }
        void Sfx(string id, float v = 1f) { if (AmbienceController.IsKeyClick(id)) return; StationFind.PlayOneShot(sfxSrc, Night.Clip(id), v); }

        void Update()
        {
            if (PauseMenu.Paused) { mouseSet = false; return; }
            phaseT += Time.deltaTime;
            switch (phase)
            {
                case Phase.Walk:
                    if (walker != null && Vector3.Distance(StationFind.Flat(walker.transform.position), StationFind.Flat(eye)) < 2f) BeginEnter();
                    break;
                case Phase.Enter:
                    float k = Mathf.SmoothStep(0f, 1f, phaseT / 1.5f);
                    cam.transform.position = Vector3.Lerp(camFrom, eye, k);
                    cam.transform.rotation = Quaternion.Slerp(camFromRot, Quaternion.LookRotation(LookAt() - eye), k);
                    if (phaseT > 1.6f) { phase = Phase.Static; phaseT = 0f; }
                    break;
                case Phase.Static: UpdateStatic(); break;
                case Phase.Dead:
                case Phase.Won:
                    if (phaseT > 2.5f && Input.GetMouseButtonDown(0) && !CodeNotebook.IsOpen)
                    {
                        if (phase == Phase.Won) { if (Flow.Active) Flow.NightWon(); else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
                        else if (Flow.Active) Flow.RetryNight(); else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    }
                    break;
            }
        }

        void BeginEnter()
        {
            phase = Phase.Enter; phaseT = 0f; pos = eye;
            GetComponent<N8Drips>()?.HideNear(eye);
            walker.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            cam.transform.SetParent(null, true);
            cam.useOcclusionCulling = false;
            foreach (var fl in cam.GetComponentsInChildren<Light>(true)) fl.enabled = false;
            camFrom = cam.transform.position; camFromRot = cam.transform.rotation;
            lamp = Spot("cabina_linterna", 3f, 46f, 14f, 18f, new Color(1f, 0.92f, 0.78f));
            lamp.intensity *= 2f;
            // Las válvulas del magnetófono: un brillo ámbar sobre la pletina para orientarse.
            var vg = new GameObject("cabina_valvulas");
            vg.transform.position = new Vector3(-5.57f, 1.23f, 31.62f);
            Light vl = DFLight.Add(vg, LightType.Point, 0.8f);
            vl.color = new Color(1f, 0.6f, 0.3f); vl.range = 2.5f; vl.shadows = LightShadows.None;
            sala = DFLight.Add(new GameObject("cabina_sala"), LightType.Point, 1f);
            sala.transform.SetParent(transform, false); sala.transform.position = new Vector3(0.6f, 3.9f, 26.6f);   // alta, sobre las butacas
            sala.color = new Color(1f, 0.86f, 0.68f); sala.range = 13f; sala.shadows = LightShadows.None; sala.intensity *= Encendida;
            FindLamps(); Luces(false, true);
            DFBrightness.ExtraEV = -0.4f;

            // Kila ya está allí, de cara a la puerta del fondo. No juega hasta que Mikel sale al pasillo.
            if (DirectoNight.MascotaPrefab != null)
            {
                kila = ArchivoNight.Spawn(DirectoNight.MascotaPrefab, KilaHome, Quaternion.Euler(0f, 180f, 0f));
                Marcha.On(kila);
                countSrc = Source("cabina_kila_voz", KilaHome + Vector3.up, false, 4f, 30f, 0.8f);
                boxSrc = Source("cabina_kila_cajita", KilaHome + Vector3.up, true, 3f, 30f, 0.85f);
                boxSrc.clip = Night.Clip("loop/musicbox"); boxSrc.volume = 0.8f;
                // luz fría sobre ella: desde el primer paso tiene que distinguirse si está de espaldas o de cara
                kilaLight = Spot("cabina_luz_kila", KilaLux, 50f, 20f, 7f, new Color(0.62f, 0.72f, 0.95f));
                kilaLight.shadows = LightShadows.None; kilaLux0 = kilaLight.intensity;
            }
            else Debug.LogError("[Cabina] falta el modelo de Kila");
        }

        /// <summary>Las lámparas del Estudio A que ya están en el mapa (sala, escenario, apliques).</summary>
        void FindLamps()
        {
            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Vector3 p = l.transform.position;
                if (l == sala || l.type == LightType.Directional || l.transform.IsChildOf(cam.transform) || p.x < -7.1f || p.x > 7.1f || p.z < 20.3f || p.z > 33.4f) continue;
                if (l.name == "booth_lamp") booth = l; else if (!l.name.StartsWith("cabina_")) lamps.Add(l);
            }
            foreach (Renderer s in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (s.name.StartsWith("st2_sconce") && s.name.Contains("shade")) shades.Add(s);
            switchSrc = Source("cabina_interruptor", new Vector3(0f, 3.5f, 25f), false, 8f, 40f, 0.5f);
        }

        /// <summary>Todas a la vez, con un solo chasquido.</summary>
        void Luces(bool on, bool silent = false)
        {
            if (on == luces && !silent) return;
            luces = on; if (on) lucesAt = Time.time;
            foreach (Light l in lamps) if (l != null) l.enabled = on;
            sala.enabled = on;
            if (booth != null) booth.enabled = on || stop < Aisle;     // dentro de la cabina, su lámpara sigue puesta
            // La luz de los apliques está horneada en el mapa: a oscuras se anula, como en el apagón de la oficina
            bool dark = !on && stop >= Aisle;
            DFBrightness.Blackout = dark ? 1f : 0f;
            var off = dark ? new MaterialPropertyBlock() : null; off?.SetColor("_EmissiveColor", Color.black);
            foreach (Renderer s in shades) if (s != null) s.SetPropertyBlock(off);
            if (!silent) StationFind.PlayOneShot(switchSrc, Night.Clip(on ? "sfx/light_on" : "sfx/toggle_1"), on ? 1f : 0.6f);
        }

        static Light Spot(string n, float i, float ang, float inner, float range, Color c)
        {
            var l = DFLight.Add(new GameObject(n), LightType.Spot, i);
            l.spotAngle = ang; l.innerSpotAngle = inner; l.range = range; l.color = c;
            return l;
        }

        // ------------------------------------------------------------------ Cada fotograma
        /// <summary>Hacia dónde mira Mikel según la parada.</summary>
        Vector3 LookAt()
        {
            if (stop == 0) return tapeOn ? BoothDoor + new Vector3(0.6f, -0.5f, 0f) : new Vector3(-5.35f, 0.95f, 31.2f);
            if (stop == 1 && !walking) return new Vector3(-4.1f, 0.75f, 29.6f);
            if (finalOn) return new Vector3(-7f, 1.1f, 22.6f);
            Vector3 ahead = new Vector3(LaneX, 0.55f, Mathf.Min(pos.z, StartZ) - 3.4f);
            return Vector3.Lerp(ahead, KilaPos + Vector3.up * 0.8f, 0.5f);
        }

        void UpdateStatic()
        {
            float dt = Time.deltaTime;
            Move(dt);
            Vector3 bob = walking ? Vector3.up * (0.022f * Mathf.Sin(walkT / walkDur * pathLen / 0.575f * Mathf.PI)) : Vector3.zero;
            cam.transform.position = pos + bob;
            // la vista acompaña un poco al ratón; mirar no cuenta como moverse más que el propio ratón
            Vector2 m = new Vector2(Mathf.Clamp01(Input.mousePosition.x / Screen.width) - 0.5f, Mathf.Clamp01(Input.mousePosition.y / Screen.height) - 0.5f);
            Quaternion want = Quaternion.LookRotation(LookAt() - pos) * Quaternion.Euler(-m.y * 6f, m.x * 12f, 0f);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, want, dt * 4f);
            Vector3 from = cam.transform.position - cam.transform.right * 0.15f - Vector3.up * 0.1f;
            Vector3 at = LampHit(cam.ScreenPointToRay(Input.mousePosition), 40f);
            lamp.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            var drips = GetComponent<N8Drips>(); if (drips != null) drips.Eye = pos;

            if (stop == 0 && !tapeOn) talk.Tick(dt, false);
            UpdateTape(dt);
            UpdateMark();
            UpdateKila(dt);
            if (stop >= Last && !walking && !finalOn && kilaDo != Juego.Viene && phase == Phase.Static) StartCoroutine(Final());
        }

        /// <summary>Punto al que apunta la linterna: el primer choque que no sea un cristal (el de la cabina no la para).</summary>
        internal static Vector3 LampHit(Ray ray, float max)
        {
            var hits = Physics.RaycastAll(ray, max);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                string n = h.transform.name.ToLowerInvariant();
                if (n.Contains("glass") || n.Contains("cristal")) continue;
                return h.point;
            }
            return ray.GetPoint(max * 0.5f);
        }

        // ------------------------------------------------------------------ Andar
        void Go()
        {
            int to = stop + 1;
            path = to == Aisle ? new[] { pos, Corner, StopPos(to) } : new[] { pos, StopPos(to) };
            pathLen = 0f; for (int i = 1; i < path.Length; i++) pathLen += Vector3.Distance(path[i - 1], path[i]);
            walkDur = to > Aisle ? StepT : pathLen / 1.05f;
            walkT = 0f; walking = true; lastFoot = 0; idleT = 0f;
            if (to > Aisle) KilaAhead(StopPos(to).z);
        }

        void Move(float dt)
        {
            if (!walking) { settle = Mathf.Max(0f, settle - dt); return; }
            walkT = Mathf.Min(walkDur, walkT + dt);
            float d = Mathf.SmoothStep(0f, 1f, walkT / walkDur) * pathLen;
            int foot = 1 + Mathf.FloorToInt(d / 0.575f);
            if (foot != lastFoot && d < pathLen - 0.05f) { lastFoot = foot; StationFind.PlayOneShot(stepSrc, Night.Clip("sfx/pasos/carpet_" + Random.Range(0, 9)), 0.45f); }
            for (int i = 1; i < path.Length; i++)
            {
                float l = Vector3.Distance(path[i - 1], path[i]);
                if (d <= l || i == path.Length - 1) { pos = Vector3.Lerp(path[i - 1], path[i], d / Mathf.Max(0.01f, l)); break; }
                d -= l;
            }
            if (walkT < walkDur) return;
            walking = false; settle = SettleT; stop++; pos = StopPos(stop);
            if (stop == Aisle) { Luces(false, true); StartCount(); }   // fuera ya de la cabina, su lámpara también se apaga
        }

        /// <summary>A un paso de las puertas y sin haber oído el 873: Mikel espera a que cante (y esa espera no cuenta como quedarse parado).</summary>
        bool EsperaCanto => caza && !singStarted && stop >= Last - 1;

        /// <summary>Si ahora se puede dar un paso (o poner la cinta).</summary>
        internal bool CanAct => phase == Phase.Static && !walking && settle <= 0f && stop < Last && !CodeNotebook.IsOpen
                                && !singing && !EsperaCanto && (stop < Aisle || (kilaDo == Juego.Cuenta && kilaT < signalAt + Warn && StopPos(stop + 1).z - KilaPos.z > MinGap));

        void PlaceMark()
        {
            int key = stop == 0 && !tapeOn ? 0 : stop + 1;
            if (key == markFor) return;
            markFor = key;
            if (mark != null) Destroy(mark.gameObject);
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().enabled = false;
            g.name = "cabina_marca_" + key;
            mark = g.transform;
            if (key == 0) { mark.position = new Vector3(-5.4f, 0.97f, 31.62f); mark.localScale = new Vector3(0.95f, 0.08f, 0.5f); }             // la pletina, en la consola
            else if (key == 1) { mark.position = new Vector3(-4.39f, 1.08f, 32.74f); mark.localScale = new Vector3(0.03f, 2.1f, 0.9f); }          // la puerta de la cabina
            else if (key == Aisle) { mark.position = new Vector3(-3.8f, 0.03f, 30.75f); mark.localScale = new Vector3(0.95f, 0.02f, 0.55f); }
            else { mark.localScale = new Vector3(1.4f, 0.08f, 0.6f); FloorMark(); }        // el paso siguiente, donde se ve sin bajar la vista
            if (key == Last) { mark.position = Doors + new Vector3(0.08f, 1.38f, 0f); mark.localScale = new Vector3(0.03f, 2.7f, 1.8f); }         // las puertas
            markLine = DFOutline.Add(new[] { g.GetComponent<Renderer>() });
        }

        /// <summary>La marca del paso, en el suelo por delante: donde se ve sin bajar la vista y sin meterse debajo de Kila.</summary>
        void FloorMark() => mark.position = new Vector3(LaneX, 0.05f, pos.z - Mathf.Clamp(KilaDist - 0.8f, 1.35f, 2.3f));

        /// <summary>Lo clicable en pantalla (píxeles, origen abajo), con un margen cómodo.</summary>
        internal Rect MarkRect()
        {
            if (mark == null) return default;
            Vector2 lo = Vector2.one * 1e6f, hi = -lo; bool any = false;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = cam.WorldToScreenPoint(mark.TransformPoint(new Vector3((i & 1) - 0.5f, ((i >> 1) & 1) - 0.5f, ((i >> 2) & 1) - 0.5f)));
                if (p.z < 0.05f) continue;
                any = true; lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p);
            }
            if (!any) return default;
            float pad = Screen.height * 0.035f;
            return Rect.MinMaxRect(Mathf.Max(0f, lo.x - pad), Mathf.Max(0f, lo.y - pad), Mathf.Min(Screen.width, hi.x + pad), Mathf.Min(Screen.height, hi.y + pad));
        }

        void UpdateMark()
        {
            if (stop >= Last) { if (mark != null) { Destroy(mark.gameObject); mark = null; } Hot = false; return; }
            if (!walking) { PlaceMark(); if (markFor > Aisle && markFor < Last) FloorMark(); }
            bool can = CanAct;
            Hot = can && MarkRect().Contains(Input.mousePosition);
            markLine?.Set(can, Hot);
            if (!Hot || !Input.GetMouseButtonDown(0)) return;
            if (!tapeOn) PlayTape(); else Go();
        }

        // ------------------------------------------------------------------ Cinta, aplausos y golpes
        void PlayTape()
        {
            tapeOn = true;
            if (!talk.Done) talk.Stop();
            Sfx("sfx/toggle_0", 0.7f);
            tapeSrc.Play();
            cueFree = Time.time + 0.8f;
        }

        void UpdateTape(float dt)
        {
            if (!tapeOn) return;
            // La emisión baja mientras Kila cuenta, casi calla en el silencio que avisa y vuelve a subir con las luces.
            bool silencio = SignalQuiet;
            if (gritando && Time.time >= gritoFin) gritando = false;
            float want = finalOn ? 1f : singing ? 0.12f : silencio ? 0.12f : kilaDo == Juego.Cuenta ? (gritando ? 0.85f : musicCount ? 0.5f : 0.22f) : 0.9f;   // mientras cuenta en voz alta, voz sobre voz: muy baja
            emVol = Mathf.MoveTowards(emVol, want, dt * (want < emVol ? 9f : 3f));
            emSrc.volume = emVol;
            if (!finalOn && !silencio && !singing) NextCue(false);
            if (clapUntil > 0f && Time.time >= clapUntil) { clapUntil = 0f; clapVol = 0f; }
            // Los de las puertas empiezan cuando el Locutor las cierra: flojos, y más fuertes cuanto más cerca. Nunca en el silencio de Kila.
            if (!finalOn) bangVol = tapeCue >= Tramo3 && !silencio && !singing ? Mathf.Lerp(0.15f, 0.7f, Progress) : 0f;
            if (bangVol > 0f && Time.time >= nextBang)
            {
                nextBang = Time.time + Random.Range(0.35f, 1.5f) * Mathf.Lerp(1.6f, 0.8f, Progress);
                StationFind.PlayOneShot(doorSrc, Night.Clip("sfx/bang_" + Random.Range(0, 3)), bangVol);
            }
            if (clapVol > 0f && Time.time >= nextClap)
            {
                AudioClip c = finalOn ? clapEqual : clapLoose;
                nextClap = Time.time + c.length;
                StationFind.PlayOneShot(clapSrc, c, clapVol);
            }
        }

        float clapUntil;
        /// <summary>El silencio que avisa: desde un poco antes de callar la cuenta (o la cajita) hasta que se ha girado.</summary>
        internal bool SignalQuiet => kilaDo == Juego.Gira || kilaDo == Juego.Cuenta && kilaT >= signalAt - 0.25f;

        /// <summary>La frase siguiente de la emisión, si toca. final = ya en las puertas: se encadena lo que falte.</summary>
        void NextCue(bool final)
        {
            if (Time.time < cueFree) return;
            // quien va deprisa se salta los adornos del tramo que ya ha dejado atrás
            while (tapeCue < Emision.Length && Emision[tapeCue].opt && (final || Progress >= (tapeCue < Tramo2 ? Emision[Tramo2].at : tapeCue < Tramo3 ? Emision[Tramo3].at : 0.96f))) tapeCue++;
            if (tapeCue >= Emision.Length) return;
            var e = Emision[tapeCue];
            if (!final && Progress < e.at) return;
            if (caza && !sangMedia && tapeCue >= Tramo3 && !final) return;      // primero, el 873
            string id = "n8_em_" + tapeCue.ToString("00");
            AudioClip c = Resources.Load<AudioClip>("Audio/voice/" + id);
            float len = c != null ? c.length : 3f;
            if (e.grito && !final)
            {
                if (kilaDo != Juego.Cuenta || !musicCount) return;               // un grito no tapa nunca el aviso: la cajita sigue sonando hasta que acaba
                signalAt = Mathf.Max(signalAt, kilaT + len + Random.Range(0.7f, 1.4f));
            }
            if (e.grito) { gritando = true; gritoFin = Time.time + len; }
            float secs = StoryTalk.Seconds(e.text, StoryTalk.Voice(emSrc, id));
            Say(e.text, secs); emitido.Add(id);
            cueFree = Time.time + Mathf.Max(len, 0.5f) + (tapeCue >= Tramo3 ? 0.2f : 0.55f);
            if (tapeCue == 2) { AudioClip risas = Resources.Load<AudioClip>("Audio/voice/n8_em_risas"); if (risas != null) { StartCoroutine(Luego(len, risas)); cueFree += risas.length * 0.7f; } }
            if (tapeCue == 3) { clapVol = 0.35f; nextClap = Time.time + len * 0.8f; clapUntil = Time.time + len + 2.5f; }
            tapeCue++;
        }

        IEnumerator Luego(float t, AudioClip c) { yield return new WaitForSeconds(t); StationFind.PlayOneShot(emSrc, c, 0.7f); }

        /// <summary>Aplausos sueltos de gente, o todos iguales a compás (la grabación que los tapa).</summary>
        static AudioClip Applause(bool equal)
        {
            const int rate = 44100; int n = rate * 3;
            var d = new float[n]; var rnd = new System.Random(equal ? 1983 : 83);
            void Clap(int at, float amp, float body)
            {
                float lp = 0f;
                for (int i = 0; i < 2600; i++) { lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * body; d[(at + i) % n] += lp * amp * Mathf.Exp(-i / 420f); }
            }
            if (equal) { for (int b = 0; b < 8; b++) for (int k = 0; k < 9; k++) Clap(b * n / 8 + (int)(rnd.NextDouble() * 500), 0.22f, 0.3f); }
            else for (int c = 0; c < 110; c++) Clap((int)(rnd.NextDouble() * n), (float)(0.2 + rnd.NextDouble() * 0.4), 0.35f);
            var clip = AudioClip.Create(equal ? "n8_aplausos_iguales" : "n8_aplausos", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        // ------------------------------------------------------------------ Kila
        float YawTo(Vector3 p) { Vector3 d = StationFind.Flat(p - KilaPos); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        float Away => 180f;   // de espaldas: de cara a la puerta del fondo

        void StartCount()
        {
            kilaDo = Juego.Cuenta; kilaT = 0f; said = 0; musicCount = MusicOnly;
            float quiet = Mathf.Clamp01(idleT / IdleMax);
            if (!musicCount)
            {
                float gap = Random.Range(0.75f, 1.05f);
                for (int i = 0; i < 3; i++) says[i] = 0.3f + i * gap;
                signalAt = says[2];
            }
            else
            {
                signalAt = Random.Range(1.5f, 4.6f) * Mathf.Lerp(1f, 0.7f, quiet);
                if (boxSrc != null) boxSrc.Play();
                if (caza && !singStarted && tapeCue >= Tramo3) PlanSong();
            }
            KilaAhead(pos.z);
        }

        /// <summary>Si se quedó cerca y Mikel avanza (hasta z), se aparta andando por delante, sin mirarlo: nunca se atraviesan.</summary>
        void KilaAhead(float z)
        {
            float want = Mathf.Min(Near[Mathf.Min(fails, 2)], z - KilaHome.z), now = z - KilaPos.z;
            if (kila != null && fails > 0 && now < want - 0.25f) KilaWalk(0.6f, new Vector3(LaneX, 0f, z - want));
        }

        // Cómo se mueve Kila: SOLO aquí (KilaWalk, KilaMoving, Face y BeginTurn). Para ponerle otra animación basta con cambiar estos cuatro.
        void KilaWalk(float speedK, params Vector3[] points) => Marcha.Andar(kila, points, speedK);

        /// <summary>La frase cabe entera dentro de una cuenta: la cajita sigue sonando y se para como siempre, un rato después de que él calle.</summary>
        void PlanSong()
        {
            singStarted = singing = true;
            AudioClip c = Night.Clip("voice/coro_873");
            singAt = Mathf.Max(1.2f, cueFree - Time.time + 0.4f);
            singEnd = singAt + (c != null ? c.length : 6f) + 0.3f;
            signalAt = singEnd + Random.Range(1.8f, 3.4f);
            chantSrc = Source("cabina_canto", new Vector3(1.2f, 1.6f, 20.6f), true, 6f, 40f, 0.75f);   // detrás de los taburetes, donde no llega la linterna
            chantSrc.clip = Night.Clip("loop/coro_gregoriano"); chantSrc.volume = 0f; chantSrc.Play();
            var far = Source("cabina_prieto", new Vector3(1.2f, 1.6f, 20.6f), false, 7f, 40f, 0.75f);
            StartCoroutine(Song(far));
        }

        IEnumerator Song(AudioSource far)
        {
            while (kilaT < singAt) { chantSrc.volume = 0.12f * GameSettings.Music * kilaT / singAt; yield return null; }
            StoryTalk.Voice(far, "coro_873");
            Say("Prieto (voz media): «El mío va flojo de tensión. Ocho… siete… tres. Ya está. Ya no me pesa.»", 14f);   // se queda escrito mientras lo apunta
            cueFree = Time.time + 9f;                                       // la cinta no le pisa la frase
            while (kilaT < singEnd) yield return null;
            sangMedia = true; singing = false;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { chantSrc.volume = Mathf.MoveTowards(chantSrc.volume, 0f, Time.deltaTime * 0.12f); yield return null; }
            chantSrc.Stop();
        }

        bool KilaMoving => kila != null && Marcha.On(kila).Moving;

        void Face(float k)
        {
            if (kila != null && !KilaMoving) kila.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(turnFrom, turnTo, Mathf.SmoothStep(0f, 1f, k)), 0f);
        }

        void BeginTurn(Juego next, float yaw)
        {
            kilaDo = next; kilaT = 0f;
            Marcha.Clavar(kila, next == Juego.Gira);   // mientras mira a Mikel, ni respira; al volverse se suelta
            turnFrom = kila != null ? kila.transform.eulerAngles.y : 0f;
            turnTo = turnFrom + Mathf.DeltaAngle(turnFrom, yaw);
            if (Mathf.Abs(turnTo - turnFrom) > 30f && countSrc != null) StationFind.PlayOneShot(countSrc, Night.Clip("sfx/knock_" + Random.Range(0, 2)), 0.35f);
        }

        void UpdateKila(float dt)
        {
            if (kila == null) return;
            Vector3 k = KilaPos;
            countSrc.transform.position = boxSrc.transform.position = k + Vector3.up * 0.8f;
            kilaLight.intensity = kilaLux0 * (luces ? 1f : kilaDo == Juego.SeVa ? 0.6f : SilhouetteK) * Mathf.Lerp(KilaLuxNear / KilaLux, 1f, Mathf.InverseLerp(1.5f, 6f, KilaDist));
            kilaLight.transform.SetPositionAndRotation(k + new Vector3(0.7f, 2.9f, 1.5f), Quaternion.LookRotation(new Vector3(-0.7f, -2.3f, -1.5f)));
            bool ve = kilaDo == Juego.Gira || kilaDo == Juego.Mira || kilaDo == Juego.Viene;   // de cara a Mikel, o viniendo a por él
            if (ve != luces) Luces(ve);
            if (kilaDo == Juego.Nada || kilaDo == Juego.SeVa) return;
            // Con la libreta abierta no corre la cuenta (ni lo escrito en pantalla): hay tiempo de apuntar.
            if (CodeNotebook.IsOpen && kilaDo == Juego.Cuenta && !singing) { subUntil += dt; cueFree += dt; return; }
            kilaT += dt;
            switch (kilaDo)
            {
                case Juego.Cuenta:
                    if (!walking && !singing && !EsperaCanto) idleT += dt;
                    if (!musicCount && said < 3 && kilaT >= says[said])
                    {
                        string w = said == 0 ? "un" : said == 1 ? "dos" : "tres";
                        StationFind.PlayOneShot(countSrc, Night.Clip("voice/n8_kila_" + w), Mathf.Clamp01(GameSettings.Voices));
                        kilaSub = "Kila: «" + (said == 0 ? "Un…" : said == 1 ? "Dos…" : "Tres.") + "»"; kilaSubUntil = Time.time + 0.75f;   // línea propia: la emisión no la tapa
                        said++;
                    }
                    if (kilaT >= signalAt && boxSrc.isPlaying) boxSrc.Stop();   // la cajita se para: se va a girar
                    if (kilaT >= signalAt + Warn && !KilaMoving)
                    {
                        if (stop >= Last) { kilaDo = Juego.Nada; break; }
                        if (walking && stop == Last - 1) break;          // llegando ya a las puertas: no se gira para nada
                        if (idleT >= IdleMax) { Approach(); break; }
                        BeginTurn(Juego.Gira, YawTo(pos));
                    }
                    break;
                case Juego.Gira:
                    Face(kilaT / TurnT);
                    if (kilaT >= TurnT + Grace && !walking) { kilaDo = Juego.Mira; kilaT = 0f; lookFor = MusicOnly ? Random.Range(0.9f, 2.5f) : Random.Range(1.1f, 1.9f); mouseRef = Input.mousePosition; mouseSet = true; }
                    break;
                case Juego.Mira:
                    if (Moved(dt)) { Approach(); break; }
                    if (kilaT >= lookFor) BeginTurn(Juego.Vuelve, Away);
                    break;
                case Juego.Vuelve:
                    Face(kilaT / TurnT);
                    if (kilaT >= TurnT) StartCount();
                    break;
                case Juego.Viene:
                    if (KilaMoving) { kilaT = 0f; break; }
                    if (lethal) { Die("KILA TE HA ALCANZADO"); break; }
                    if (kilaT >= 0.8f) BeginTurn(Juego.Vuelve, Away);
                    break;
            }
        }

        /// <summary>¿Se ha movido el ratón más que un temblor, o hay un botón pulsado?</summary>
        bool Moved(float dt)
        {
            if (!Application.isFocused && !Input.Virtual) { mouseSet = false; return false; }
            Vector3 m = Input.mousePosition;
            if (!mouseSet) { mouseSet = true; mouseRef = m; }
            if (walking || Input.GetMouseButton(0) || Input.GetMouseButton(1)) return true;
            if ((m - mouseRef).magnitude / Screen.height > Tolerance) return true;
            mouseRef = Vector3.MoveTowards(mouseRef, m, Screen.height * 0.01f * dt);   // la deriva lenta de una mano apoyada no cuenta
            return false;
        }

        /// <summary>Te ha visto (o te has parado demasiado): viene andando hacia ti. A la tercera, te alcanza.</summary>
        void Approach()
        {
            fails++; idleT = 0f; kilaDo = Juego.Viene; kilaT = 0f;
            if (boxSrc.isPlaying) boxSrc.Stop();
            lethal = fails >= 3;
            float now = pos.z - KilaPos.z;
            float d = lethal ? Reach : Mathf.Max(Reach + 0.35f, Mathf.Min(Near[fails], now - 0.7f));
            Sfx("sfx/stinger_mascota", lethal ? 0.55f : 0.35f);
            if (d < now - 0.05f) KilaWalk(lethal ? 0.95f : 0.65f, new Vector3(LaneX, 0f, pos.z - d));
        }

        // ------------------------------------------------------------------ Las puertas: cara B y Kila se va
        /// <summary>Solo para el vídeo de referencia (CabinaVideo): Mikel ya en las puertas y con la discusión terminada.</summary>
        internal void SaltarAlFinal() { stop = Last; pos = StopPos(stop); walking = false; tapeCue = Emision.Length; cueFree = 0f; Luces(false, true); }
        internal bool TapePlaying => tapeSrc.isPlaying;

        IEnumerator Final()   // el Coro no aparece: nadie sale de ninguna puerta
        {
            finalOn = true; kilaDo = Juego.Nada;
            if (boxSrc != null) boxSrc.Stop();
            bangVol = 0f; clapVol = 0f;
            while (tapeCue < Emision.Length || Time.time < cueFree) { NextCue(true); yield return null; }   // si llegó deprisa, la discusión termina de oírse aquí
            // El golpe. Y ya no se oye a R.
            yield return new WaitForSeconds(0.25f);
            AudioClip golpe = Clip("voice/n8_em_golpe", "sfx/bang_0");
            StationFind.PlayOneShot(emSrc, golpe, 1f); emitido.Add("n8_em_golpe");
            Say("(Un golpe seco, junto al micrófono.)", 1.9f);
            yield return new WaitForSeconds(golpe.length + 1.1f);
            clapVol = 0.6f; nextClap = 0f; bangVol = 0.8f; emitido.Add("aplausos");
            Say("(Aplausos iguales, uno detrás de otro. Debajo, golpes. Muchos golpes.)", 3f);
            yield return new WaitForSeconds(3.4f);
            string mk = "Mikel: «Eso no son aplausos.»";
            float ms = StoryTalk.Seconds(mk, StoryTalk.Voice(sfxSrc, "n8_cinta_5")); emitido.Add("n8_cinta_5");
            Say(mk, ms); yield return new WaitForSeconds(ms + 0.4f);
            sideA = true;
            bangVol = 0f; clapVol = 0.3f;
            Say("(Los golpes se paran. Los aplausos siguen.)", 2.6f);
            KilaLeaves();
            yield return new WaitForSeconds(2.8f);
            string loc = "Locutor (cinta): «Gracias, R. Desde ahora el programa es mío. No se ha marchado nadie.»";
            float s = StoryTalk.Seconds(loc, StoryTalk.Voice(emSrc, "n8_em_16")); emitido.Add("n8_em_16");
            Say(loc, s);
            yield return new WaitForSeconds(s + 0.4f);
            clapVol = 0f; tapeSrc.Stop();
            Say("(Queda una respiración. Una sola. Cerca del micrófono.)", 6f);
            StationFind.PlayOneShot(roomSrc, Night.Clip("voice/n8_respiracion"), 0.8f); emitido.Add("n8_respiracion");
            yield return new WaitForSeconds(6.6f);
            float left = 1.5f;
            while (left > 0f || CodeNotebook.IsOpen) { if (!CodeNotebook.IsOpen) left -= Time.deltaTime; yield return null; }
            Win();
        }

        void KilaLeaves()
        {
            if (kila == null) return;
            kilaDo = Juego.SeVa;
            // sale por las puertas y se pierde detrás del tabique del vestíbulo
            KilaWalk(0.75f, new Vector3(-6.2f, 0f, 22.55f), new Vector3(-7.75f, 0f, 22.9f), new Vector3(-8.1f, 0f, 24.7f));
            StartCoroutine(HideKila());
        }

        IEnumerator HideKila()
        {
            while (KilaMoving) yield return null;
            kila.SetActive(false); kilaLight.enabled = false;
        }

        void Die(string text)
        {
            if (phase != Phase.Static) return;
            phase = Phase.Dead; phaseT = 0f; deathText = text;
            StopAudio();
            Sfx("sfx/stinger_mascota", 1f);
        }

        void StopAudio() { foreach (var s in new[] { emSrc, chantSrc, tapeSrc, clapSrc, roomSrc, doorSrc, boxSrc, countSrc }) if (s != null) s.Stop(); }

        void Win()
        {
            phase = Phase.Won; phaseT = 0f;
            StopAudio();
            Sfx("sfx/chime", 0.8f);
            if (Flow.Active && !AutoShot.Active)
            {
                if (sideA) Flow.SetFlag("n8_cara_a");
                if (sangMedia) Flow.SetFlag("coro_media");
            }
        }

        // ------------------------------------------------------------------ Pantalla
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            Color ink = GuiKit.Hex("#e8e2c8"), dim = GuiKit.Hex("#8f8a76");
            float cx = GuiKit.W / 2f;
            if (phase == Phase.Dead || phase == Phase.Won)
            {
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, Mathf.Clamp01(phaseT)));
                if (phase == Phase.Dead) DeathScreen.Draw(deathText, phaseT, "noche8");   // 04-12: pantalla de muerte
                else GuiKit.Text("6 AM", cx, GuiKit.H / 2f - 30f, 42, ink, 1, true);
                if (phaseT > 2.5f) GuiKit.Text("Haz clic para " + (phase == Phase.Won ? "continuar" : "reintentar la noche"), cx, GuiKit.Bottom - 48f, 18, dim, 1);
                return;
            }
            if (phase == Phase.Walk) Objetivo.Pintar("Ve a la cabina del Estudio A");
            if (Time.time < subUntil && !string.IsNullOrEmpty(sub)) GuiKit.Wrapped(sub, cx - 420f, GuiKit.Bottom - 96f, 840f, 20, ink, 1f, 1);
            if (phase == Phase.Static && Time.time < kilaSubUntil && !string.IsNullOrEmpty(kilaSub)) GuiKit.Text(kilaSub, cx, GuiKit.Bottom - 236f, 24, ink, 1);
            if (phase != Phase.Static) return;
            int h = Mathf.FloorToInt(Hour + 0.001f);
            GuiKit.Text((h == 0 ? 12 : h) + " AM", GuiKit.Right - 36f, GuiKit.Top + 64f, 44, GuiKit.Hex("#e9e6d6"), 2, true);
        }
    }
}
