// Noche 3: el archivo, sin llamada. Va sobre la escena del paseo (la monta DeadFrequencyBuild.SetupScene).
// Fases: paseo libre hasta el archivo → cinemática (Mikel deja la caja) → modo estático con 4 vistas fijas.
// Coro: tras la cortina; al abrirse hay que iluminar (clic) la cara de ojos blancos. Locutor: aparece en una puerta y
// transmite en una frecuencia aleatoria; se le echa sintonizándola con el walkie (rueda del ratón).
// Desde el 01-12-2026 el modo estático se juega solo con el ratón: flechas y pestañas en pantalla para las vistas,
// botón WALKIE, botones ◀ ▶ (mantener pulsado) y rueda para el dial, y clic en la lista del escritorio.
// Objetivo: escuchar todas las grabaciones y abrir todos los portafolios.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class ArchivoNight : MonoBehaviour
    {
        public GameObject coroModel, locutorModel;
        public static GameObject CoroPrefab, LocutorPrefab;

        enum Phase { Walk, Cinematic, Static, Dead, Won }
        Phase phase = Phase.Walk;
        float phaseT;

        // Coordenadas de Unity = (−Bx, Bz, −By) del plano de Blender (archivo centrado en (0, −17), 7 × 7 m).
        static readonly Vector3 RoomMin = new Vector3(-3.4f, -1f, 13.6f), RoomMax = new Vector3(3.4f, 4f, 20.4f);
        static readonly Vector3 DoorFront = new Vector3(-2.4f, 0f, 21.1f), DoorSide = new Vector3(4.1f, 0f, 14.2f);
        Vector3 Eye = new Vector3(0.9f, 1.45f, 17.3f);   // se recoloca delante de la mesa de documentos
        static readonly string[] ViewNames = { "ESCRITORIO", "EL CORO", "PUERTA DEL FRENTE", "PUERTA LATERAL" };

        FirstPersonWalker walker;
        Camera cam;
        Light lamp;
        int view;
        Quaternion camTarget;
        Vector3[] viewTargets;
        GameObject box;
        Vector3 boxRest;

        // Contenido de la caja de Mikel. Tipo: 0 portafolio · 1 plano · 2 cinta de R · 3 cinta de música.
        // Las cintas se marcan al escucharlas enteras; los papeles, tras leerlos un rato (≈ 1 s por cada 25 letras).
        // Audio opcional: Resources/Audio/cintas/<id> (las de música las pasará el autor; sin clip suena la caja de música).
        class Doc { public int kind; public string id, title, text; public float secs; public string[] lines; public float[] at; }
        static Doc P(string id, string t, string x) => new Doc { kind = 0, id = id, title = t, text = x, secs = Mathf.Clamp(x.Length / 25f, 4f, 20f) };
        static Doc Pl(string id, string t, string x) => new Doc { kind = 1, id = id, title = t, text = x, secs = Mathf.Clamp(x.Length / 25f, 4f, 20f) };
        static Doc R(string id, string t, params string[] l)
        {
            // Cada frase dura lo que su voz (Resources/Audio/cintas/<id>_<i>) o, si no la tiene, lo que se tarda en leerla.
            var at = new float[l.Length]; float s = 0f;
            for (int i = 0; i < l.Length; i++) { at[i] = s; s += StoryTalk.Seconds(l[i], ClipLength("cintas/" + id + "_" + i)); }
            return new Doc { kind = 2, id = id, title = t, lines = l, at = at, secs = s };
        }
        static float ClipLength(string path) { var c = Night.Clip(path); return c != null ? c.length : 0f; }
        static Doc Mu(string id, string t, string x) => new Doc { kind = 3, id = id, title = t, text = x, secs = 30f };
        static readonly string[] KindName = { "PORTAFOLIO", "PLANO", "CINTA", "CINTA · MÚSICA" };
        static Doc[] Docs = new Doc[0];   // se llena en Start (carga clips: no puede ser al iniciar la clase)
        static Doc[] BuildDocs() => new[]
        {
            P("nota_r", "Nota sin firma", "Hola, Mikel. No te asustes, es muy fácil.\n\nDe las tres cabezas, solo una tiene los ojos blancos: alúmbrala sin moverte y se dormirá.\n\n" +
                "El Locutor hablará por el walkie: busca su voz, aguántala y se irá.\n\n¿Ves? Yo sí te lo explico."),
            P("personal", "Parte de personal, 1982-1983", "T. Alonso (locución) y J. Prieto (técnico de sonido), despedidos en mayo de 1982. H. Cubero (realización), «baja sin justificar» en enero de 1983. " +
                "Ningún finiquito firmado. Alguien ha escrito a lápiz junto a cada nombre: «voz grave», «voz media», «voz aguda». Debajo, con otra letra: «Ya están completos»."),
            // Irene desapareció en 1981 y R recibió su llamada («estoy bien, no me busques»): en 1983 todavía cree que vive.
            P("anillo", "Recibo de Joyería Cuesta, León", "Joyería Cuesta · calle Ancha, 12 · León. 2 de septiembre de 1983.\n\n" +
                "1 anillo de oro de 18 quilates con una piedra pequeña. Grabado interior: «Para siempre». Pagado al contado.\n\n" +
                "Cliente: R. (el apellido está tachado). Al dorso, a lápiz: «Para I. Después del directo, iré a buscarla. Cuando todo salga bien»."),
            P("audiencia", "Espectrograma de audiencia del 1030", "Registro en papel continuo de la señal recibida por los oyentes de la comarca, octubre-noviembre de 1983. " +
                "La curva sube cada noche a medianoche, a la hora de «La Hora Kilohercio».\n\n" +
                "El 13 de noviembre la aguja se dispara fuera de la escala y rompe el papel. Después del cierre, la emisora ya no emite, pero el registro sigue: " +
                "una línea fina y constante, como de una sala llena en silencio. Alguien ha escrito encima: «¿Quién sigue escuchando?»"),
            // Llegó una semana después de que desapareciera Irene (septiembre de 1981). El remite era falso y el mecanismo, de R.
            P("kila", "Ficha de la mascota «Kila»", "Llegada: 3 de octubre de 1981, en una caja de madera. Sin remite.\n\n" +
                "Almacenaje: archivo, estantería C, dentro de su caja y con la etiqueta «FRÁGIL. NO ABRIR».\n\n" +
                "Lleva dentro una cajita de música pequeña, de las de colgar. No es pieza nuestra. A los críos les encanta. Se queda en el programa infantil. Firmado: R."),
            // La entrada al sótano está bajo el escenario del Estudio A (final «El sótano»); el panel del estudio la abre.
            Pl("planta", "Plano: planta baja", "Vestíbulo, estudio A con 74 butacas, sala de control, archivo, generador, aseos y sala de la antena. " +
                "Bajo el escenario del estudio A, alguien ha dibujado a bolígrafo un rectángulo sin nombre y una flecha hacia abajo."),
            Pl("electrico", "Plano: instalación eléctrica", "Tres líneas desde el cuadro: puertas, luces, radio. Hay una cuarta, sin rotular, que sale del panel del estudio A " +
                "y baja por debajo del escenario. Al lado, tres números repasados tantas veces que han roto el papel."),
            Pl("locutor", "Plano: P.R.E.0.V · hoja 2 (taller)", "Presentador Robotizado de Elevado pensamiento 0 Volátil, «el Locutor». Receptor de válvulas en el pecho: «oye lo mismo que emite».\n\n" +
                "Al margen, con la letra de R.: «Aprende de lo que oye. Cuidado con lo que se dice delante»."),
            Pl("coro", "Plano: «el Coro» · hoja 2", "Tres cabezas sobre un mismo cuerpo. Solo una mira cada vez; las otras dos duermen.\n\n" +
                "La letra es apretada, no la de R. A lápiz, abajo: «Que sigan diciendo lo que firmaron»."),
            R("r_1983", "Inauguración, 1980", "R: «Buenas noches, León. Mil treinta de onda media. Hemos levantado esto con válvulas y con préstamos.»",
                "R: «Y ahora, saluden a nuestro Locutor. Le he enseñado una sola cosa: que no se nos vaya nadie.»", "(Aplausos. Se repiten iguales.)"),
            R("r_ensayo", "Ensayo, 1981", "Locutor: «Se ha marchado un señor de la fila cuatro.»", "R: «Iría al baño.»", "Locutor: «No ha vuelto.»",
                "R: «La gente se va, hombre. No pasa nada.»", "Locutor: «Sí pasa.»"),
            R("r_reunion", "Reunión, 22 de septiembre de 1981", "R: «Va a venir la Guardia Civil. Vamos a decir los cuatro lo mismo: que el viernes ella no vino.»",
                "Alonso: «Pero si vino. Cantó.»", "R: «Alonso.»", "Prieto: «¿Y si le ha pasado algo?»", "R: «Llamó a su casa. Está bien.»", "Cubero: «Pues entonces, ¿por qué mentimos?»", "(Nadie contesta.)"),
            R("r_descartes", "Descartes, 18 de septiembre de 1981", "(Una voz de mujer, a trozos.) «Mamá…»", "(Clic.) «…estoy bien…»", "(Clic.) «…no… no me… busq…»",
                "(Clic.) «…no me busquéis.»", "(La cinta vuelve al principio y lo intenta otra vez.)"),
            R("r_mikel", "Para Mikel", "(Una voz parecida a la de R.) «Hola, Mikel. Cuánto has crecido.»", "«Otros te dirán que no busques. Yo te ayudo a buscar.»",
                "«El walkie es un regalo. Así te oigo mejor.»"),
            Mu("m_sintonia", "Sintonía de «La Hora Kilohercio»", "(Sintonía del programa: metales y un coro alegre. La cinta está estirada y las voces suenan demasiado graves.)"),
            Mu("m_maqueta", "Maqueta sin título, cara B", "(Una balada con sintetizador. A mitad de la canción, tres voces se suman a la melodía sin que nadie las haya grabado.)"),
            Mu("m_kila", "Canción infantil (Kila)", "(La canción de despedida del programa infantil. Canta una chica joven. Antes de la última nota se le escapa la risa.)"),
        };
        readonly HashSet<int> done = new HashSet<int>();
        int open = -1;      // índice en Docs; -1 nada abierto
        float openFor;
        int deskSel;
        AudioSource tapeSrc, lineSrc;   // el soplido de la cinta y la voz grabada
        readonly List<GameObject> props = new List<GameObject>();

        // Coro
        GameObject coro;
        Transform[] curtains;
        Vector3[] curtainBase;
        float curtainK = 1.22f, coroNext, coroOpenedAt = -1f;
        int coroFace;
        GameObject[] eyes;
        Transform[] heads;
        Light coroLight;
        Vector3 coroHome;
        float eyeDrop, eyeTilt;
        static readonly string[] CoroLines =
        {
            "(La cortina se corre. Tres voces, muy bajito: «¿Nos miras?»)",
            "(La cortina se corre. «¿Se me oye bien? Dime que se me oye bien.»)",
            "(La cortina se corre. Alguien tararea la sintonía, una nota más grave cada vez.)",
            "(La cortina se corre. «Hace frío. El fuelle pierde.»)",
            "(La cortina se corre. Una respiración, luego tres, a destiempo.)",
            "(La cortina se corre. «Silencio los dos. Hay alguien en sala.»)",
        };

        /// <summary>Se encienden y apagan sus renderers (desactivar el objeto recién instanciado lo dejaba sin dibujar).</summary>
        void ShowCoro(bool on)
        {
            foreach (var rr in coro.GetComponentsInChildren<Renderer>(true)) rr.enabled = on;
            if (coroLight != null) coroLight.enabled = on;
        }

        // Postura actual y la siguiente: giro del cuerpo, inclinación y orientación de cada cabeza (en grados).
        float bodyYaw, bodyLean, bodyYawT, bodyLeanT, nextPose;
        readonly float[] headYaw = new float[3], headPitch = new float[3], headYawT = new float[3], headPitchT = new float[3];
        Quaternion[] headBase;   // rotación de cada cabeza relativa al cuerpo, tal como viene el modelo
        Quaternion coroBaseRot;

        /// <summary>Elige una postura nueva: el cuerpo se gira y se inclina, la cabeza que "mira" (ojos blancos) se vuelve
        /// hacia la mesa y las otras dos se descuelgan o miran a otro lado.</summary>
        void PoseCoro()
        {
            bodyYawT = Random.Range(-35f, 35f);
            bodyLeanT = Random.Range(-10f, 10f);
            for (int h = 0; h < 3; h++)
            {
                bool watcher = h == coroFace;
                headYawT[h] = watcher ? 0f : Random.Range(-70f, 70f);
                headPitchT[h] = watcher ? Random.Range(-8f, 8f) : Random.Range(20f, 45f);   // las dormidas, cabizbajas
            }
            Vector3 side = Vector3.Cross(Vector3.up, StationFind.Flat(Eye - coroHome).normalized);
            coro.transform.position = coroHome + side * Random.Range(-0.25f, 0.25f);
            nextPose = Time.time + Random.Range(2.2f, 3.5f);
        }

        /// <summary>Lleva el cuerpo y las cabezas hacia la postura elegida (despacio, a tirones de muñeco) y, mientras la
        /// cortina está abierta, cambia de postura cada pocos segundos.</summary>
        void AnimateCoro()
        {
            if (coro == null) return;
            if (Time.time >= nextPose) PoseCoro();
            float k = Time.deltaTime * 2.2f;
            bodyYaw = Mathf.Lerp(bodyYaw, bodyYawT, k);
            bodyLean = Mathf.Lerp(bodyLean, bodyLeanT, k);
            Quaternion body = coroBaseRot * Quaternion.Euler(bodyLean, bodyYaw, 0f);
            coro.transform.rotation = body;
            if (heads == null || headBase == null) return;
            for (int h = 0; h < 3; h++)
            {
                if (heads[h] == null) continue;
                headYaw[h] = Mathf.Lerp(headYaw[h], headYawT[h], k * (Random.value < 0.1f ? 3f : 1f));
                headPitch[h] = Mathf.Lerp(headPitch[h], headPitchT[h], k);
                Quaternion baseWorld = body * headBase[h];
                Quaternion turn = Quaternion.identity;
                if (h == coroFace)   // la que mira busca la mesa estés donde estés
                {
                    Vector3 to = (Eye - HeadCenter(h)).normalized;
                    Vector3 fwd = baseWorld * faceLocal[h];
                    turn = Quaternion.FromToRotation(StationFind.Flat(fwd).normalized, StationFind.Flat(to).normalized);
                }
                heads[h].rotation = turn * Quaternion.AngleAxis(headYaw[h], Vector3.up) * Quaternion.AngleAxis(headPitch[h], body * Vector3.right) * baseWorld;
            }
            // Los ojos blancos, en la cara de la cabeza que mira (centro real de su malla, hacia la mesa).
            if (eyes != null && heads[coroFace] != null && eyes[0] != null)
            {
                PlaceEyes();
            }
        }
        const float CoroWindow = 10f;

        // Locutor
        GameObject locutor;
        float nextLocLine;
        static readonly string[] LocArrive =
        {
            "Locutor (walkie): «¡Buenas noches, querido público del archivo!»",
            "Locutor (walkie): «No se oye nada ahí dentro. ¿Me dejas pasar a saludar?»",
            "Locutor (walkie): «Tres, dos, uno... ¡estamos en el aire!»",
            "Locutor (walkie): «Un programa sin oyentes no es un programa.»",
        };
        static readonly string[] LocWait =
        {
            "Locutor (walkie): «¿Sigues ahí? El silencio es lo peor que le puede pasar a una emisora.»",
            "Locutor (walkie): «Antes la gente se quedaba hasta el final.»",
            "Locutor (walkie): «Aplausos, por favor.» (Aplausos que nadie da.)",
            "Locutor (walkie): «Sintonízame. Solo quiero que alguien me escuche.»",
            "Locutor (walkie): «Me acuerdo de todas las voces del público. De todas.»",
            "Locutor (walkie): «Hay una silla libre. Eso no puede ser.»",
        };
        static readonly string[] LocLeave =
        {
            "(Un chasquido de acople.) Locutor: «...Volveremos después de la publicidad.» Los pasos se alejan.",
            "(El walkie le devuelve su propia voz.) Locutor: «Qué mala acústica...» Se marcha.",
            "(Acople.) Locutor: «Gracias, gracias. No hace falta que aplaudáis.» Se va.",
        };

        /// <summary>Poses del Locutor en la puerta: plantado en el umbral, asomado desde el marco, inclinado o pegado al hueco.</summary>
        void PoseLocutor(Vector3 door)
        {
            Vector3 toEye = StationFind.Flat(Eye - door).normalized, side = Vector3.Cross(Vector3.up, toEye);
            int pose = Random.Range(0, 4);
            Vector3 pos = door + (pose == 1 ? side * (Random.value < 0.5f ? -0.45f : 0.45f) : Vector3.zero) + toEye * (pose == 3 ? 0.35f : 0f);
            Quaternion rot = Quaternion.LookRotation(toEye);
            if (pose == 1) rot *= Quaternion.Euler(0f, 0f, Random.Range(-12f, 12f));          // asomado y ladeado
            if (pose == 2) rot *= Quaternion.Euler(Random.Range(6f, 12f), Random.Range(-20f, 20f), 0f);   // inclinado hacia delante
            locutor = Spawn(locutorModel, pos, rot);
            Marcha.Llegar(locutor, Eye);   // 29-12: viene andando hasta la puerta
        }
        int locDoor = -1;
        float locNext, locSince, locFreq, locLock;
        const float LocWindow = 22f;
        // Sintonía más fácil en la noche 3 (08-12-2026): margen ±35 kHz (la radio de oficina usa ±10), basta 1,5 s
        // mirándole, el progreso se pierde despacio si te sales un momento, y un pitido del walkie que se acelera
        // al acercarte (se oye desde 600 kHz) y suena continuo dentro del margen.
        internal const float LocLockRange = 35f, LocLockTime = 1.5f, LocHearRange = 600f;
        internal static bool LocInLock(float dist) => dist <= LocLockRange;
        /// <summary>Señal 0..1 según la distancia a la frecuencia del Locutor (llega a 1 dentro del margen).</summary>
        internal static float LocSignal(float dist) => Mathf.Clamp01(1f - Mathf.Max(0f, dist - LocLockRange) / LocHearRange);
        /// <summary>Segundos entre pitidos: 1,1 s lejos, 0,12 s casi encima; 0 = tono continuo (dentro del margen).</summary>
        internal static float LocBeepGap(float dist) => LocInLock(dist) ? 0f : Mathf.Lerp(0.12f, 1.1f, Mathf.Clamp01((dist - LocLockRange) / LocHearRange));
        AudioSource beepSrc;
        float nextBeep;
        static AudioClip beepClip;
        static AudioClip BeepClip()
        {
            if (beepClip != null) return beepClip;
            const int rate = 44100, n = 2646;   // 60 ms de tono de 1,2 kHz con caída suave
            var d = new float[n];
            for (int k = 0; k < n; k++) d[k] = Mathf.Sin(2f * Mathf.PI * 1200f * k / rate) * Mathf.Exp(-k / (float)rate * 30f) * Mathf.Min(1f, k / 60f);
            beepClip = AudioClip.Create("walkie_pip", n, 1, rate, false);
            beepClip.SetData(d, 0);
            return beepClip;
        }
        bool walkie;
        float dial = 1030f;
        AudioSource staticSrc, voiceSrc, sfxSrc;

        string sub;
        float subUntil;
        string deathText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootFromArgs()
        {
            // -dfpaseo: la estación para andar libre, sin noche (ShouldRun sigue en false).
            var a = System.Environment.GetCommandLineArgs();
            if ((System.Array.IndexOf(a, "-dfarchivo") >= 0 || System.Array.IndexOf(a, "-dfpaseo") >= 0) && SceneManager.GetActiveScene().name != Flow.WalkScene)
                SceneManager.LoadScene(Flow.WalkScene);
        }

        /// <summary>Como AnimatronicPresenter: el modelo va de hijo de un soporte para conservar la rotación y escala del FBX.</summary>
        internal static GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            var holder = new GameObject(prefab.name + "_soporte");
            holder.transform.SetPositionAndRotation(pos, rot);
            var m = Instantiate(prefab, holder.transform, false);
            foreach (var col in m.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            // La oclusión horneada cuenta con la cortina cerrada: sin esto el Coro tras ella no se dibuja nunca.
            foreach (var rr in m.GetComponentsInChildren<Renderer>(true)) rr.allowOcclusionWhenDynamic = false;
            return holder;
        }

        public static bool ShouldRun()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfarchivo") >= 0) return true;
            return Flow.Active && Flow.CurrentNight == 3;
        }

        void OnDestroy() => DFBrightness.ExtraEV = 0f;

        void Start()
        {
            // Los modelos del Coro y del Locutor (asignados en la escena) también los usan las otras noches 3D (ControlNight).
            if (coroModel != null) CoroPrefab = coroModel;
            if (locutorModel != null) LocutorPrefab = locutorModel;
            if (!ShouldRun()) { Destroy(this); return; }
            Docs = BuildDocs();
            walker = FindAnyObjectByType<FirstPersonWalker>();
            cam = walker != null ? walker.GetComponentInChildren<Camera>() : Camera.main;
            staticSrc = StationFind.MakeSource(gameObject, 0f, true);
            staticSrc.clip = Night.Clip("loop/static");
            voiceSrc = StationFind.MakeSource(gameObject, 0f, true);
            voiceSrc.clip = Night.Clip("loop/coro_gregoriano");
            sfxSrc = StationFind.MakeSource(gameObject, 0f, false);
            beepSrc = StationFind.MakeSource(gameObject, 0f, true);
            beepSrc.clip = BeepClip();
            tapeSrc = StationFind.MakeSource(gameObject, 0f, true);
            lineSrc = StationFind.MakeSource(gameObject, 0f, false);
            curtainClip = CurtainClip();
            Say("Mikel: «Una voz grabada. Eso no se puede escribir. Si está en algún sitio, está aquí.»", 6f);
            StoryTalk.Voice(sfxSrc, "n3_mikel_0");
            // La noche empieza en la entrada de la emisora (vestíbulo) y se camina hasta el archivo.
            Transform entrada = StationFind.Find("Spawn_vestibulo_s") ?? StationFind.Find("Spawn_vestibulo");
            if (entrada != null && walker != null)
            {
                var cc0 = walker.GetComponent<CharacterController>();
                cc0.enabled = false;
                walker.transform.position = entrada.position + Vector3.up * 0.05f;
                walker.transform.rotation = Quaternion.LookRotation(StationFind.Flat(new Vector3(0f, 0f, 17f) - entrada.position));
                cc0.enabled = true;
            }
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-dfshot");
            if (i >= 0 && i + 1 < args.Length) { shotDir = args[i + 1]; Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog; }
            if (System.Array.IndexOf(args, "-dfarchivo") >= 0 && walker != null)
            {
                var cc = walker.GetComponent<CharacterController>();
                cc.enabled = false; walker.transform.position = new Vector3(0f, 0.05f, 17f); cc.enabled = true;
            }
        }

        // Pruebas (-dfarchivo -dfshot <dir>): captura las 4 vistas (el Coro con la cortina abierta) y sale.
        string shotDir;
        int shotN;
        float shotAt;
        bool shotClean;   // capturas de prueba sin interfaz

        void UpdateShots()
        {
            if (shotDir == null || phase != Phase.Static || Time.time < shotAt) return;
            if (shotN == 0) { coroNext = locNext = Time.time; OpenDoc(9); walkie = true; foreach (var fl in FlickerLight.All) fl.DebugBurst(); }
            if (coroOpenedAt >= 0f) coroOpenedAt = Time.time;   // que no maten durante las capturas
            if (locDoor >= 0) locSince = Time.time;
            // Por vista: colocar, captura sin interfaz (para revisar texturas: archivo_limpio_N) y captura normal (archivo_N).
            int v = shotN / 3, step = shotN % 3;
            if (step == 0) { SetView(v); shotClean = true; shotAt = Time.time + 2.5f; }
            else if (step == 1) { DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "archivo_limpio_" + v + ".png")); shotAt = Time.time + 0.3f; }
            else if (step == 2 && shotClean) { shotClean = false; shotAt = Time.time + 0.2f; return; }
            else { DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "archivo_" + v + ".png")); shotAt = Time.time + 0.3f; }
            shotN++;
            if (shotN < 12) return;
            MouseChecks();
            shotDir = null;
            Invoke(nameof(Quit), 1f);
        }

        // Comprobaciones de los mandos con ratón (pedido el 01-12-2026): se escriben en <dfshot>/estado.txt como las demás pruebas.
        readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
        int pass, fail;
        static readonly List<string> logErrors = new List<string>();

        void Check(string name, bool ok)
        {
            if (ok) pass++; else fail++;
            report.AppendLine((ok ? "PASS  " : "FAIL  ") + name);
        }

        void MouseChecks()
        {
            int v0 = view;
            ClickAt(ArrowRect(1).center); Check("flecha ▶ cambia a la vista siguiente", view == (v0 + 1) % 4);
            ClickAt(ArrowRect(-1).center); Check("flecha ◀ vuelve a la vista anterior", view == v0);
            ClickAt(TabRect(3).center); Check("pestaña PUERTA LATERAL", view == 3);
            ClickAt(TabRect(0).center); Check("pestaña ESCRITORIO", view == 0);
            ClickAt(DocRow(0).center); Check("clic en la lista del escritorio abre el documento", open == 0);
            ClickAt(DocRow(0).center); Check("otro clic lo cierra", open == -1);
            ClickAt(DocRow(1).center); Check("clic en otro documento lo abre", open == 1);
            Check("botones ◀ ▶ del dial bajo el walkie", walkie && dialRectsValid && dialUpBtn.width > 0f && dialDownBtn.width > 0f);
            bool w = walkie;
            ClickAt(WalkieBtn.center); Check("botón WALKIE lo guarda", walkie == !w);
            ClickAt(WalkieBtn.center); Check("botón WALKIE lo vuelve a sacar", walkie == w);
            // Sintonía más fácil del Locutor (08-12-2026).
            Check("sintonía: ±30 kHz ya cuenta (antes ±10)", LocInLock(30f) && !LocInLock(40f));
            Check("sintonía: señal llena dentro del margen y media a ~335 kHz", LocSignal(20f) >= 1f && Mathf.Abs(LocSignal(335f) - 0.5f) < 0.02f && LocSignal(700f) <= 0f);
            Check("pitido más rápido al acercarse y continuo dentro", LocBeepGap(500f) > LocBeepGap(100f) && LocBeepGap(100f) > 0f && LocBeepGap(10f) == 0f);
            Check("pitido del walkie preparado", beepSrc != null && beepSrc.clip != null && beepSrc.clip.length > 0.03f);
            // Bombilla del archivo que parpadea a veces (02-12-2026).
            FlickerLight bulb = FlickerLight.All.Count > 0 ? FlickerLight.All[0] : null;
            Check("bombilla del archivo con parpadeo", bulb != null && bulb.lamp != null && bulb.BaseIntensity > 0f);
            Check("la bombilla varía su intensidad (ráfagas: " + (bulb != null ? bulb.Bursts : 0) + ")",
                  bulb != null && bulb.Bursts > 0 && bulb.MinSeen < bulb.BaseIntensity * 0.5f && bulb.MaxSeen > bulb.BaseIntensity * 0.9f);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("modo=archivo (noche 3)");
            sb.AppendLine($"pruebas: {pass} PASS, {fail} FAIL");
            sb.Append(report);
            sb.AppendLine($"errores/excepciones en el log: {logErrors.Count}");
            foreach (var e in logErrors) sb.AppendLine(e);
            try { System.IO.File.WriteAllText(System.IO.Path.Combine(shotDir, "estado.txt"), sb.ToString()); }
            catch (System.Exception e) { Debug.LogWarning("[DF] estado.txt: " + e.Message); }
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                logErrors.Add(type + ": " + msg + "\n" + stack);
        }

        void Quit() => Application.Quit();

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
                    if (p.x > RoomMin.x && p.x < RoomMax.x && p.z > RoomMin.z && p.z < RoomMax.z) BeginCinematic();
                    break;
                case Phase.Cinematic: UpdateCinematic(); break;
                case Phase.Static: UpdateStatic(); UpdateShots(); break;
                case Phase.Dead:
                    UpdateDeathLunge();
                    goto case Phase.Won;
                case Phase.Won:
                    if (phaseT > 2.5f && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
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
            // 04-12 (fran): fuera la linterna fija del paseo; solo queda la que se mueve con el ratón (archivo_lamp).
            foreach (var fl in cam.GetComponentsInChildren<Light>(true)) fl.enabled = false;
            cam.useOcclusionCulling = false;   // la oclusión horneada (cortina cerrada) ocultaba al Coro aunque estuviera a la vista
            camFrom = cam.transform.position; camFromRot = cam.transform.rotation;
            // Puesto del jugador: la mesa de documentos (planos, lámpara, taza), de cara al telón del Coro.
            Transform desk = StationFind.Find("ar_docdesk_top");
            Vector3 deskPos = desk != null ? desk.GetComponent<Renderer>().bounds.center : new Vector3(-1.9f, 0.74f, 17.5f);
            Transform anchor = StationFind.Find("Anchor_archivo_coro");
            Vector3 coroPos = anchor != null ? anchor.position : new Vector3(-2.75f, 0f, 19.75f);
            Eye = deskPos + StationFind.Flat(deskPos - coroPos).normalized * 0.95f;
            Eye.y = deskPos.y + 0.75f;
            viewTargets = new[] { deskPos, coroPos + Vector3.up * 1.4f, DoorFront + Vector3.up * 1.5f, DoorSide + Vector3.up * 1.5f };
            // La caja de Mikel (cartón) en la mesa de escucha.
            box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "caja_mikel";
            box.transform.localScale = new Vector3(0.34f, 0.2f, 0.26f);
            box.transform.position = deskPos + new Vector3(0.1f, 0.6f, 0f);
            Transform carton = StationFind.Find("ar_plans_tube");
            if (carton != null) box.GetComponent<Renderer>().sharedMaterial = carton.GetComponent<Renderer>().sharedMaterial;
            boxRest = deskPos + StationFind.Flat(Eye - deskPos).normalized * -0.05f + Vector3.Cross(Vector3.up, StationFind.Flat(deskPos - Eye).normalized) * 0.38f + Vector3.up * 0.11f;
            box.SetActive(false);
            SpawnProps(deskPos);
            foreach (var g in props) g.SetActive(false);
            if (coroModel != null && anchor != null)
            {
                // El ancla está pensada para la CCTV: desde la mesa puede quedar tras un tabique. Si algo tapa la línea
                // de visión, el Coro se pone justo delante del obstáculo, en el hueco de la cortina.
                coroHome = anchor.position;
                Vector3 aim = anchor.position + Vector3.up * 1.3f, dir = (aim - Eye).normalized;
                foreach (var hit in Physics.RaycastAll(Eye, dir, Vector3.Distance(Eye, aim)))
                {
                    if (hit.transform.name.ToLowerInvariant().Contains("curtain")) continue;   // la cortina no cuenta: se abre
                    Vector3 p = hit.point - dir * 0.5f;
                    if (Vector3.Distance(Eye, p) < Vector3.Distance(Eye, coroHome)) coroHome = new Vector3(p.x, anchor.position.y, p.z);
                }
                Debug.Log("[Archivo] ancla " + anchor.position + " -> Coro en " + coroHome);
                coro = Spawn(coroModel, coroHome, Quaternion.LookRotation(StationFind.Flat(Eye - coroHome)));
                heads = new Transform[3];
                for (int h = 0; h < 3; h++) heads[h] = StationFind.FindDeep(coro.transform, "head" + h);
                coroBaseRot = coro.transform.rotation;
                coroSprings = CoroSpringBones.Setup(coro.transform.GetChild(0).gameObject);
                headEnd = new Transform[3];
                faceLocal = new Vector3[3];
                for (int h = 0; h < 3; h++)
                {
                    if (heads[h] == null) continue;
                    headEnd[h] = StationFind.FindDeep(heads[h], heads[h].name + "_end");
                    faceLocal[h] = Quaternion.Inverse(heads[h].rotation) * coro.transform.forward;   // el modelo mira al frente del soporte
                }
                headBase = new Quaternion[3];
                for (int h = 0; h < 3; h++) headBase[h] = heads[h] != null ? Quaternion.Inverse(coroBaseRot) * heads[h].rotation : Quaternion.identity;
                var cl = new GameObject("coro_luz");
                cl.transform.SetParent(coro.transform, false);
                cl.transform.localPosition = new Vector3(0f, 2.0f, 0.6f);
                coroLight = DFLight.Add(cl, LightType.Point, 0.35f);   // apenas un resplandor: la sala sigue a oscuras y la linterna lo revela
                coroLight.range = 1.6f;
                coroLight.color = new Color(1f, 0.6f, 0.45f);
                ShowCoro(false);
            }
            Transform l = StationFind.Find("Curtain_archivo_left"), r = StationFind.Find("Curtain_archivo_right");
            curtains = new[] { l, r };
            curtainBase = new[] { l != null ? l.localScale : Vector3.one, r != null ? r.localScale : Vector3.one };
            ApplyCurtain();   // la noche empieza con la cortina cerrada
            var lg = new GameObject("archivo_lamp");
            lamp = DFLight.Add(lg, LightType.Spot, 3f);
            // 04-12 (fran: «la linterna casi no ilumina»): haz más ancho, más largo y más fuerte.
            lamp.spotAngle = 26f; lamp.innerSpotAngle = 12f; lamp.range = 11f; lamp.enabled = false;
            lamp.intensity *= 3.2f;
            lamp.color = new Color(1f, 0.92f, 0.78f);
            // 04-12 (fran: «todo demasiado oscuro»): de −2,3 EV a −1,1 EV en total, y una única luz en la sala (la bombilla del
            // centro) más fuerte que parpadea de forma periódica, como si se fuera a fundir.
            DFBrightness.ExtraEV = -1.1f - DFBrightness.NightEV;
            if (FlickerLight.All.Count > 0) FlickerLight.All[0].MakeDying(3.2f, 8f);
            Say("Mikel: «Lleva mi nombre. Y aquí nadie sabe cómo me llamo.»", 5f);
            StoryTalk.Voice(sfxSrc, "n3_mikel_1");
        }

        void UpdateCinematic()
        {
            float k = Mathf.SmoothStep(0f, 1f, phaseT / 3f);
            cam.transform.position = Vector3.Lerp(camFrom, Eye, k);
            cam.transform.rotation = Quaternion.Slerp(camFromRot, Quaternion.LookRotation(viewTargets[0] - Eye), k);
            if (phaseT > 2.2f && !box.activeSelf) { box.SetActive(true); Sfx("sfx/bang_0", 0.4f); }
            if (phaseT > 3.4f && props.Count > 0 && !props[0].activeSelf) { foreach (var g in props) g.SetActive(true); Sfx("sfx/click_3", 0.5f); }
            if (phaseT > 2.2f) box.transform.position = Vector3.MoveTowards(box.transform.position, boxRest, Time.deltaTime * 2f);
            if (phaseT > 4.5f) Say("(En la tapa: «Léelo todo. Escúchalo todo. No sueltes el walkie.»)", 6f);
            if (phaseT > 7f)
            {
                phase = Phase.Static; phaseT = 0f;
                SetView(0);
                coroNext = Time.time + 40f; locNext = Time.time + 60f;
            }
        }

        // ------------------------------------------------------------------ Modo estático
        void SetView(int v)
        {
            view = (v + 4) % 4;
            camTarget = Quaternion.LookRotation(viewTargets[view] - Eye);
            Sfx("sfx/cam_" + Random.Range(0, 3), 0.35f);
        }

        // ------------------------------------------------------------------ Mandos en pantalla (solo ratón)
        // Todo en coordenadas del lienzo virtual de GuiKit; los mismos rectángulos sirven para dibujar y para el clic.
        static Rect ArrowRect(int dir) => dir < 0
            ? new Rect(GuiKit.Left + 12f, GuiKit.H / 2f - 55f, 58f, 110f)
            : new Rect(GuiKit.Right - 70f, GuiKit.H / 2f - 55f, 58f, 110f);
        static Rect TabRect(int i) => new Rect(GuiKit.W / 2f - 2f * 182f + i * 182f + 2f, GuiKit.Top + 34f, 178f, 26f);
        static Rect WalkieBtn => new Rect(GuiKit.Left + 24f, GuiKit.Bottom - 72f, 190f, 46f);
        static Rect DocRow(int i) => new Rect(GuiKit.Left + 24f, GuiKit.Top + 96f + i * 24f - 20f, 350f, 24f);
        Rect dialDownBtn, dialUpBtn;   // se colocan bajo el walkie al dibujarlo (DrawWalkie)
        bool dialRectsValid;

        /// <summary>Hay un mando de pantalla bajo el ratón (para no mover el dial con el mismo clic).</summary>
        bool OverControl(Vector2 m)
        {
            if (ArrowRect(-1).Contains(m) || ArrowRect(1).Contains(m) || WalkieBtn.Contains(m)) return true;
            for (int i = 0; i < 4; i++) if (TabRect(i).Contains(m)) return true;
            return false;
        }

        void ToggleWalkie() { walkie = !walkie; Sfx("sfx/toggle_" + (walkie ? 0 : 1), 0.5f); }

        void ReadClicks()
        {
            if (shotDir != null || !Input.GetMouseButtonDown(0)) return;
            ClickAt(GuiKit.Mouse);
        }

        /// <summary>Un clic en el punto m (lienzo virtual). Las pruebas lo llaman directamente con el centro de cada mando.</summary>
        void ClickAt(Vector2 m)
        {
            if (ArrowRect(-1).Contains(m)) { SetView(view - 1); return; }
            if (ArrowRect(1).Contains(m)) { SetView(view + 1); return; }
            for (int i = 0; i < 4; i++) if (TabRect(i).Contains(m)) { if (i != view) SetView(i); return; }
            if (WalkieBtn.Contains(m)) { ToggleWalkie(); return; }
            if (view == 0)
                for (int i = 0; i < Docs.Length; i++)
                    if (DocRow(i).Contains(m))
                    {
                        deskSel = i;
                        if (open == i) CloseDoc(); else OpenDoc(i);
                        return;
                    }
        }

        /// <summary>Botón de pantalla con el estilo del juego (resaltado bajo el ratón).</summary>
        static void DrawButton(Rect r, string label, int size, bool active = false)
        {
            bool hot = r.Contains(GuiKit.Mouse);
            Color ink = GuiKit.Hex("#e8e2c8");
            GuiKit.Fill(r, hot ? new Color(0.78f, 0.86f, 0.74f, 0.9f) : active ? new Color(0.25f, 0.32f, 0.2f, 0.8f) : new Color(0f, 0f, 0f, 0.55f));
            GuiKit.Stroke(r, new Color(ink.r, ink.g, ink.b, 0.5f), 1f);
            GuiKit.Text(label, r.center.x, r.center.y + size * 0.4f, size, hot ? Color.black : ink, 1, true, !hot);
        }

        void UpdateStatic()
        {
            cam.transform.position = Eye;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, camTarget, Time.deltaTime * 8f);
            // Solo ratón: flechas/pestañas (vista), WALKIE y la lista del escritorio. Nada de teclado.
            // Cada cosa del escritorio se marca al leerla un rato o escucharla entera.
            ReadClicks();
            if (view != 0 && open >= 0 && Docs[open].kind < 2) CloseDoc();   // las cintas siguen sonando aunque mires a otro lado
            if (open >= 0)
            {
                openFor += Time.deltaTime;
                if (Docs[open].kind == 2 && TapeLine(Docs[open]) != tapeSpoken)
                {
                    tapeSpoken = TapeLine(Docs[open]);
                    AudioClip v = Night.Clip("cintas/" + Docs[open].id + "_" + tapeSpoken);
                    if (v != null) StationFind.PlayOneShot(lineSrc, v, Mathf.Clamp01(1.1f * GameSettings.Voices));
                }
                if (openFor >= Docs[open].secs && done.Add(open)) Sfx("sfx/chime", 0.25f);
                if (Docs[open].kind >= 2 && openFor >= Docs[open].secs + 0.5f) CloseDoc();
            }

            UpdateLamp();
            UpdateCoro();
            UpdateLocutor();
            UpdateWalkieModel();

            if (done.Count == Docs.Length && open < 0 && locDoor < 0 && coroOpenedAt < 0f) Win();
        }

        /// <summary>Frase de la cinta que toca ahora.</summary>
        int TapeLine(Doc d) { int n = 0; while (n + 1 < d.at.Length && openFor >= d.at[n + 1]) n++; return n; }

        int tapeSpoken = -1;

        void OpenDoc(int i)
        {
            CloseDoc();
            open = i; openFor = 0f; tapeSpoken = -1;
            Doc d = Docs[i];
            if (d.kind >= 2)
            {
                Sfx("sfx/click_1", 0.6f);
                AudioClip c = Night.Clip("cintas/" + d.id);
                if (c == null) c = d.kind == 3 ? Night.Clip("loop/musicbox") : Night.Clip("loop/static");
                tapeSrc.clip = c; tapeSrc.loop = true; tapeSrc.volume = d.kind == 3 ? 0.5f * GameSettings.Music : 0.12f; tapeSrc.Play();
            }
            else Sfx("sfx/click_0", 0.5f);
        }

        void CloseDoc()
        {
            if (open >= 0 && Docs[open].kind >= 2) { tapeSrc.Stop(); lineSrc.Stop(); Sfx("sfx/click_2", 0.5f); }
            open = -1;
        }

        /// <summary>Cintas, carpetas y planos encima de la mesa (primitivas con materiales de la estación).</summary>
        void SpawnProps(Vector3 deskPos)
        {
            Vector3 fwd = StationFind.Flat(deskPos - Eye).normalized, right = Vector3.Cross(Vector3.up, fwd);
            Material Mat(string n) { Transform t = StationFind.Find(n); return t != null ? t.GetComponent<Renderer>().sharedMaterial : null; }
            Material black = Mat("ar_phones_band") ?? Mat("ar_socket_main"), label = Mat("ar_plan_roll0"), folder = Mat("ar_noemitir_box") ?? Mat("ar_plans_tube");
            GameObject Prim(PrimitiveType t, Vector3 pos, Vector3 size, float yaw, Material m)
            {
                var g = GameObject.CreatePrimitive(t);
                Destroy(g.GetComponent<Collider>());
                g.transform.position = pos; g.transform.localScale = size;
                g.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, yaw, 0f);
                if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
                props.Add(g);
                return g;
            }
            // Pila de cintas de casete (8) a la izquierda, con su etiqueta.
            for (int k = 0; k < 8; k++)
            {
                Vector3 b = deskPos - right * (0.42f - (k / 4) * 0.12f) - fwd * 0.12f + Vector3.up * (0.023f + (k % 4) * 0.017f);
                float yaw = Random.Range(-14f, 14f);
                string cres = k % 3 == 0 ? "Props/cassette_negra" : "Props/cassette_blanca";
                GameObject cm = Resources.Load<GameObject>(cres);
                if (cm != null)
                {
                    // Modelo descargado (CC-BY, ver Resources/Props/ATRIBUCIONES.txt), tumbado y apoyado sobre la pila.
                    var g = Instantiate(cm, b, Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f));
                    foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
                    FixImportedMaterials(g, cres);
                    Bounds bb = Bounds(g);
                    g.transform.position += new Vector3(b.x - bb.center.x, deskPos.y + 0.016f + (k % 4) * (bb.size.y + 0.001f) - bb.min.y, b.z - bb.center.z);
                    props.Add(g);
                }
                else
                {
                    Prim(PrimitiveType.Cube, b, new Vector3(0.1f, 0.016f, 0.064f), yaw, black);
                    Prim(PrimitiveType.Cube, b + Vector3.up * 0.0085f, new Vector3(0.08f, 0.001f, 0.035f), yaw, label);
                }
            }
            // Carpetas (5) apiladas y torcidas, delante a la derecha.
            for (int k = 0; k < 5; k++)
                Prim(PrimitiveType.Cube, deskPos + right * 0.1f - fwd * 0.2f + Vector3.up * (0.01f + k * 0.012f), new Vector3(0.24f, 0.01f, 0.32f), Random.Range(-10f, 10f), folder);
            // Planos enrollados (4) junto a la caja.
            for (int k = 0; k < 4; k++)
            {
                var g = Prim(PrimitiveType.Cylinder, deskPos + right * 0.05f + fwd * (0.2f + k * 0.035f) + Vector3.up * 0.035f, new Vector3(0.03f, 0.125f, 0.03f), 0f, label);
                g.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(Random.Range(-8f, 8f), 0f, 0f);
            }
        }

        // ------------------------------------------------------------------ Coro
        void UpdateCoro()
        {
            bool opening = coroOpenedAt >= 0f;
            if (!opening && Time.time >= coroNext)
            {
                coroOpenedAt = Time.time;
                coroFace = Random.Range(0, 3);
                if (coro != null) { ShowCoro(true); PoseCoro(); bodyYaw = bodyYawT; bodyLean = bodyLeanT; AnimateCoro(); MakeEyes(); if (coroSprings != null) coroSprings.ResetSim(); }
                opening = true;   // si no, la línea de "cortina cerrada" de abajo lo volvía a esconder en este mismo fotograma
                StationFind.PlayOneShot(sfxSrc, curtainClip, 0.9f);
                Say(CoroLines[Random.Range(0, CoroLines.Length)], 4f);
            }
            float target = opening ? 0.5f : 1.22f;
            curtainK = Mathf.MoveTowards(curtainK, target, Time.deltaTime * 0.8f);
            ApplyCurtain();
            if (!opening && coro != null && curtainK > 1.2f) ShowCoro(false);
            if (!opening) return;

            AnimateCoro();
            // La linterna apunta al ratón; dejarla quieta sobre una cabeza decide: la de ojos blancos (0,7 s) lo calma,
            // otra cabeza (1,2 s) lo enfada.
            if (view == 1 && coro != null && shotDir == null)   // en las capturas de prueba no decide
            {
                int face = FaceUnder(cam.ScreenPointToRay(Input.mousePosition));
                if (face != dwellFace) { dwellFace = face; dwellT = 0f; }
                else if (face >= 0) dwellT += Time.deltaTime;
                if (face == coroFace && dwellT >= 0.7f) ScareCoroAway();
                else if (face >= 0 && face != coroFace && dwellT >= 1.2f) Die("EL CORO TE HA ENCONTRADO");
            }
            else { dwellFace = -1; dwellT = 0f; }
            if (coroOpenedAt >= 0f && Time.time - coroOpenedAt > CoroWindow) Die("EL CORO TE HA ENCONTRADO");
        }

        int dwellFace = -1;
        float dwellT;

        /// <summary>La linterna de la noche 3 sigue al ratón en todas las vistas fijas (haz estrecho y corto).</summary>
        void UpdateLamp()
        {
            if (lamp == null) return;
            lamp.enabled = true;
            Ray ray = shotDir != null ? new Ray(Eye, viewTargets[view] - Eye) : cam.ScreenPointToRay(Input.mousePosition);   // capturas: al centro de la vista
            // La linterna va a un lado del ojo: se apunta al punto que hay bajo el ratón (no en paralelo al rayo, que la desviaba).
            Vector3 from = Eye - cam.transform.right * 0.15f - Vector3.up * 0.1f + cam.transform.forward * 0.1f;
            Vector3 at = Physics.Raycast(ray, out RaycastHit hit, 30f) ? hit.point : ray.GetPoint(8f);
            lamp.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        }

        /// <summary>Cara bajo el rayo: el Coro se parte en tres tercios horizontales vistos desde el ojo.</summary>
        // shortcut: tercios de la caja del modelo en vez de colisores por cabeza; cambiar si el modelo separa las cabezas.
        int FaceUnder(Ray ray)
        {
            if (heads != null && heads[0] != null)
            {
                int best = -1; float bd = 0.22f;
                for (int h = 0; h < 3; h++)
                {
                    if (heads[h] == null) continue;
                    float dd = Vector3.Cross(ray.direction, MaskCenter(h) - ray.origin).magnitude;
                    if (dd < bd) { bd = dd; best = h; }
                }
                return best;
            }
            Bounds b = Bounds(coro);
            if (!b.IntersectRay(ray, out float d)) return -1;
            Vector3 hit = ray.GetPoint(d);
            Vector3 right = Vector3.Cross(Vector3.up, (b.center - Eye).normalized);
            float u = Vector3.Dot(hit - b.center, right) / Mathf.Max(0.01f, b.extents.x + b.extents.z) * 0.5f + 0.5f;
            return Mathf.Clamp(Mathf.FloorToInt(u * 3f), 0, 2);
        }

        /// <summary>Los modelos descargados se importan con un material que en HDRP sale blanco y brillante: se cambia por una
        /// copia de un material Lit de la estación (ya preparado) con la textura de color del modelo.</summary>
        static Material litBase;
        CoroSpringBones coroSprings;

        internal static void FixImportedMaterials(GameObject go, string res)
        {
            if (litBase == null) litBase = StationFind.LitBase();
            Material baseMat = litBase;
            if (baseMat == null) return;
            foreach (var rr in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    Texture tex = Resources.Load<Texture2D>(res + "_tex");   // la textura del FBX no llega: se carga aparte
                    if (tex == null) tex = mats[i].HasProperty("_BaseColorMap") ? mats[i].GetTexture("_BaseColorMap") : mats[i].HasProperty("_MainTex") ? mats[i].GetTexture("_MainTex") : null;
                    var m = new Material(baseMat) { name = mats[i].name + "_df" };
                    m.SetTexture("_BaseColorMap", tex);
                    m.SetTexture("_NormalMap", null); m.SetTexture("_MaskMap", null); m.SetTexture("_EmissiveColorMap", null);
                    m.SetTextureScale("_BaseColorMap", Vector2.one); m.SetTextureOffset("_BaseColorMap", Vector2.zero);
                    m.SetColor("_BaseColor", Color.white);
                    if (m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", Color.black);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
                    mats[i] = m;
                }
                rr.sharedMaterials = mats;
            }
        }

        internal static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        void MakeEyes()
        {
            if (eyes != null) foreach (var e in eyes) Destroy(e);
            Bounds b = Bounds(coro);
            Vector3 toEye = (Eye - b.center); toEye.y = 0f; toEye.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, -toEye);
            float u = (coroFace + 0.5f) / 3f * 2f - 1f;
            Vector3 c = b.center + right * u * (b.extents.x + b.extents.z) * 0.5f + toEye * 0.3f;
            c.y = b.max.y - 0.25f - eyeDrop;
            eyes = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(e.GetComponent<Collider>());
                e.transform.localScale = Vector3.one * 0.024f;
                e.transform.position = c + right * (i == 0 ? -0.05f : 0.05f) + Vector3.up * (i == 0 ? eyeTilt : -eyeTilt);
                Transform bulb = StationFind.Find("ar_bulb_main");
                if (bulb != null) e.GetComponent<Renderer>().sharedMaterial = bulb.GetComponent<Renderer>().sharedMaterial;
                eyes[i] = e;
            }
            if (heads != null && heads[coroFace] != null) PlaceEyes();
        }

        // Coro v2 (con esqueleto): cada cabeza es un hueso que nace en el cuello; su centro está a 0,1 m hacia la punta.
        Transform[] headEnd;
        Vector3[] faceLocal;

        Vector3 HeadCenter(int h)
        {
            Transform t = heads[h];
            return headEnd != null && headEnd[h] != null ? Vector3.Lerp(t.position, headEnd[h].position, 0.45f) : t.position + t.up * 0.1f;
        }

        Vector3 FaceDir(int h) => heads[h].rotation * faceLocal[h];
        /// <summary>Centro de la máscara h en el mundo (para saber a qué cabeza apunta la linterna).</summary>
        Vector3 MaskCenter(int h) => coro.transform.GetChild(0).TransformPoint(CoroEyesData.Center[h]);


        /// <summary>Los ojos blancos, en las cuencas de la cabeza que mira (siguen su giro).</summary>
        void PlaceEyes()
        {
            // La malla del Coro está pegada a «root»: las máscaras no siguen a los huesos de cabeza. Los ojos van sobre la
            // máscara medida en el modelo (Editor/DFCoroEyes → CoroEyesData), no sobre el hueso.
            if (eyes == null || eyes[0] == null || coro == null) return;
            Transform model = coro.transform.GetChild(0);
            for (int i = 0; i < eyes.Length; i++)
                if (eyes[i] != null) eyes[i].transform.position = model.TransformPoint(CoroEyesData.Eyes[coroFace][i]);
        }

        void ScareCoroAway()
        {
            coroOpenedAt = -1f;
            coroNext = Time.time + Random.Range(35f, 55f) * Pace;
            StationFind.PlayOneShot(sfxSrc, curtainClip, 0.7f);
            if (eyes != null) foreach (var e in eyes) Destroy(e);
            voiceSrc.volume = 0.6f * GameSettings.Music;
            voiceSrc.Play();
            Invoke(nameof(StopChant), 6f);
            Say("(El Coro se retira tras la cortina. Canta para sí mismo.)", 4f);
        }

        void StopChant() => voiceSrc.Stop();

        void ApplyCurtain()
        {
            for (int i = 0; i < 2; i++)
                if (curtains[i] != null) curtains[i].localScale = new Vector3(curtainBase[i].x * curtainK, curtainBase[i].y, curtainBase[i].z);
        }

        AudioClip curtainClip;

        /// <summary>Cortina que se corre: ruido de tela con el traqueteo de las anillas por la barra (sintetizado).</summary>
        internal static AudioClip CurtainClip()
        {
            const int rate = 44100;
            const float len = 1.6f;
            var d = new float[(int)(rate * len)];
            var rnd = new System.Random(7);
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)rate, env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len)) * (0.7f + 0.3f * Mathf.Sin(t * 9f));
                lp += ((float)rnd.NextDouble() * 2f - 1f - lp) * 0.08f;   // tela: ruido grave
                float ring = 0f, ph = (t * 14f) % 1f;                      // anillas: ~14 golpecitos por segundo
                if (ph < 0.03f) ring = Mathf.Sin(t * 2f * Mathf.PI * 3100f) * (1f - ph / 0.03f) * 0.35f;
                d[i] = (lp * 1.6f + ring) * env * 0.6f;
            }
            var c = AudioClip.Create("cortina", d.Length, 1, rate, false);
            c.SetData(d, 0);
            return c;
        }

        // ------------------------------------------------------------------ Locutor
        // Dificultad: cuanto más has revisado, antes vuelven (de ×1 al principio a ×0,6 al final).
        float Pace => Mathf.Lerp(1f, 0.6f, done.Count / (float)Docs.Length);

        // Sonido de la puerta ocupada: zumbido de válvulas y voz rota en bucle, a la izquierda o a la derecha
        // según dónde quede esa puerta respecto a la mesa; golpes cada pocos segundos que van a más.
        AudioSource doorSrc;
        float nextKnock;

        float DoorPan(Vector3 door)
        {
            Vector3 fwd = StationFind.Flat(viewTargets[0] - Eye).normalized, right = Vector3.Cross(Vector3.up, fwd);
            return Mathf.Clamp(Vector3.Dot(StationFind.Flat(door - Eye).normalized, right), -0.9f, 0.9f);
        }

        void UpdateLocutor()
        {
            if (doorSrc == null) { doorSrc = StationFind.MakeSource(gameObject, 0f, true); doorSrc.clip = Night.Clip("loop/buzz"); }
            if (locDoor < 0)
            {
                staticSrc.volume = walkie ? 0.15f : 0f;
                staticSrc.pitch = 1f;
                if (walkie && !staticSrc.isPlaying) staticSrc.Play();
                if (doorSrc.isPlaying) doorSrc.Stop();
                if (beepSrc.isPlaying) beepSrc.Stop();
                signal = 0f;
                if (Time.time >= locNext)
                {
                    locDoor = Random.Range(0, 2);
                    locSince = Time.time; locLock = 0f;
                    locFreq = NightBoss.SignalFreq(Random.Range(RadioController.FREQ_MIN + 30f, RadioController.FREQ_MAX - 30f));
                    Vector3 at = locDoor == 0 ? DoorFront : DoorSide;
                    if (locutorModel != null) PoseLocutor(at);
                    doorSrc.panStereo = DoorPan(at);
                    doorSrc.volume = 0.25f; doorSrc.pitch = 0.8f; doorSrc.Play();
                    StationFind.PlayOneShot(doorSrc, Night.Clip("sfx/step_A_0"), 0.7f);
                    nextKnock = Time.time + 2f;
                    Say("(Pasos a tu " + (DoorPan(at) < 0f ? "izquierda" : "derecha") + ".) " + LocArrive[Random.Range(0, LocArrive.Length)], 5f);
                    nextLocLine = Time.time + 7f;
                }
                return;
            }
            float urgency = Mathf.Clamp01((Time.time - locSince) / LocWindow);
            doorSrc.volume = Mathf.Lerp(0.25f, 0.6f, urgency);
            doorSrc.pitch = Mathf.Lerp(0.8f, 1.15f, urgency);
            if (Time.time >= nextKnock)
            {
                StationFind.PlayOneShot(doorSrc, Night.Clip("sfx/step_A_" + Random.Range(0, 3)), Mathf.Lerp(0.5f, 1f, urgency));   // pasos que van a más
                nextKnock = Time.time + Mathf.Lerp(1.6f, 0.5f, urgency);
            }
            // Sintonizar solo con el ratón: rueda (10 kHz por paso) o mantener pulsados los botones ◀ ▶ bajo el walkie (barrido).
            if (Input.mouseScrollDelta.y != 0f && walkie)
                dial = Mathf.Clamp(dial + Mathf.Sign(Input.mouseScrollDelta.y) * 10f, RadioController.FREQ_MIN, RadioController.FREQ_MAX);
            if (walkie && dialRectsValid && Input.GetMouseButton(0) && shotDir == null)
            {
                Vector2 mm = GuiKit.Mouse;
                // El barrido frena al acercarse a su voz (de 160 a 45 kHz/s) para no pasarse de largo.
                float sweep = Mathf.Lerp(160f, 45f, LocSignal(Mathf.Abs(dial - locFreq)));
                if (dialDownBtn.Contains(mm)) dial = Mathf.Max(RadioController.FREQ_MIN, dial - sweep * Time.deltaTime);
                else if (dialUpBtn.Contains(mm)) dial = Mathf.Min(RadioController.FREQ_MAX, dial + sweep * Time.deltaTime);
            }
            float dist = Mathf.Abs(dial - locFreq);
            signal = walkie ? LocSignal(dist) : 0f;
            UpdateBeep(dist);
            if (Time.time >= nextLocLine) { Say(LocWait[Random.Range(0, LocWait.Length)], 4.5f); nextLocLine = Time.time + 7f; }
            if (!staticSrc.isPlaying) staticSrc.Play();
            staticSrc.volume = walkie ? Mathf.Lerp(0.04f, 0.6f, Mathf.Clamp01((dist - LocLockRange) / 450f)) : 0.08f;
            staticSrc.pitch = walkie ? Mathf.Lerp(0.6f, 1.2f, Mathf.Clamp01(dist / LocHearRange)) : 1f;
            // Para devolverle la voz hay que mirarle: solo cuenta con la vista puesta en su puerta.
            bool facing = view == 2 + locDoor;
            locLock = walkie && facing && LocInLock(dist) ? locLock + Time.deltaTime : Mathf.Max(0f, locLock - Time.deltaTime * 0.4f);
            if (locLock >= LocLockTime)
            {
                beepSrc.Stop();
                Marcha.Irse(locutor, Eye, true); locutor = null;   // se da la vuelta y se va andando
                locDoor = -1;
                locNext = Time.time + Random.Range(40f, 60f) * Pace;
                doorSrc.Stop();
                Sfx("sfx/feedback", 0.6f);
                Say(LocLeave[Random.Range(0, LocLeave.Length)], 4f);
            }
            else if (Time.time - locSince > LocWindow) Die("EL LOCUTOR HA ENTRADO");
        }

        float signal;

        /// <summary>Pitido del walkie: cada vez más rápido y más agudo al acercarse; continuo dentro del margen.</summary>
        void UpdateBeep(float dist)
        {
            if (!walkie || dist > LocLockRange + LocHearRange) { if (beepSrc.isPlaying) beepSrc.Stop(); return; }
            float gap = LocBeepGap(dist), k = LocSignal(dist);
            beepSrc.pitch = Mathf.Lerp(0.8f, 1.35f, k);
            if (gap <= 0f)
            {
                if (!beepSrc.loop || !beepSrc.isPlaying) { beepSrc.loop = true; beepSrc.volume = 0.3f; beepSrc.Play(); }
                return;
            }
            if (beepSrc.loop) { beepSrc.loop = false; beepSrc.Stop(); }
            if (Time.time >= nextBeep)
            {
                beepSrc.volume = Mathf.Lerp(0.1f, 0.35f, k);
                beepSrc.Play();
                nextBeep = Time.time + gap;
            }
        }

        // ------------------------------------------------------------------ Walkie (modelo en la mano: WalkieView)
        readonly WalkieView walkieView = new WalkieView();

        void UpdateWalkieModel() => walkieView.Update(cam, walkie, dial, locDoor >= 0, signal);

        void DrawWalkie()
        {
            Rect? r = walkieView.Draw(cam, dial, locDoor >= 0, signal);
            dialRectsValid = r != null;
            if (r == null) return;
            Rect v = r.Value;
            float u = v.width / 100f;
            Color dim = GuiKit.Hex("#bdb9a5");
            bool tx = locDoor >= 0;
            // Debajo del walkie: devolviendo la voz y ayuda de teclas.
            float bx = v.x - 40f, by = v.yMax + 150f * u;
            if (tx)
            {
                var bar = new Rect(bx, by, v.width + 80f, 6f);
                GuiKit.Fill(bar, new Color(0f, 0f, 0f, 0.5f));
                GuiKit.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(locLock / LocLockTime), bar.height), GuiKit.Hex("#9fe08a"));
                bool facing = view == 2 + locDoor;
                GuiKit.Text(facing ? "Sintoniza su voz" : "Mira hacia la puerta de la que viene", bar.center.x, by + 10f, 14, dim, 1);
            }
            // Botones del dial (mantener pulsado = barrido; la rueda afina de 10 en 10).
            float bw = (v.width + 80f - 8f) / 2f;
            dialDownBtn = new Rect(bx, by + 18f, bw, 34f);
            dialUpBtn = new Rect(bx + bw + 8f, by + 18f, bw, 34f);
            DrawButton(dialDownBtn, "◀  −", 16);
            DrawButton(dialUpBtn, "+  ▶", 16);
            GuiKit.Text("Mantén pulsado o usa la rueda", bx + (v.width + 80f) / 2f, by + 72f, 12, dim, 1);
        }

        // ------------------------------------------------------------------ Final
        void Die(string text)
        {
            if (phase == Phase.Dead) return;
            phase = Phase.Dead; phaseT = 0f; deathText = text;
            staticSrc.Stop(); voiceSrc.Stop(); tapeSrc.Stop(); if (doorSrc != null) doorSrc.Stop(); if (beepSrc != null) beepSrc.Stop();
            sfxSrc.panStereo = 0f;
            // Susto: la vista se abalanza contra la cara de quien te ha cogido, con su golpe sonoro.
            bool byCoro = text.Contains("CORO");
            dieFrom = cam.transform.position;
            dieAt = byCoro && coro != null ? MaskCenter(1)
                  : locutor != null ? locutor.transform.position + Vector3.up * 1.55f : cam.transform.position + cam.transform.forward * 2f;
            if (byCoro && coro != null) ShowCoro(true);
            Sfx(byCoro ? "sfx/stinger_coro" : "sfx/stinger_locutor", 1f);
        }

        Vector3 dieFrom, dieAt;

        /// <summary>Los 0,9 s del susto antes del fundido: acercamiento brusco a la cara y temblor.</summary>
        void UpdateDeathLunge()
        {
            if (phase != Phase.Dead || phaseT > 0.9f) return;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(phaseT / 0.22f), 3f);
            Vector3 dir = (dieAt - dieFrom).normalized;
            Vector3 shake = Random.insideUnitSphere * 0.03f * (1f - phaseT);
            cam.transform.position = Vector3.Lerp(dieFrom, dieAt - dir * 0.42f, k) + shake;
            cam.transform.rotation = Quaternion.LookRotation(dieAt - cam.transform.position) * Quaternion.Euler(Random.Range(-3f, 3f), Random.Range(-3f, 3f), Random.Range(-6f, 6f));
        }

        void Win()
        {
            phase = Phase.Won; phaseT = 0f;
            staticSrc.Stop(); if (doorSrc != null) doorSrc.Stop();
            sfxSrc.panStereo = 0f;
            Sfx("sfx/chime", 0.8f);
        }

        // ------------------------------------------------------------------ Interfaz
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || shotClean) return;
            GuiKit.BeginVirtual();
            Color ink = GuiKit.Hex("#e8e2c8"), dim = GuiKit.Hex("#8f8a76"), red = GuiKit.Hex("#d24030");
            float cx = GuiKit.W / 2f;
            if (phase == Phase.Dead || phase == Phase.Won)
            {
                // Muerte: primero el susto (0,9 s) y luego el negro.
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, Mathf.Clamp01(phase == Phase.Dead ? (phaseT - 0.9f) * 3f : phaseT)));
                if (phase == Phase.Dead && phaseT < 0.9f) return;
                if (phase == Phase.Dead) DeathScreen.Draw(deathText, phaseT - 0.9f, "noche3");   // 04-12: pantalla de muerte
                else GuiKit.Text("LO HAS VISTO TODO", cx, GuiKit.H / 2f - 30f, 42, ink, 1, true);
                if (phase == Phase.Won && phaseT > 1f)
                    GuiKit.Text("Mikel: «Es ella. Son trozos. Alguien los pegó.»", cx, GuiKit.H / 2f + 30f, 20, dim, 1);
                if (phaseT > 2.5f) GuiKit.Text("Haz clic para " + (phase == Phase.Won ? "continuar" : "reintentar la noche"), cx, GuiKit.Bottom - 48f, 18, dim, 1);
                return;
            }
            if (Time.time < subUntil && !string.IsNullOrEmpty(sub))
                GuiKit.Wrapped(sub, cx - 420f, GuiKit.Bottom - 120f, 840f, 20, ink, 1f, 1);
            if (phase == Phase.Walk)
            {
                GuiKit.Text("Objetivo: ve al archivo", GuiKit.Left + 24f, GuiKit.Top + 24f, 18, dim);
                return;
            }
            if (phase != Phase.Static) return;
            GuiKit.Text(ViewNames[view], cx, GuiKit.Top + 22f, 22, ink, 1, true);
            for (int i = 0; i < 4; i++) DrawButton(TabRect(i), ViewNames[i], 13, i == view);
            DrawButton(ArrowRect(-1), "◀", 30);
            DrawButton(ArrowRect(1), "▶", 30);
            DrawButton(WalkieBtn, walkie ? "GUARDAR WALKIE" : "SACAR WALKIE", 15, walkie);
            if (view == 1) GuiKit.Text("La linterna sigue al ratón", cx, GuiKit.Top + 82f, 14, dim, 1);
            GuiKit.Text($"Revisado {done.Count}/{Docs.Length}", GuiKit.Left + 24f, GuiKit.Top + 24f, 18, dim);
            if (open >= 0 && Docs[open].kind >= 2 && view != 0)
                GuiKit.Text("▶ " + Docs[open].title, GuiKit.Left + 24f, GuiKit.Top + 50f, 15, GuiKit.Hex("#9fe08a"));

            if (view == 0)
            {
                for (int i = 0; i < Docs.Length; i++)
                {
                    bool sel = i == deskSel || DocRow(i).Contains(GuiKit.Mouse);
                    if (DocRow(i).Contains(GuiKit.Mouse)) GuiKit.Fill(DocRow(i), new Color(1f, 1f, 1f, 0.08f));
                    string label = KindName[Docs[i].kind] + " · " + Docs[i].title + (done.Contains(i) ? "  ✓" : "");
                    GuiKit.Text((sel ? "> " : "  ") + label, GuiKit.Left + 30f, GuiKit.Top + 96f + i * 24f, 15, sel ? ink : dim);
                }
                if (open >= 0)
                {
                    Doc d = Docs[open];
                    var r = new Rect(cx - 250f, GuiKit.Top + 96f, 760f, 400f);
                    GuiKit.DialogBox(r, 1.45f);   // caja minimalista (02-12-2026), casi opaca para leer bien
                    GuiKit.Text(KindName[d.kind] + " · " + d.title, r.x + r.width / 2f, r.y + 30f, 20, ink, 1, true);
                    string body = d.text;
                    if (d.kind == 2)   // cinta de R: las frases van saliendo según suena
                    {
                        int shown = TapeLine(d) + 1;
                        body = string.Join("\n\n", d.lines, 0, shown);
                    }
                    GuiKit.Wrapped(body, r.x + 30f, r.y + 70f, r.width - 60f, 18, ink);
                    float k = Mathf.Clamp01(openFor / d.secs);
                    GuiKit.Fill(new Rect(r.x + 30f, r.yMax - 26f, (r.width - 60f) * k, 4f), done.Contains(open) ? GuiKit.Hex("#9fe08a") : dim);
                }
            }
            if (walkie) DrawWalkie();
        }
    }
}
