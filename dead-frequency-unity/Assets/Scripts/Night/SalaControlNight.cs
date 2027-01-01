// Noche 8 · La sala de control del Estudio A (31-12-2026, encargo de fran; sustituye a la cinta y el pasillo de Kila).
// Mikel entra en la sala que hay detrás del cristal, la puerta se bloquea y tiene que encontrar en el ordenador viejo (Kilos.cs):
// la grabación de la matanza, la cinta entera de Irene y el diario de R., que se imprime y se recoge. Se mueve libremente (WASD y ratón);
// lo demás es con clic, y la T abre la libreta.
// · El Locutor está en el escenario y pide cosas; se arreglan en la mesa del regidor (FOCO, MICRO, TELÓN, APLAUSOS). Si tardas, baja,
//   sube por el pasillo de las butacas y entra. Mientras lo anuncia, aún se puede arreglar.
// · Kila cuenta escondida dentro del techo, muy despacio («un… dos… tres…»), con la luz apagada: se puede andar y trabajar. Al decir
//   «pollito inglés» se asoma de golpe por la placa rota, boca abajo y sin salir del todo, y se enciende la luz: ahí, ni moverse ni tocar
//   el ratón. De 2 a 4 rondas. Si te ve, se tira a por ti (1-1-2027, fran).
// · El Coro sale poco a poco de su cortina, en el archivo; se ve en la pantalla de la pared. SOBRECARGA lo echa atrás y hace saltar la
//   luz, que se rearma en el ordenador (SISTEMA). A oscuras el ordenador va con batería, pero la mesa, los focos y la pantalla no.
// · Mientras Kila está asomada, los otros dos esperan; mientras cuenta, no. Nunca vienen dos a la vez.
// · Cuando el Locutor deja el escenario, o el Coro su sala, se va la luz de todo el edificio y ya no hay remedio: la linterna falla al momento,
//   se le oye llegar a oscuras y, el susto. En el apagón de la sobrecarga la linterna no falla.
// · El 1404 sale del minijuego de Kila, en el ordenador (KilaBosque.cs); no hace falta para acabar la noche. La sombra del Coro está
//   retirada (1-1-2027, fran; SombraCoro.Activa). La hora va con lo encontrado.
// Va sobre la escena del paseo. La sala la monta DFSalas.InstalarControlA (piezas CA_*). Prueba: SalaControlTest (-dfsala -dfshot <carpeta>).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class SalaControlNight : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (Suelta && SceneManager.GetActiveScene().name != Flow.WalkScene) { SceneManager.LoadScene(Flow.WalkScene); return; }
            Ensure();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();
        static void Ensure()
        {
            if (!ShouldRun() || SceneManager.GetActiveScene().name != Flow.WalkScene || FindAnyObjectByType<SalaControlNight>() != null) return;
            new GameObject("SalaControlNight").AddComponent<SalaControlNight>();
        }

        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;
        /// <summary>La noche suelta, sin partida (-dfsala; -dfcabina se mantiene por los lanzadores viejos).</summary>
        static bool Suelta => Arg("-dfsala") || Arg("-dfcabina");
        public static bool ShouldRun() => Suelta || Flow.Active && Flow.CurrentNight == 8;
        /// <summary>LA condición para que Prieto cante el 873. -dfsombramedia la da por cumplida.</summary>
        internal static bool SombraCazada => SombraCoro.Activa && Flow.HasFlag("coro_sombra_media") || Arg("-dfsombramedia");
        /// <summary>El diario ya está en la libreta (en esta noche o en la partida).</summary>
        public static bool TieneDiario => enMano || Flow.HasFlag("n8_diario");
        static bool enMano;

        // ------------------------------------------------------------------ Estado
        internal enum Phase { Walk, Sala, Final, Dead, Won }
        internal enum Modo { Libre, Ordenador, Mesa, Coro }
        internal Phase phase = Phase.Walk; float phaseT;
        internal Modo modo = Modo.Libre;
        internal FirstPersonWalker walker; internal Camera cam;
        internal Kilos kilos; internal string deathText;
        internal bool oidoMatanza, oidaIrene, diario, sinLuz;
        internal int Hallazgos => (oidoMatanza ? 1 : 0) + (oidaIrene ? 1 : 0) + (kilos != null && kilos.PlanosVistos ? 1 : 0) + (kilos != null && kilos.DiarioImpreso ? 1 : 0) + (diario ? 1 : 0);
        public float Hour => phase == Phase.Won ? 6f : Hallazgos;
        internal bool TodoHecho => oidoMatanza && oidaIrene && diario;

        // Medidas de DFControlA
        const float Suelo = 0.34f;
        internal Vector3 eye => PuertaFuera;                // adonde anda el probador
        static readonly Vector3 PuertaFuera = new Vector3(-5.6f, 0f, 32.5f), PuertaDentro = new Vector3(-5.6f, Suelo, 34.1f);
        static readonly Vector3 LocCasa = new Vector3(0.06f, 0.5f, 22.35f), LocBorde = new Vector3(0.06f, 0.5f, 23.05f);
        static readonly Vector3 Hueco = new Vector3(-1.6f, Suelo, 36.65f);
        static readonly Vector3 CoroDentro = new Vector3(-2.05f, 0f, 11.75f), CoroFuera = new Vector3(-1.65f, 0f, 12.95f);

        AudioSource sfx, voz, locSrc, coroSrc, kilaSrc, puertaSrc, techoSrc, pitidoSrc, aplausoSrc, zumboSrc;
        string sub; float subUntil; internal string kilaSub; internal float kilaSubUntil;
        void Say(string s, float secs) { sub = s; subUntil = Time.time + secs; }
        /// <summary>Una frase con su voz (Resources/Audio/voice) y su texto.</summary>
        float Frase(AudioSource s, string id, string texto) { float l = StoryTalk.Voice(s, id), t = StoryTalk.Seconds(texto, l); Say(texto, t); return t; }
        void Sfx(AudioSource s, string id, float v = 1f) => StationFind.PlayOneShot(s, Night.Clip(id), v);

        AudioSource Fuente(string n, Vector3 at, bool loop, float min, float max, float blend)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); g.transform.position = at;
            var s = StationFind.MakeSource(g, 0f, loop); s.spatialBlend = blend; s.minDistance = min; s.maxDistance = max; return s;
        }

        // ------------------------------------------------------------------ Lo que se puede tocar
        internal class Cosa { public string id; public Collider[] col; public DFOutline.Handle linea; public System.Func<bool> vale; public System.Action clic; public float hasta = 2.3f; }
        internal readonly List<Cosa> cosas = new List<Cosa>(); internal Cosa mirando;
        void Pon(string id, Transform caja, bool conCaja, System.Func<bool> vale, System.Action clic, float hasta = 2.3f)
        {
            if (caja == null) { Debug.LogError("[Sala] falta " + id); return; }
            var col = caja.GetComponentsInChildren<Collider>(true); IEnumerable<Renderer> rs = caja.GetComponentsInChildren<Renderer>(true);
            if (conCaja)
            {   // sin malla propia: el contorno va en una caja invisible del tamaño de la zona
                var bc = (BoxCollider)col[0]; var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.name = "n8_marca_" + id;
                g.transform.SetPositionAndRotation(caja.TransformPoint(bc.center), caja.rotation); g.transform.localScale = bc.size; var r = g.GetComponent<Renderer>(); r.enabled = false; rs = new[] { r };
            }
            var c = new Cosa { id = id, col = col, vale = vale, clic = clic, hasta = hasta, linea = DFOutline.Add(rs) }; c.linea.Set(false, false); cosas.Add(c);
        }

        // ------------------------------------------------------------------ Arranque
        void Start()
        {
            enMano = false;
            walker = FindAnyObjectByType<FirstPersonWalker>(); cam = walker != null ? walker.Cam : Camera.main;
            cam.useOcclusionCulling = false;      // la oclusión horneada no conoce la sala nueva
            sfx = StationFind.MakeSource(gameObject, 0f, false); voz = StationFind.MakeSource(gameObject, 0f, false);
            locSrc = Fuente("n8_locutor", new Vector3(-0.6f, 2.7f, 33.6f), false, 4f, 40f, 0.6f);          // el altavoz de la sala
            coroSrc = Fuente("n8_coro", CoroFuera + Vector3.up * 1.6f, true, 20f, 70f, 1f); coroSrc.clip = Night.Clip("loop/coro_gregoriano"); coroSrc.volume = 0f; coroSrc.dopplerLevel = 0f;
            coroSrc.gameObject.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Hallway; coroSrc.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 700f;   // por las paredes y los pasillos
            kilaSrc = Fuente("n8_kila", Hueco + Vector3.up, false, 2.5f, 20f, 1f); techoSrc = Fuente("n8_techo", Hueco + Vector3.up * 3f, false, 2f, 16f, 1f);
            puertaSrc = Fuente("n8_puerta", new Vector3(-5.6f, 1.4f, 33.3f), false, 1.8f, 20f, 1f);
            pitidoSrc = Fuente("n8_acople", new Vector3(-0.6f, 2.7f, 33.6f), true, 3f, 20f, 0.6f); pitidoSrc.clip = Night.Clip("sfx/feedback"); pitidoSrc.volume = 0f;
            aplausoSrc = Fuente("n8_aplausos", new Vector3(0f, 3f, 27f), true, 6f, 40f, 0.7f); aplausoSrc.clip = Night.Clip("voice/n8_em_aplausos_iguales"); aplausoSrc.volume = 0f;
            zumboSrc = Fuente("n8_zumbido", new Vector3(3f, 1.9f, 37.4f), true, 1f, 7f, 1f); zumboSrc.clip = Night.Clip("loop/buzz"); zumboSrc.volume = 0.12f; zumboSrc.Play();
            var pc = StationFind.Find("CA_ordenador"); var g = new GameObject("n8_kilos"); g.transform.position = pc != null ? pc.position : Vector3.zero;
            kilos = new Kilos(g) { Di = Say, AlOir = Oido, AlImprimir = Impreso, AlRearmar = VuelveLaLuz, Hora = () => Hour };
            Piezas();
            N8Drips.Ensure(gameObject);
            if (Suelta && walker != null)
            {
                var cc = walker.GetComponent<CharacterController>();
                cc.enabled = false; walker.transform.SetPositionAndRotation(new Vector3(-5.6f, 0.05f, 31.4f), Quaternion.identity); cc.enabled = true;
            }
            SalaControlTest.Boot();
        }

        Transform puerta; float puertaAng, puertaMeta; internal bool cerrada = true, bloqueada;
        GameObject papel; internal Renderer pantallaPc; Renderer pantallaCoro; Material matCoro, matPc; GameObject luces;
        readonly Light[] foco = new Light[3]; readonly float[] focoI = new float[3]; readonly Quaternion[] focoRot = new Quaternion[3]; readonly Transform[] cabeza = new Transform[3]; readonly Quaternion[] cabezaRot = new Quaternion[3]; readonly Renderer[] lente = new Renderer[3];
        readonly Mando[] mandos = new Mando[4];
        readonly List<Light> sala = new List<Light>(); readonly List<Renderer> tubos = new List<Renderer>();
        Renderer pilotoCoro; Transform botonCoro; Vector3 botonCoroPos; float botonHundido;

        void Piezas()
        {
            puerta = StationFind.Find("CA_puerta"); luces = StationFind.Find("CA_luces")?.gameObject; if (luces != null) luces.SetActive(true);
            Pon("puerta", puerta, false, () => cerrada && !bloqueada && phase == Phase.Walk || phase == Phase.Sala, TocaPuerta, 2f);
            Pon("ordenador", StationFind.Find("CA_ordenador"), true, () => phase == Phase.Sala, () => Siente(Modo.Ordenador), 2.6f);
            var mesa = new GameObject("n8_mesa").transform; mesa.SetPositionAndRotation(new Vector3(1.37f, Suelo + 0.94f, 33.93f), Quaternion.Euler(14f, 0f, 0f)); var mc = mesa.gameObject.AddComponent<BoxCollider>(); mc.isTrigger = true; mc.size = new Vector3(3f, 0.12f, 0.86f);
            Pon("mesa", mesa, true, () => phase == Phase.Sala, () => Siente(Modo.Mesa), 2.6f);
            var tele = new GameObject("n8_tele").transform; tele.position = new Vector3(2.98f, Suelo + 1.41f, 35.82f); var tc = tele.gameObject.AddComponent<BoxCollider>(); tc.isTrigger = true; tc.size = new Vector3(0.36f, 0.64f, 0.78f);
            Pon("coro", tele, true, () => phase == Phase.Sala, () => Siente(Modo.Coro), 2.6f);
            Pon("sobrecarga", StationFind.Find("CA_sobrecarga"), false, () => phase == Phase.Sala, Sobrecarga);
            Pon("papel", StationFind.Find("CA_papel"), false, () => phase == Phase.Sala && papel.activeSelf, Recoge);
            papel = StationFind.Find("CA_papel")?.gameObject; if (papel != null) papel.SetActive(false);
            botonCoro = StationFind.Find("CA_sobrecarga"); if (botonCoro != null) botonCoroPos = botonCoro.position;
            pilotoCoro = StationFind.Find("CA_piloto_coro")?.GetComponent<Renderer>();
            pantallaPc = StationFind.Find("CA_pc_pantalla")?.GetComponent<Renderer>(); pantallaCoro = StationFind.Find("CA_coro_pantalla")?.GetComponent<Renderer>();
            if (pantallaPc != null)
            {
                matPc = pantallaPc.material; matPc.SetTexture("_EmissiveColorMap", kilos.Lienzo()); matPc.SetColor("_EmissiveColor", Color.white * DFLight.EmissionNits(0.5f));
            }
            if (pantallaCoro != null) { matCoro = pantallaCoro.material; matCoro.SetFloat("_Smoothness", 0.1f); matCoro.SetColor("_EmissiveColor", Color.black); }
            for (int i = 0; i < 3; i++)
            {
                foco[i] = StationFind.Find("CA_l_foco" + i)?.GetComponent<Light>(); cabeza[i] = StationFind.Find("CA_foco_cabeza" + i); lente[i] = StationFind.Find("CA_lente" + i)?.GetComponent<Renderer>();
                if (foco[i] != null) { focoI[i] = foco[i].intensity; focoRot[i] = foco[i].transform.rotation; } if (cabeza[i] != null) cabezaRot[i] = cabeza[i].rotation;
            }
            if (luces != null) foreach (var l in luces.GetComponentsInChildren<Light>(true)) if (!l.name.StartsWith("CA_l_foco") && l.name != "CA_l_escena") sala.Add(l);
            var raiz = luces != null ? luces.transform.parent : null; if (raiz != null) foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) if (r.name == "CA_tubo" || r.name == "CA_piloto_ok") tubos.Add(r);
            string[] n = { "foco", "micro", "telon", "aplausos" };
            for (int i = 0; i < 4; i++) mandos[i] = new Mando(n[i], i);
            foreach (var id in new[] { "CA_aplausos", "CA_sobrecarga" }) foreach (var b in StationFind.Find(id).GetComponentsInChildren<Renderer>()) botonesLuz.Add(b);   // el plástico rojo de los dos botones, encendido por dentro
            Mezclas(); Telones(); PonFocos(0f, 0f);
        }

        // ------------------------------------------------------------------ Puerta
        void TocaPuerta()
        {
            if (phase == Phase.Walk) { cerrada = false; puertaMeta = -98f; Sfx(puertaSrc, "sfx/n8_puerta_entra", 0.6f); return; }
            Sfx(puertaSrc, "sfx/n8_puerta_toca", 0.7f);
            if (Time.time > subUntil) Say("(No se abre. Al otro lado, nadie empuja.)", 2.6f);
        }

        void MuevePuerta(float dt)
        {
            if (puerta == null) return;
            if (phase != Phase.Walk || puertaMeta != 0f) puertaAng = Mathf.MoveTowards(puertaAng, puertaMeta, dt * 95f); puerta.localRotation = Quaternion.Euler(0f, puertaAng, 0f);
        }

        /// <summary>La puerta no se cierra nada más entrar (fran, 1-1-2027): espera un poco, siempre con Mikel dentro y apartado de la hoja, y se cierra despacio.
        /// Si Mikel se mete por medio, la hoja se para; si se sale, se vuelve a abrir. La noche arranca cuando encaja.</summary>
        void CierraSola(float dt)
        {
            if (cerrada) return; Vector3 p = walker.transform.position; bool dentro = p.z > 34.15f && p.x > -6.6f && p.x < 3.4f && p.y > 0.2f, libre = dentro && StationFind.Flat(p - puerta.position).magnitude > 1.43f;
            if (puertaMeta != 0f) { if (!libre) { dentroT = 0f; dentroDura = Random.Range(1.5f, 2.5f); } else if ((dentroT += dt) >= dentroDura && puertaAng <= -97f) { puertaMeta = 0f; cierraV = 0f; Sfx(puertaSrc, "sfx/n8_puerta_cierra", 0.6f); } return; }
            if (p.z < 33.2f) { puertaMeta = -98f; dentroT = 0f; return; }
            if (!libre) { cierraV = 0f; return; }
            cierraV = Mathf.MoveTowards(cierraV, 120f, dt * 170f); puertaAng = Mathf.MoveTowards(puertaAng, 0f, cierraV * dt); if (puertaAng >= 0f) EntraMikel();
        }
        float dentroT, dentroDura = 2f, cierraV; internal float PuertaAng => puertaAng; internal bool Cerrando => phase == Phase.Walk && !cerrada && puertaMeta == 0f;

        void EntraMikel()
        {
            phase = Phase.Sala; phaseT = 0f; bloqueada = cerrada = true; puertaMeta = 0f; Sfx(puertaSrc, "sfx/n8_puerta_golpe", 1f);
            DFBrightness.ExtraEV = EvSala;
            StartCoroutine(Abre());
        }
        const float EvSala = 0.3f, EvMira = 0.35f;   // con Kila mirando, la sala se ve más: toda la luz encendida (fran, 31-12)

        // ------------------------------------------------------------------ Telón (los dos paños del escenario se estiran desde su borde de fuera)
        readonly Transform[] pano = new Transform[2]; readonly float[] panoK = { 1f, 1f }; internal float telon = 1f;   // 1 = abierto
        void Telones()
        {
            for (int i = 0; i < 2; i++)
            {
                var t = StationFind.Find(i == 0 ? "drape_main1" : "drape_main-1"); if (t == null) { Debug.LogWarning("[Sala] falta un paño del telón"); continue; }
                var b = t.GetComponent<Renderer>().bounds; bool izq = b.center.x < 0.06f; float borde = izq ? b.min.x : b.max.x;
                var p = new GameObject("n8_pano" + i).transform; p.position = new Vector3(borde, b.min.y, b.center.z); t.SetParent(p, true); pano[i] = p; panoK[i] = (Mathf.Abs(borde - 0.07f) + 0.06f) / b.size.x;
            }
            telon = 0f; PonTelon();
        }
        void PonTelon() { for (int i = 0; i < 2; i++) if (pano[i] != null) pano[i].localScale = new Vector3(Mathf.Lerp(panoK[i], 1f, Mathf.SmoothStep(0f, 1f, telon)), 1f, 1f); }

        // ------------------------------------------------------------------ La mesa del regidor
        internal class Mando
        {
            public string id; public int i; public Transform pieza, aguja; public Collider col; public Renderer piloto; public DFOutline.Handle linea; Vector3 pos; Quaternion rot, agujaRot; public float val = 0.5f, meta = 0.5f;
            public Mando(string id, int i)
            {
                this.id = id; this.i = i; pieza = StationFind.Find("CA_" + id); aguja = StationFind.Find("CA_aguja_" + id); piloto = StationFind.Find("CA_piloto_" + id)?.GetComponent<Renderer>();
                if (pieza == null) { Debug.LogError("[Sala] falta CA_" + id); return; }
                col = pieza.GetComponent<Collider>(); linea = DFOutline.Add(pieza.GetComponentsInChildren<Renderer>()); linea.Set(false, false); pos = pieza.position; rot = pieza.rotation; if (aguja != null) agujaRot = aguja.rotation * Quaternion.Inverse(Quaternion.Euler(0f, -28f, 0f));
                if (i == 3) val = 0f;
            }
            public void Pinta(bool apretado, float ruido)
            {
                if (pieza == null) return;
                if (i == 0) pieza.rotation = rot * Quaternion.Euler(0f, (val - 0.5f) * 270f, 0f);
                else if (i == 1) pieza.position = pos + pieza.forward * ((0.5f - val) * 0.28f);
                else if (i == 2) pieza.rotation = rot * Quaternion.Euler(apretado ? -24f : 14f, 0f, 0f);
                else pieza.position = pos - pieza.up * (apretado ? 0.022f : 0f);
                if (aguja != null) aguja.rotation = agujaRot * Quaternion.Euler(0f, Mathf.Lerp(-32f, 32f, val) + ruido, 0f);
            }
        }
        internal int agarrado = -1; Vector2 ratonAntes; float bien, aplausoBien; internal Mando[] Mandos => mandos;

        // ------------------------------------------------------------------ Locutor
        internal enum Loc { Nada, Ensaya, Pide, Baja, Vuelve, Entra }
        internal Loc loc = Loc.Nada; internal int pide = -1; internal float pideT, ensayaT; internal GameObject locutor; int modoFoco, ultima = -1; bool enBorde, porOscuro; float oscuroT, charlaT = 12f; int charla;
        internal const float Paciencia = 45f, PacienciaOscuro = 46f;


        static readonly (string id, string t)[] Peticion =
        {
            ("n8_loc_foco", "Locutor: «No me ven. Y si no me ven, no estoy. Luz, por favor.»"),
            ("n8_loc_micro", "Locutor: «¿Se me oye? Al fondo no se me oye.»"),
            ("n8_loc_telon", "Locutor: «¿Quién ha corrido el telón? El programa no ha terminado.»"),
            ("n8_loc_aplausos", "Locutor: «Han dejado de aplaudir. ¿Se han marchado?»"),
        };

        IEnumerator Abre()
        {
            yield return new WaitForSeconds(1.2f);
            string pista = Flow.Active && Flow.HasFlag("n7_doc0_real") ? " «Sesenta y cuatro, ponía en la escaleta que imprimí.»" : "";
            yield return new WaitForSeconds(Frase(voz, "n8_mikel", "Mikel: «Desde aquí los contó.»" + pista) + 0.8f);
            locutor = ArchivoNight.Spawn(ArchivoNight.LocutorPrefab, LocCasa, Quaternion.identity); Marcha.On(locutor);
            for (int i = 0; i < 3; i++) { focosOn = i + 1; Sfx(locSrc, "sfx/light_on", 0.6f); yield return new WaitForSeconds(0.45f); }
            while (telon < 1f && phase == Phase.Sala) { telon = Mathf.MoveTowards(telon, 1f, Time.deltaTime * 0.35f); PonTelon(); yield return null; }
            aplausoFijo = 0.5f; yield return new WaitForSeconds(Frase(locSrc, "n8_loc_hola", "Locutor: «Buenas noches, Kilohercio. Por fin hay alguien en control. No se me vaya.»")); aplausoFijo = 0f;
            loc = Loc.Ensaya; ensayaT = 26f; coroOn = true; kilaEn = Time.time + 62f;
        }
        internal int focosOn; float aplausoFijo;

        void TickLocutor(float dt)
        {
            if (loc == Loc.Nada || locutor == null) return;
            var m = Marcha.On(locutor);
            if (sinLuz) oscuroT += dt; else oscuroT = 0f;
            switch (loc)
            {
                case Loc.Ensaya:
                    if (sinLuz) { if (oscuroT > PacienciaOscuro && !fatal) { porOscuro = true; Baja(); } break; }
                    if ((charlaT -= dt) <= 0f && Time.time > subUntil + 1f && !kilos.Sonando) { charlaT = Random.Range(24f, 38f); string[] c = { "w_locutor_estudio", "w_locutor_control" }, t = { "Locutor: «La fila uno, vacía. La dos, también.»", "Locutor: «Quién me ha tocado los mandos.»" }; Frase(locSrc, c[charla & 1], t[charla & 1]); charla++; }
                    if ((ensayaT -= dt) <= 0f && !m.Moving && Time.time > subUntil && phase == Phase.Sala) { int q; do q = Random.Range(0, 4); while (q == ultima); Pide(q); }
                    break;
                case Loc.Pide:
                    if (!sinLuz) pideT += dt; else if (oscuroT > PacienciaOscuro) { porOscuro = true; Baja(); break; }
                    if (!enBorde && pideT > Paciencia * 0.5f) { enBorde = true; Marcha.Andar(locutor, new[] { LocBorde }, 0.7f); }
                    if (Arreglado(dt)) { Contento(); break; }
                    if (pideT > Paciencia && !m.Moving && !coroVa) Baja();
                    break;
                case Loc.Baja:
                    if (porOscuro ? !sinLuz : Arreglado(dt)) { loc = Loc.Vuelve; porOscuro = false; Frase(locSrc, "n8_loc_bien", "Locutor: «Así. Gracias. Que no se me vaya nadie.»"); Marcha.Andar(locutor, Camino(m.Now, false), 0.95f); break; }
                    if ((bajaT -= dt) <= 0f && !fatal) { loc = Loc.Entra; Marcha.Andar(locutor, Camino(m.Now, true), 0.85f); StartCoroutine(Oscuro(locutor, "EL LOCUTOR HA SUBIDO A LA SALA", "sfx/stinger_locutor")); }
                    break;
                case Loc.Vuelve:
                    if (!m.Moving) { Mira0(locutor, 0f); Descansa(); }
                    break;
            }
        }

        internal void Pide(int q)
        {
            pide = ultima = q; loc = Loc.Pide; pideT = 0f; bien = 0f; aplausoBien = 0f; var d = mandos[q];
            if (q < 2) { do d.meta = Random.Range(0.12f, 0.88f); while (Mathf.Abs(d.meta - d.val) < 0.32f); modoFoco = Random.Range(0, 3); }
            if (q == 2) StartCoroutine(CierraTelon()); if (q == 3) mandos[3].val = 0f;
            if (q == 0) Sfx(locSrc, "sfx/fuse_pop", 0.4f);
            Frase(locSrc, Peticion[q].id, Peticion[q].t);
        }
        IEnumerator CierraTelon() { float t = 0f; while (t < 1.3f && agarrado != 2) { t += Time.deltaTime; telon = Mathf.MoveTowards(telon, 0.12f, Time.deltaTime * 0.7f); PonTelon(); yield return null; } }

        bool Arreglado(float dt)
        {
            if (pide < 0 || sinLuz) return false;
            var d = mandos[pide]; bool ok = pide < 2 ? Mathf.Abs(d.val - d.meta) < 0.05f : pide == 2 ? telon > 0.985f : aplausoBien > 2.2f;
            bien = ok ? bien + dt : 0f; return bien > (pide < 2 ? 0.9f : 0.2f);
        }
        void Contento() { pide = -1; Frase(locSrc, "n8_loc_bien", "Locutor: «Así. Gracias. Que no se me vaya nadie.»"); if (enBorde) { loc = Loc.Vuelve; Marcha.Andar(locutor, new[] { LocCasa }, 0.7f); } else Descansa(); }
        void Descansa() { loc = Loc.Ensaya; pide = -1; enBorde = false; ensayaT = Random.Range(32f, 50f); }
        void Baja()
        {
            loc = Loc.Baja; bajaT = Frase(locSrc, "n8_loc_baja", "Locutor: «No se molesten. Ya subo yo.»"); if (!enBorde) { enBorde = true; Marcha.Andar(locutor, new[] { LocBorde }, 0.7f); }
        }
        float bajaT;

        // El camino del Locutor: borde del escenario, pasillo central entre butacas, por delante del cristal y hasta la puerta.
        static readonly Vector3[] Ruta = { LocCasa, LocBorde, new Vector3(0.06f, 0f, 23.75f), new Vector3(0.06f, 0f, 31.9f), new Vector3(-1.2f, 0f, 32.35f), new Vector3(-4.9f, 0f, 32.35f), PuertaFuera };
        static List<Vector3> Camino(Vector3 desde, bool sube)
        {
            int cerca = 0; float mejor = 1e9f; for (int i = 0; i + 1 < Ruta.Length; i++) { Vector3 a = Ruta[i], b = Ruta[i + 1]; float k = Mathf.Clamp01(Vector3.Dot(desde - a, b - a) / (b - a).sqrMagnitude), d = (Vector3.Lerp(a, b, k) - desde).sqrMagnitude; if (d < mejor) { mejor = d; cerca = i; } }
            var l = new List<Vector3>(); if (sube) for (int i = cerca + 1; i < Ruta.Length; i++) l.Add(Ruta[i]); else for (int i = cerca; i >= 0; i--) l.Add(Ruta[i]); return l;
        }
        static void Mira0(GameObject g, float yaw) { g.transform.rotation = Quaternion.Euler(0f, yaw, 0f); }

        /// <summary>Los tres focos. error 0 = sobre el Locutor.</summary>
        void PonFocos(float error, float t)
        {
            float e = Mathf.Abs(error);
            for (int i = 0; i < 3; i++)
            {
                bool on = i < focosOn && !sinLuz; float k = on ? 1f : 0f; Quaternion giro = Quaternion.identity;
                if (on && e > 0.045f)
                {
                    if (modoFoco == 0) k = 1f - Mathf.SmoothStep(0f, 1f, e / 0.3f);                                        // apagados
                    else if (modoFoco == 1) k = Mathf.PerlinNoise(t * 9f, i * 7.3f) > 0.32f + Mathf.Min(0.42f, e) ? 1f : 0.04f;   // parpadean
                    else giro = Quaternion.AngleAxis(error * 46f * (i == 1 ? -1f : 1f), Vector3.up);                       // se desvían
                }
                if (foco[i] != null) { foco[i].enabled = k > 0.01f; foco[i].intensity = focoI[i] * k; foco[i].transform.rotation = giro * focoRot[i]; }
                if (cabeza[i] != null) cabeza[i].rotation = giro * cabezaRot[i];
                Emite(lente[i], new Color(1f, 0.9f, 0.7f), 3f * k);
            }
        }
        static MaterialPropertyBlock mpb;
        static void Emite(Renderer r, Color c, float k) { if (r == null) return; mpb ??= new MaterialPropertyBlock(); mpb.SetColor("_EmissiveColor", c * DFLight.EmissionNits(k)); r.SetPropertyBlock(mpb); }

        // La mesa de mezclas es ambiente: las agujas y los pilotos van con lo que suena por la línea del Locutor.
        class Aguja { public Transform t; public Quaternion rot; public float v, gana; }
        readonly List<Aguja> mzAgujas = new List<Aguja>(); readonly List<Renderer> mzLuces = new List<Renderer>(), mzPilotos = new List<Renderer>(), mzVu = new List<Renderer>(); readonly float[] mzOnda = new float[256]; float mzNivel; bool mzApagada;
        void Mezclas()
        {
            for (int i = 0; i < 12; i++) { var t = StationFind.Find("CA_mz_aguja" + i); if (t != null) mzAgujas.Add(new Aguja { t = t, rot = t.rotation, gana = 0.65f + 0.35f * Mathf.Sin(i * 2.7f) }); var v = StationFind.Find("CA_mz_vu" + i)?.GetComponent<Renderer>(); if (v != null) mzVu.Add(v); }
            for (int i = 0; i < 20; i++) { var l = StationFind.Find("CA_mz_luz" + i)?.GetComponent<Renderer>(); if (l != null) mzLuces.Add(l); var p = StationFind.Find("CA_mz_piloto" + i)?.GetComponent<Renderer>(); if (p != null) mzPilotos.Add(p); }
        }
        readonly List<Renderer> botonesLuz = new List<Renderer>();
        void TickMezclas(float dt)
        {
            float suma = 0f; if (!sinLuz) { if (locSrc.isPlaying) { locSrc.GetOutputData(mzOnda, 0); foreach (float o in mzOnda) suma += o * o; } if (aplausoSrc.isPlaying) suma += aplausoSrc.volume * 0.9f; }
            float nivel = Mathf.Clamp01(Mathf.Sqrt(suma / mzOnda.Length) * 7f); mzNivel = Mathf.Lerp(mzNivel, nivel, 1f - Mathf.Exp(-dt * (nivel > mzNivel ? 22f : 6f)));
            for (int i = 0; i < mzAgujas.Count; i++) { var a = mzAgujas[i]; float q = sinLuz ? 0f : Mathf.Clamp01(mzNivel * a.gana + 0.05f + 0.03f * Mathf.Sin(Time.time * (3f + i * 0.4f) + i)); a.v = Mathf.Lerp(a.v, q, 1f - Mathf.Exp(-dt * 14f)); a.t.rotation = a.rot * Quaternion.Euler(0f, 0f, Mathf.Lerp(-46f, 40f, a.v)); }
            for (int i = 0; i < mzPilotos.Count; i++) { bool on = !sinLuz && (mzNivel > 0.12f + (i % 5) * 0.13f || i % 4 == 0); Emite(mzPilotos[i], i % 5 == 1 ? new Color(1f, 0.16f, 0.06f) : new Color(0.3f, 1f, 0.35f), on ? 1.1f : 0.01f); }
            if (mzApagada == sinLuz) return; mzApagada = sinLuz; foreach (var l in new[] { mzLuces, mzVu }) foreach (var r in l) if (sinLuz) Emite(r, Color.black, 0f); else r.SetPropertyBlock(null);
        }

        void TickMesa(float dt)
        {
            TickMezclas(dt); foreach (var b in botonesLuz) Emite(b, new Color(1f, 0.08f, 0.04f), sinLuz || oscuraKila ? 0f : 0.12f); DFBrightness.ExtraEV = pollo == Pollo.Asoma && kila.activeSelf || pollo == Pollo.Lanza ? EvMira : EvSala;
            bool puede = modo == Modo.Mesa && asiento >= 1f && !Quieta && !sinLuz && !CodeNotebook.IsOpen; Vector2 raton = Input.mousePosition; int encima = -1;
            if (puede && agarrado < 0) { var ray = cam.ScreenPointToRay(raton); float mejor = 9f; foreach (var d in mandos) if (d.col != null && d.col.Raycast(ray, out var h, 6f) && h.distance < mejor) { mejor = h.distance; encima = d.i; } if (encima >= 0 && Input.GetMouseButtonDown(0)) { agarrado = encima; ratonAntes = raton; Sfx(sfx, "sfx/toggle_0", 0.4f); } }
            if (!puede || !Input.GetMouseButton(0)) agarrado = -1;
            Vector2 mov = agarrado >= 0 ? (raton - ratonAntes) / Screen.height : Vector2.zero; ratonAntes = raton;
            if (agarrado == 0) mandos[0].val = Mathf.Clamp01(mandos[0].val + mov.x * 1.1f);
            if (agarrado == 1) mandos[1].val = Mathf.Clamp01(mandos[1].val + mov.y * 1.6f);
            if (agarrado == 2 && telon < 1f) { telon = Mathf.MoveTowards(telon, 1f, dt * 0.22f); PonTelon(); }
            mandos[2].val = telon;
            var ap = mandos[3]; ap.val = agarrado == 3 ? Mathf.Min(1f, ap.val + dt * 0.42f) : Mathf.Max(0f, ap.val - dt * 0.16f);
            if (pide == 3 && !Quieta) { if (ap.val > 0.55f && ap.val < 0.9f) aplausoBien += dt; else if (ap.val >= 0.97f) aplausoBien = 0f; }
            for (int i = 0; i < 4; i++)
            {
                var d = mandos[i]; float e = i < 2 ? Mathf.Abs(d.val - d.meta) : 0f; bool pedido = pide == i && !sinLuz;
                d.Pinta(agarrado == i, sinLuz ? 0f : i == 1 && e > 0.05f ? Random.Range(-9f, 9f) * Mathf.Min(1f, e * 3f) : Mathf.Sin(Time.time * 7f + i) * 1.1f); if (sinLuz && d.aguja != null) d.Pinta(false, Mathf.Lerp(32f, -32f, d.val) - 32f);
                d.linea?.Set(puede && (encima == i || agarrado == i), true);
                Emite(d.piloto, new Color(1f, 0.16f, 0.06f), pedido && Mathf.Repeat(Time.time, pideT > Paciencia * 0.6f ? 0.32f : 0.8f) < (pideT > Paciencia * 0.6f ? 0.16f : 0.4f) ? 2.4f : 0.02f);
                // tocar sin que lo pida también se nota
                if (i < 2 && loc == Loc.Ensaya && !sinLuz && e > 0.14f && agarrado < 0) { float meta = d.meta; Pide(i); d.meta = meta; modoFoco = 2; }
            }
            PonFocos(mandos[0].val - mandos[0].meta, Time.time);
            float mic = Mathf.Abs(mandos[1].val - mandos[1].meta); Vol(pitidoSrc, sinLuz || mic < 0.05f || Quieta ? 0f : 0.05f + mic * 0.22f); pitidoSrc.pitch = 0.8f + mic * 0.7f;
            Vol(aplausoSrc, sinLuz ? 0f : Mathf.Max(aplausoFijo, ap.val * 0.7f)); aplausoSrc.pitch = ap.val > 0.92f ? 1.12f : 1f;
        }
        static void Vol(AudioSource s, float v) { if (s == null || s.clip == null) return; s.volume = Mathf.MoveTowards(s.volume, v, Time.deltaTime * 1.6f); if (s.volume > 0.001f) { if (!s.isPlaying) s.Play(); } else if (s.isPlaying) s.Stop(); }

        // ------------------------------------------------------------------ El Coro, en el archivo
        internal float coroP; internal bool coroOn, coroVa; internal GameObject coro; internal float coroEspera = 14f; Camera camCoro; RenderTexture rtCoro; float camCoroT; readonly Transform[] cortina = new Transform[2]; readonly Vector3[] cortinaBase = new Vector3[2]; CoroPoser poser;
        internal const float CoroTarda = 100f;
        // 1-1-2027, fran: «no quiero que se escuche al Coro por la pantalla; solo cuando está ya en la última fase, y a lo lejos, desde su habitación».
        // El panel es mudo. Con la cortina atrás (coroP 0,75: quedan 25 s) canta en el archivo, al otro lado del estudio, y va subiendo hasta 0,83.
        internal const float CoroCanta = 0.75f, CoroLleno = 0.83f, CoroVolumen = 0.35f; float coroCalla;
        internal AudioSource CoroVoz => coroSrc;
        void CantaLejos(float dt)
        {
            coroCalla = cantando ? 2f : coroCalla - dt;      // nunca a la vez que el canto del 873
            float v = cantando || coroCalla > 0f || sinLuz || coroVa || fatal ? 0f : CoroVolumen * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CoroCanta, CoroLleno, coroP));
            coroSrc.volume = Mathf.MoveTowards(coroSrc.volume, v, dt * (v > coroSrc.volume ? 0.08f : 4f));
            if (coroSrc.volume > 0.001f) { if (!coroSrc.isPlaying) coroSrc.Play(); } else if (coroSrc.isPlaying) coroSrc.Stop();
        }
        void MontaCoro()
        {
            if (coro != null || ArchivoNight.CoroPrefab == null) return;
            coro = ArchivoNight.Spawn(ArchivoNight.CoroPrefab, CoroDentro, Quaternion.Euler(0f, 30f, 0f)); var modelo = coro.transform.GetChild(0).gameObject; CoroSpringBones.Setup(modelo); poser = modelo.AddComponent<CoroPoser>();
            cortina[0] = StationFind.Find("Curtain_archivo_left"); cortina[1] = StationFind.Find("Curtain_archivo_right"); for (int i = 0; i < 2; i++) if (cortina[i] != null) cortinaBase[i] = cortina[i].localScale;
            var ojo = StationFind.Find("CCTV_archivo"); var g = new GameObject("n8_cam_coro"); g.transform.position = ojo != null ? ojo.position : new Vector3(1.02f, 2.92f, 17.29f); g.transform.rotation = Quaternion.LookRotation(new Vector3(-1.95f, 1.35f, 12.4f) - g.transform.position);
            rtCoro = new RenderTexture(432, 256, 24, RenderTextureFormat.ARGB32) { name = "n8_coro" }; camCoro = g.AddComponent<Camera>(); camCoro.fieldOfView = 42f; camCoro.nearClipPlane = 0.1f; camCoro.farClipPlane = 14f; camCoro.useOcclusionCulling = false; DFRender.SetupCctvCamera(camCoro); camCoro.targetTexture = rtCoro; camCoro.enabled = false;
            poser.target = g.transform; if (matCoro != null) matCoro.SetTexture("_EmissiveColorMap", rtCoro);
            var lg = new GameObject("n8_luz_archivo"); lg.transform.SetPositionAndRotation(new Vector3(-0.3f, 2.7f, 15.2f), Quaternion.LookRotation(new Vector3(-1.7f, -1.6f, -2.8f))); luzCoro = DFLight.Add(lg, LightType.Spot, 6f); luzCoro.spotAngle = 118f; luzCoro.innerSpotAngle = 20f; luzCoro.range = 7f; luzCoro.color = new Color(0.72f, 0.82f, 1f); luzCoro.shadows = LightShadows.None;
        }
        Light luzCoro;

        void TickCoro(float dt)
        {
            if (!coroOn) return; MontaCoro(); if (coro == null) return;
            if (!sinLuz && !coroVa && phase == Phase.Sala && !Quieta) { if (coroEspera > 0f) coroEspera -= dt; else if (coroP < 1f && (coroP < 0.97f || loc != Loc.Baja && loc != Loc.Entra)) coroP = Mathf.Min(1f, coroP + dt / CoroTarda); }
            float abre = Mathf.Lerp(1.22f, 0.5f, Mathf.InverseLerp(0.12f, 0.6f, coroP)); for (int i = 0; i < 2; i++) if (cortina[i] != null) cortina[i].localScale = new Vector3(cortinaBase[i].x * abre, cortinaBase[i].y, cortinaBase[i].z);
            if (!coroVa)
            {
                coro.transform.position = Vector3.Lerp(CoroDentro, CoroFuera, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.95f, coroP)));
                poser.pose = coroP < 0.3f ? CoroPoser.Pose.Idle : coroP < 0.7f ? CoroPoser.Pose.Peek : CoroPoser.Pose.Out;
                if (coroP >= 1f && !fatal && !Quieta) { coroVa = true; StartCoroutine(Oscuro(coro, "EL CORO HA ENTRADO EN LA SALA", "sfx/stinger_coro")); }
            }
            CantaLejos(Time.deltaTime);
            // la pantalla: solo se dibuja si Mikel la puede ver, y pocas veces por segundo
            Vector3 d = pantallaCoro.bounds.center - cam.transform.position; bool vista = !sinLuz && (modo == Modo.Libre || modo == Modo.Coro) && d.magnitude < 9f && Vector3.Dot(cam.transform.forward, d.normalized) > 0.35f;
            camCoroT += dt; bool toca = vista && camCoroT > 0.11f; if (toca) camCoroT = 0f; camCoro.enabled = toca; luzCoro.enabled = vista;
            float ruido = fogonazo > 0f ? 5f : 1f; fogonazo = Mathf.Max(0f, fogonazo - dt);
            matCoro.SetColor("_EmissiveColor", sinLuz && fogonazo <= 0f ? Color.black : Color.white * (DFLight.EmissionNits(1.4f) * ruido * (0.92f + 0.08f * Mathf.Sin(Time.time * 47f))));
            Emite(pilotoCoro, new Color(1f, 0.16f, 0.06f), sinLuz ? 0f : coroP > 0.7f && Mathf.Repeat(Time.time, 0.5f) < 0.25f ? 2.4f : coroP > 0.3f ? 0.8f : 0.05f);
            botonHundido = Mathf.MoveTowards(botonHundido, 0f, dt * 0.12f); if (botonCoro != null) botonCoro.position = botonCoroPos + Vector3.right * botonHundido;
        }
        float fogonazo;

        internal void Sobrecarga()
        {
            botonHundido = 0.03f; Sfx(sfx, "sfx/toggle_1", 0.8f); if (sinLuz || coroVa) return;
            StartCoroutine(Salta());
        }
        IEnumerator Salta()
        {
            fogonazo = 0.35f; Sfx(sfx, "sfx/fuse_pop", 1f); coroP = 0f; coroEspera = 16f;
            yield return new WaitForSeconds(0.3f);
            if (phase == Phase.Sala) Apagon();
        }
        void Apagon()
        {
            sinLuz = kilos.SinLuz = true; oscuroT = 0f;      // Kila no se entera: sigue contando y asomándose a oscuras (fran, 1-1)
            Linterna(); Sfx(sfx, "sfx/powerdown", 0.9f); zumboSrc.Stop(); AplicaLuz();
            if (!avisoLuz) { avisoLuz = true; StartCoroutine(Luego(1.6f, () => Frase(voz, "n8_salta", "Mikel: «Ha saltado la luz. El ordenador aguanta.»"))); }
        }
        bool avisoLuz;
        void VuelveLaLuz() { sinLuz = kilos.SinLuz = false; Sfx(sfx, "sfx/fuse_on", 0.9f); Sfx(sfx, "sfx/light_on", 0.8f); zumboSrc.Play(); AplicaLuz(); }
        IEnumerator Luego(float t, System.Action a) { yield return new WaitForSeconds(t); a(); }

        /// <summary>Las luces de la sala: apagón, o apagadas mientras Kila canta.</summary>
        bool oscuraKila;
        void AplicaLuz()
        {
            foreach (var l in sala) { bool pantalla = l.name == "CA_l_pc"; bool señal = l.name == "CA_l_salida" || l.name == "CA_l_coro"; l.enabled = pantalla || !sinLuz && (señal || !oscuraKila); }
            foreach (var r in tubos) { if (sinLuz || oscuraKila) Emite(r, Color.black, 0f); else r.SetPropertyBlock(null); }
            DFBrightness.Blackout = sinLuz || oscuraKila ? 1f : 0f;
        }

        // ------------------------------------------------------------------ Alguien entra: ya no hay vuelta atrás
        // 1-1-2027, fran: «quiero que si fallas el Coro o el Locutor todo se quede a oscuras y luego te salte un screamer».
        // Y: «desde el primer momento que va a por ti la luz se va de todo el edificio, y después de irse, al momento, tu linterna falla».
        // No es el apagón de la sobrecarga: aquí se apaga también el ordenador, la linterna falla y solo se le oye a él acercarse desde la puerta.
        internal enum Fin1 { No, Linterna, Negro, Susto }
        internal Fin1 fin1; internal bool fatal; bool cazado; float cabezaGiro; Transform cabezaSusto;
        const int CapaSusto = 30;   // la misma capa libre que usa Jumpscare
        IEnumerator Oscuro(GameObject quien, string texto, string golpe)
        {
            fatal = true; CancelaKila(); bool esCoro = quien == coro; CodeNotebook.Close(); Levanta();
            // 1) se va la luz de todo el edificio; queda la linterna
            fin1 = Fin1.Linterna; sinLuz = kilos.SinLuz = true; sub = null; kilaSubUntil = 0f; agarrado = -1; mirando = null; foreach (var c in cosas) c.linea.Set(false, false); foreach (var d in mandos) d.linea?.Set(false, false);
            Calla(); Sfx(sfx, "sfx/powerdown", 1f); AplicaLuz(); ApagaTodo(); Linterna();
            yield return new WaitForSeconds(Random.Range(1.1f, 1.8f)); while (modo != Modo.Libre) yield return null;
            // 2) y falla: dos o tres bajones desiguales, sin parpadeo rápido, y se apaga
            for (int i = Random.Range(2, 4); i > 0; i--) { Sfx(sfx, "sfx/click_1", 0.5f); walker.Fallo = Random.Range(0.02f, 0.12f); yield return new WaitForSeconds(Random.Range(0.14f, 0.24f)); walker.Fallo = Random.Range(0.45f, 0.8f); yield return new WaitForSeconds(Random.Range(0.3f, 0.6f)); }
            walker.Fallo = 0f; Sfx(sfx, "sfx/click_2", 0.6f); yield return new WaitForSeconds(0.25f);
            // 3) a oscuras, hasta que llega
            cazado = true; walker.enabled = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            fin1 = Fin1.Negro; DFBrightness.Blackout = 0f; DFBrightness.ExtraEV = 0f;
            var mudos = new List<AudioSource>(); foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (!a.mute) { a.mute = true; mudos.Add(a); }
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false; if (camCoro != null) camCoro.enabled = false;
            float dura = Random.Range(OscuroDura.x, OscuroDura.y), t = 0f, paso = 0.5f, aire = esCoro ? 0.4f : 1.6f; int n = 0; bool listo = false, abre = false;
            Vector3 yo = StationFind.Flat(walker.transform.position), puerta = StationFind.Flat(PuertaDentro), lado = StationFind.Flat(puerta - yo).normalized; yo.y = puerta.y = Suelo + 1.2f;
            if (lado.sqrMagnitude < 0.1f) lado = Vector3.forward;
            var pies = Fuente("n8_pies", puerta, false, 1.6f, 18f, 1f); var boca = Fuente("n8_boca", puerta, false, 1.3f, 16f, 1f);
            for (; t < dura; t += Time.deltaTime)
            {
                float abierta = dura * 0.38f; Vector3 aqui = t < abierta ? Vector3.Lerp(puerta + new Vector3(3.2f, 0f, -2f), puerta, t / abierta) : Vector3.Lerp(puerta, yo + lado * 0.7f, Mathf.SmoothStep(0f, 1f, (t - abierta) / (dura - 0.35f - abierta)));
                if (!abre && t > abierta) { abre = true; Sfx(boca, "sfx/door_open", 0.8f); } pies.transform.position = aqui + Vector3.down * 1.1f; boca.transform.position = aqui + Vector3.up * 0.3f;
                if (!esCoro && t > paso && t < dura - 0.4f) { paso += 0.52f; Sfx(pies, "sfx/step_A_" + n++ % 3, 1f); }              // el Locutor pisa; el Coro no tiene pies: solo se le oye respirar
                if (t > aire && t < dura - 0.5f) { aire += 2.2f; boca.pitch = esCoro ? 0.72f : 0.95f; Sfx(boca, "sfx/respira", esCoro ? 1f : 0.7f); }
                if (!listo && modo == Modo.Libre && t > 0.8f) { listo = true; PreparaSusto(quien, esCoro, lado); }
                yield return null;
            }
            // 4) ya está encima: se para, y nada avisa de cuándo (fran, 1-1-2027: «una vez llegan a ti, que tarde un tiempo aleatorio entre 3 y 1 s en matarte»)
            llegoAt = Time.time; float espera = Random.Range(Encima.x, Encima.y), ruido = Random.value < 0.6f ? Random.Range(0.25f, Encima.y) : 99f; boca.transform.position = pies.transform.position = yo + lado * 0.45f + Vector3.up * 0.25f;
            for (t = 0f; t < espera; t += Time.deltaTime) { if (t > ruido) { ruido = 99f; boca.pitch = esCoro ? 0.66f : 0.85f; if (Random.value < 0.6f) Sfx(boca, "sfx/respira", 0.45f); else Sfx(pies, "sfx/step_A_1", 0.18f); } yield return null; }
            esperaMuerte = Time.time - llegoAt; pies.Stop(); boca.Stop(); while (modo != Modo.Libre) yield return null; if (!listo) { PreparaSusto(quien, esCoro, lado); yield return null; }
            // el susto: su modelo, de golpe y encima
            foreach (var a in mudos) if (a != null) a.mute = false; Susto.Sonar(Night.Clip(golpe)); fin1 = Fin1.Susto; Quaternion giro = cam.transform.rotation; if (sustoLuz != null) sustoLuz.enabled = true;
            for (t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.22f), 3f), s = 3f * (1f - t / 1.3f); PonSusto(quien, esCoro, Mathf.Lerp(1.6f, esCoro ? 0.62f : 0.5f, k), giro);
                cabezaGiro = Mathf.Lerp(0f, esCoro ? 9f : 24f, Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.16f)) + Mathf.Sin(t * 47f) * 2.2f * k; cam.transform.rotation = giro * Quaternion.Euler(Random.Range(-s, s), Random.Range(-s, s), Random.Range(-s, s) * 0.6f); yield return null;
            }
            cam.transform.rotation = giro; Muere(texto, null);
        }

        /// <summary>Segundos a oscuras, desde que se apaga la linterna hasta que llega a Mikel (mínimo y máximo).</summary>
        internal static readonly Vector2 OscuroDura = new Vector2(4.5f, 6.5f);
        /// <summary>Lo que tarda en matar cuando ya ha llegado, a oscuras y quieto.</summary>
        internal static readonly Vector2 Encima = new Vector2(1f, 3f); internal float llegoAt, esperaMuerte;
        /// <summary>Todas las luces del edificio menos las que lleva Mikel, y todo lo que brilla solo (pantallas, pilotos, rótulos).</summary>
        void ApagaTodo()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (!l.transform.IsChildOf(walker.transform)) l.enabled = false; if (camCoro != null) camCoro.enabled = false;
            mpb ??= new MaterialPropertyBlock();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.transform.IsChildOf(walker.transform)) continue; bool brilla = r.HasPropertyBlock(), plano = false;
                foreach (var m in r.sharedMaterials) if (m != null) { plano |= m.HasProperty("_UnlitColor"); brilla |= m.HasProperty("_EmissiveColor") && m.GetColor("_EmissiveColor").maxColorComponent > 0.001f; }
                if (!brilla && !plano) continue; r.GetPropertyBlock(mpb); mpb.SetColor("_EmissiveColor", Color.black); if (plano) mpb.SetColor("_UnlitColor", Color.black); r.SetPropertyBlock(mpb); mpb.Clear();
            }
        }
        /// <summary>A oscuras Mikel saca la linterna si la llevaba guardada (F).</summary>
        void Linterna() { var h = walker.GetComponent<FirstPersonHands>(); if (h != null && walker.HasFlashlight) h.Encender(); }
        /// <summary>Sentado a la mesa o al panel del Coro sin luz, la linterna alumbra lo que tiene delante. El ordenador se ve solo.</summary>
        void LuzSentado()
        {
            var l = walker.Flashlight; if (modo == Modo.Libre || l == null || fin1 != Fin1.No) return;
            bool on = walker.HasFlashlight && (sinLuz || oscuraKila) && modo != Modo.Ordenador; if (l.enabled != on) l.enabled = on;
            if (on) l.transform.SetPositionAndRotation(cam.transform.position + cam.transform.right * 0.25f - cam.transform.up * 0.12f, Quaternion.LookRotation(cam.transform.forward - cam.transform.up * (modo == Modo.Mesa ? 0.15f : 0f)));
        }

        Light sustoLuz; float caraAlto = 1.5f;
        /// <summary>A oscuras: Mikel, de cara a la puerta; el que viene, delante de él, y la cámara solo dibuja al que viene.</summary>
        void PreparaSusto(GameObject quien, bool esCoro, Vector3 lado)
        {
            cam.transform.rotation = Quaternion.LookRotation(lado); cam.fieldOfView = 60f; Marcha.Parar(quien); if (!quien.activeSelf) quien.SetActive(true);
            quien.transform.SetPositionAndRotation(cam.transform.position + lado * 1.6f + Vector3.down * 1.5f, Quaternion.LookRotation(-lado));
            if (esCoro) { poser.target = cam.transform; poser.pose = CoroPoser.Pose.Lunge; }
            float alto = 0f; foreach (var r in quien.GetComponentsInChildren<Renderer>()) if (r.enabled) alto = Mathf.Max(alto, r.bounds.max.y - quien.transform.position.y); caraAlto = (alto > 1f && alto < 3.2f ? alto : 1.88f) * (esCoro ? 0.85f : 0.8f);
            cabezaSusto = StationFind.FindDeep(quien.transform, "head");
            var g = new GameObject("n8_luz_susto"); sustoLuz = DFLight.Add(g, LightType.Point, 0.6f); DFLight.SetLegacy(sustoLuz, 0.6f); sustoLuz.range = 3f; sustoLuz.color = new Color(1f, 0.85f, 0.75f); sustoLuz.shadows = LightShadows.None; sustoLuz.enabled = false;
            foreach (var x in quien.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = CapaSusto; cam.cullingMask = 1 << CapaSusto;
            var hd = cam.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); if (hd != null) { hd.clearColorMode = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.ClearColorMode.Color; hd.backgroundColorHDR = Color.black; }
            PonSusto(quien, esCoro, 1.6f, cam.transform.rotation);
        }
        void PonSusto(GameObject quien, bool esCoro, float lejos, Quaternion giro)
        {
            Vector3 f = giro * Vector3.forward, p = cam.transform.position; quien.transform.SetPositionAndRotation(p + f * lejos + Vector3.down * caraAlto, Quaternion.LookRotation(-f));
            if (sustoLuz != null) sustoLuz.transform.position = p + f * (lejos - 0.55f) + Vector3.up * 0.15f;
        }
        void LateUpdate() { if (fin1 == Fin1.Susto && cabezaSusto != null) Marcha.Turn(cabezaSusto, cabezaGiro, cam.transform.forward); }   // después de Marcha, que deja la cabeza en reposo

        // ------------------------------------------------------------------ Kila, por la placa rota del techo
        internal enum Pollo { Fuera, Aviso, Canta, Asoma, Mete, SeVa, Lanza }
        internal Pollo pollo = Pollo.Fuera; internal GameObject kila; internal float kilaEn = float.PositiveInfinity, polloT; internal KilaManos manos; /* los dos cables que cuelgan: ahí no se apoya */ static readonly Vector2[] Estorba = { new Vector2(-0.39f, 0.46f), new Vector2(0.39f, -0.46f) }; internal int vuelta, vueltas; internal bool kilaEsta => pollo != Pollo.Fuera && pollo != Pollo.Aviso;
        Light kilaLuz; AudioLowPassFilter kilaSorda; int dicho; float miraDur, gracia, ruidoEn, pasoEn; internal float cuentaDur; readonly float[] diceEn = new float[3]; Vector2 ejes;
        /// <summary>Kila se está asomando: ni Mikel ni los otros dos se mueven. Mientras cuenta escondida, sí.</summary>
        internal bool Quieta => pollo == Pollo.Asoma || pollo == Pollo.Lanza;
        internal bool Estricta => pollo == Pollo.Asoma && gracia <= 0f;
        /// <summary>Lo que tarda en contar hasta «pollito inglés», en segundos (mínimo y máximo de cada ronda). Eran 2,35; el 1-1-2027 se probó con 9-14 y a fran le pareció demasiado.</summary>
        internal static readonly Vector2 Cuenta = new Vector2(5f, 8f);
        /// <summary>Lo que pasa asomada, desde «pollito inglés» hasta que empieza a meterse.</summary>
        internal static readonly Vector2 Mirada = new Vector2(3.6f, 6.1f);
        /// <summary>Desde que empieza a decir «pollito» hasta que ve de verdad.</summary>
        internal const float Margen = 1.1f;
        static readonly (string id, string t)[] Cancion = { ("n8_kila_un", "Kila: «Un…»"), ("n8_kila_dos", "Kila: «Dos…»"), ("n8_kila_tres", "Kila: «Tres…»"), ("n8_kila_pollito", "Kila: «¡Pollito inglés!»") };
        internal const float Clava = 0.6f;                 // lo que se queda fija en Mikel antes de lanzarse
        const float Sale = 0.35f;                          // de «pollito» a que asoma

        // Los dos cables del agujero cuelgan de su caja y su grapa; se mecen cuando Kila sale o se mete.
        Transform[] cables; Quaternion[] cablesRot; float mece, meceT;
        void Cables(float dt)
        {
            if (cables == null) { cables = new[] { StationFind.Find("CA_cable_0"), StationFind.Find("CA_cable_1") }; cablesRot = new Quaternion[2]; for (int i = 0; i < 2; i++) if (cables[i] != null) cablesRot[i] = cables[i].rotation; }
            bool sacude = (pollo == Pollo.Asoma || pollo == Pollo.Mete || pollo == Pollo.Lanza) && polloT > 0.3f && polloT < 0.7f; mece = sacude ? Mathf.MoveTowards(mece, 1f, dt * 5f) : mece * Mathf.Exp(-dt * 0.55f); meceT += dt;
            for (int i = 0; i < 2; i++) if (cables[i] != null) { float a = (0.25f + 3.2f * mece) * Mathf.Sin(meceT * (2.5f + i * 0.5f) + i * 2f); cables[i].rotation = Quaternion.Euler(a, 0f, a * 0.6f) * cablesRot[i]; }
        }

        void TickKila(float dt)
        {
            Cables(dt);
            if (pollo == Pollo.Fuera)
            {
                if (Time.time < kilaEn || fatal || phase != Phase.Sala || coroP > 0.9f || CodeNotebook.IsOpen || loc == Loc.Baja || loc == Loc.Nada || TodoHecho || cantando) return;
                PasaKila(Pollo.Aviso); Techea(1f); StartCoroutine(Polvo()); return;
            }
            if (CodeNotebook.IsOpen && pollo != Pollo.Asoma && pollo != Pollo.Lanza) return;      // con la libreta abierta, espera
            polloT += dt; gracia = Mathf.Max(0f, gracia - dt);
            if (kila != null && kila.activeSelf)
            {
                Vector3 c = Rostro; kilaSrc.transform.position = c; Vector3 l = c + StationFind.Flat(cam.transform.position - c).normalized * 1.2f + new Vector3(0f, -0.9f, 0f); kilaLuz.transform.SetPositionAndRotation(l, Quaternion.LookRotation(c - l)); MiraCabeza(dt);
            }
            switch (pollo)
            {
                case Pollo.Aviso:
                    if (polloT > 1.1f && polloT - dt <= 1.1f) { Techea(1f); StartCoroutine(Polvo()); }
                    if (polloT > 2.1f)
                    {
                        if (kila == null) { kila = ArchivoNight.Spawn(Resources.Load<GameObject>("Props/Kila8/kila8"), Boca + Vector3.up * Dentro, Reves(0f)); Marcha.On(kila).techo = true; manos = KilaManos.On(kila); manos.Golpe = i => { Sfx(techoSrc, "sfx/n8_kila_palma_" + i, 0.9f); StartCoroutine(Polvo()); mece = Mathf.Max(mece, 0.5f); }; kilaCabeza = StationFind.FindDeep(kila.transform, "head"); var g = new GameObject("n8_luz_kila"); kilaLuz = DFLight.Add(g, LightType.Spot, 0.16f); kilaLuz.spotAngle = 60f; kilaLuz.range = 5f; kilaLuz.color = new Color(0.62f, 0.72f, 0.95f); kilaLuz.shadows = LightShadows.None; }
                        kila.SetActive(false); kilaLuz.enabled = false; vuelta = 0; vueltas = soloVisita ? 1 : Random.Range(2, 5); Canta();
                    }
                    break;
                case Pollo.Canta:  // escondida: voz sorda, ruidos y algo de polvo; cada número cuando le da la gana
                    if (dicho < 3 && polloT >= diceEn[dicho]) Dice(dicho++);
                    if (polloT >= ruidoEn) { ruidoEn = polloT + Random.Range(1.4f, 4.2f); Techea(Random.Range(0.35f, 0.8f)); if (Random.value < 0.4f) StartCoroutine(Polvo()); }
                    if (polloT >= cuentaDur && agarraLibre) { PasaKila(Pollo.Asoma); gracia = Margen; miraDur = Random.Range(Mirada.x, Mirada.y); Dice(3); }
                    break;
                case Pollo.Asoma:  // de golpe, y se queda con medio cuerpo dentro, con las palmas apoyadas por fuera
                    if (polloT < Sale) break;
                    if (!kila.activeSelf) { kila.SetActive(true); Marcha.On(kila); yawCentro = YawA(cam.transform.position, Hueco); manos.Escondete(); manos.Sal(Boca, Quaternion.Euler(0f, yawCentro, 0f) * Quaternion.Euler(0f, 0f, 180f), Estorba); kila.transform.SetPositionAndRotation(Boca + Vector3.up * Dentro, Reves(YawA(cam.transform.position, Hueco))); cabezaAng = Vector2.zero; otea = cuerpo = cuerpoV = 0f; oteos = 0; oteaLado = Random.value < 0.5f ? 1f : -1f; oteaEn = Random.Range(1.35f, 1.75f); kilaLuz.enabled = true; kilaSorda.cutoffFrequency = 22000f; oscuraKila = false; AplicaLuz(); Sfx(sfx, "sfx/light_on", 0.8f); Sfx(kilaSrc, "sfx/body_thud", 0.6f); StartCoroutine(Polvo()); }
                    Otea(dt); manos.Pasa(dt); float y = manos.Alto, tiembla = Mathf.Exp(-(polloT - Sale) * 3.5f);
                    kila.transform.SetPositionAndRotation(Boca + Vector3.up * y, Reves(yawKila) * Quaternion.Euler(Mathf.Sin(polloT * 11f) * 2f * tiembla, 0f, Mathf.Sin(polloT * 8f) * 2f * tiembla)); if (polloT > Sale + 0.7f) Marcha.Clavar(kila, true);
                    if (polloT > Sale + 0.3f && Movido(dt)) { Lanzate(); break; }
                    if (polloT >= miraDur) { Marcha.Clavar(kila, false); PasaKila(Pollo.Mete); manos.Vuelve(); Techea(0.7f); }
                    break;
                case Pollo.Mete:
                    manos.Pasa(dt); kila.transform.SetPositionAndRotation(Boca + Vector3.up * manos.Alto, Reves(yawKila));
                    if (polloT < KilaManos.Mete) break;
                    manos.Escondete(); kila.SetActive(false); kilaLuz.enabled = false; if (++vuelta < vueltas) Canta(); else Marchate();
                    break;
                case Pollo.SeVa:   // por encima del pladur, alejándose
                    if (polloT >= pasoEn) { pasoEn += 0.52f; techoSrc.transform.position = TechoCasa + new Vector3(1.1f, 0.2f, 0.55f) * polloT; Techea(0.9f - polloT * 0.14f); }
                    if (polloT > 3.6f) { techoSrc.transform.position = TechoCasa; pollo = Pollo.Fuera; kilaEn = Time.time + Random.Range(55f, 130f); }
                    break;
                case Pollo.Lanza:  // sale entera y de golpe hacia Mikel; la cámara se vuelve hacia ella, también sentado
                    Vector3 yo = cam.transform.position; float baja = Mathf.Clamp01((polloT - Clava) / 0.2f), va = Mathf.Clamp01((polloT - Clava - 0.08f) / 0.24f); baja *= baja; va *= va;
                    kila.transform.rotation = Reves(Mathf.LerpAngle(yawKila, YawA(yo, caeDe), Mathf.SmoothStep(0f, 1f, polloT / 0.22f))) * Quaternion.Euler(-16f * va, 0f, 0f);
                    Vector3 desde = StationFind.Flat(caeDe - yo); desde = desde.sqrMagnitude > 0.01f ? desde.normalized : -StationFind.Flat(caeRot * Vector3.forward).normalized;
                    Vector3 fin = kila.transform.position + (yo + desde * 0.62f + Vector3.down * 0.02f - Rostro); kila.transform.position = new Vector3(Mathf.Lerp(caeDe.x, fin.x, va), Mathf.Lerp(caeDe.y, fin.y, baja), Mathf.Lerp(caeDe.z, fin.z, va));
                    caeRot = Quaternion.Slerp(caeRot, Quaternion.LookRotation(Rostro - yo), 1f - Mathf.Exp(-dt * 13f)); cam.transform.rotation = caeRot; cam.fieldOfView = Mathf.Lerp(caeFov, 60f, Mathf.Clamp01(polloT / 0.35f));
                    manos.Pasa(dt); manos.Presa = polloT > Clava;
                    if (polloT > Clava + 0.12f && polloT - dt <= Clava + 0.12f) Susto.Sonar(Night.Clip("sfx/stinger_mascota"));
                    if (polloT > Clava + 1.2f) Muere("KILA TE HA ALCANZADO", null);
                    break;
            }
        }
        bool agarraLibre => agarrado < 0 || polloT > cuentaDur + 1.5f;      // no sale justo cuando se está arrastrando un mando, salvo que se alargue
        void PasaKila(Pollo p) { pollo = p; polloT = 0f; }
        void Canta()
        {
            PasaKila(Pollo.Canta); dicho = 0; float d = cuentaDur = Random.Range(Cuenta.x, Cuenta.y); // cada número, cuando le da la gana, pero sin pisar al anterior
            diceEn[0] = Random.Range(0.3f, 1.1f); float libre = d - diceEn[0] - 3f * Hueco1; float a = Random.value, b = Random.Range(0f, 1f - a); diceEn[1] = diceEn[0] + Hueco1 + libre * a; diceEn[2] = diceEn[1] + Hueco1 + libre * b; ruidoEn = Random.Range(1f, 2.5f);
            if (kilaSorda == null) kilaSorda = kilaSrc.gameObject.AddComponent<AudioLowPassFilter>(); kilaSorda.cutoffFrequency = 1100f; kilaSrc.transform.position = TechoCasa + Vector3.up * 0.5f; if (!oscuraKila) Sfx(sfx, "sfx/sala_luz_apaga", 0.5f); oscuraKila = true; AplicaLuz();
        }
        const float Hueco1 = 1.15f;                        // lo menos que pasa entre un número y el siguiente
        void Dice(int i) { StationFind.PlayOneShot(kilaSrc, Night.Clip("voice/" + Cancion[i].id), Mathf.Clamp01(GameSettings.Voices)); kilaSub = Cancion[i].t; kilaSubUntil = Time.time + 1.3f; }
        /// <summary>Los pasos de Kila por encima del pladur: sonidos propios de la noche 8 (sfx/n8_kila_techo_0..2).</summary>
        void Techea(float v) => Sfx(techoSrc, "sfx/n8_kila_techo_" + Random.Range(0, 3), v);
        void Marchate() { PasaKila(Pollo.SeVa); pasoEn = 0.2f; if (oscuraKila) { oscuraKila = false; Sfx(sfx, "sfx/light_on", 0.6f); } AplicaLuz(); }
        /// <summary>Se corta la visita (salta la luz, o viene otro a por Mikel).</summary>
        void CancelaKila() { if (pollo == Pollo.Fuera || pollo == Pollo.Lanza) return; if (kila != null) { Marcha.Clavar(kila, false); manos.Escondete(); kila.SetActive(false); } if (kilaLuz != null) kilaLuz.enabled = false; Marchate(); }
        void Lanzate() { Marcha.Clavar(kila, false); PasaKila(Pollo.Lanza); cazado = true; CodeNotebook.Close(); caeDe = kila.transform.position; caeRot = cam.transform.rotation; caeFov = cam.fieldOfView; walker.enabled = false; Sfx(techoSrc, "sfx/n8_kila_techo_1", 1f); StartCoroutine(Polvo()); }
        static float YawA(Vector3 a, Vector3 desde) { Vector3 d = StationFind.Flat(a - desde); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        // --- Kila cuelga cabeza abajo: su sitio es el de los pies, por encima del techo ---
        const float Techo = 3.33f, Dentro = KilaManos.Escondida0;          // la cara de abajo de las placas; escondida
        internal static readonly Vector3 Boca = new Vector3(-1.6f, Techo, 36.65f); static readonly Vector3 TechoCasa = new Vector3(-1.6f, Suelo + 3f, 36.65f);
        Vector3 caeDe; Quaternion caeRot; float caeFov; Vector2 cabezaAng; Transform kilaCabeza;
        static Quaternion Reves(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, 180f);
        static float Rumbo(Transform t) { Vector3 f = t.forward; return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
        /// <summary>El centro de la cara, que cuelga por debajo del cuello.</summary>
        internal Vector3 Rostro => kilaCabeza != null ? kilaCabeza.position + kila.transform.up * 0.2f : kila.transform.position + Vector3.down * 1.3f;

        /// <summary>Busca a Mikel con la cabeza.</summary>
        void MiraCabeza(float dt)
        {
            if (pollo != Pollo.Asoma) otea = oteaAlto = 0f;
            Vector3 v = Quaternion.Inverse(Reves(Rumbo(kila.transform))) * (Quaternion.Euler(0f, otea, 0f) * (cam.transform.position - Rostro) + Vector3.up * oteaAlto); Vector2 quiere = pollo == Pollo.Mete ? Vector2.zero : new Vector2(Mathf.Clamp(-Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg, -9f, 9f), Mathf.Clamp(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, -GiroCuello, GiroCuello));
            cabezaAng = Vector2.Lerp(cabezaAng, quiere, 1f - Mathf.Exp(-dt * 7f)); manos.Cabeza = cabezaAng;
        }

        // Mirar alrededor (fran, 1-1-2027): a un lado, al otro y hacia Mikel, sin ritmo fijo. Se reparte entre el cuerpo, que gira colgado, y el cuello.
        internal static bool soloVisita;                  // pruebas: una ronda por visita
        const float GiroCuello = 48f; internal float otea; float oteaAlto, oteaEn, cuerpo, cuerpoV; int oteos; float oteaLado;
        void Otea(float dt)
        {
            float yaw = yawCentro;      // agarrada no gira el cuerpo entero: se retuerce
            if (polloT >= oteaEn)
            {
                bool acaba = miraDur - polloT < 0.9f; int q = oteos++;
                if (acaba || q == 2 || q > 2 && Random.value < 0.4f) otea = 0f;                       // hacia Mikel
                else { oteaLado = -oteaLado; otea = oteaLado * Random.Range(38f, 66f); }
                oteaAlto = otea == 0f ? 0f : Random.Range(-1.2f, 0.5f); oteaEn = acaba ? 1e9f : polloT + Random.Range(0.45f, 1.25f);
            }
            cuerpo = Mathf.SmoothDamp(cuerpo, otea * 0.12f, ref cuerpoV, 0.16f, 260f, dt); yawKila = yaw + cuerpo;
        }
        float yawKila, yawCentro;

        Vector3 ratonRef; bool ratonOn;
        /// <summary>¿Se ha movido el ratón más que un temblor, o hay un botón o una tecla pulsados? Con el cursor cogido solo valen los ejes.</summary>
        bool Movido(float dt)
        {
            if (gracia > 0f || !Application.isFocused && !Input.Virtual) { ejes = Vector2.zero; ratonOn = false; return false; }
            ejes = Vector2.MoveTowards(ejes, Vector2.zero, dt * 1.2f) + new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            Vector3 m = Input.mousePosition; if (!ratonOn) { ratonOn = true; ratonRef = m; }
            bool suelto = modo != Modo.Libre && (m - ratonRef).magnitude / Screen.height > 0.018f; ratonRef = Vector3.MoveTowards(ratonRef, m, Screen.height * 0.01f * dt);
            return suelto || modo == Modo.Libre && ejes.magnitude > 0.8f || Input.GetMouseButton(0) || Input.GetMouseButton(1) || Mathf.Abs(Input.GetAxisRaw("Horizontal")) + Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f || CodeNotebook.IsOpen;
        }

        IEnumerator Polvo()
        {
            var mat = StationFind.Find("CA_papel")?.GetComponentInChildren<Renderer>(true)?.sharedMaterial; var l = new List<(Transform t, float v, float giro)>();
            for (int i = 0; i < 26; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); var r = g.GetComponent<Renderer>(); if (mat != null) r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.transform.position = Hueco + new Vector3(Random.Range(-0.55f, 0.55f), 3f + Random.Range(0f, 0.5f), Random.Range(-0.55f, 0.55f)); g.transform.rotation = Random.rotation; g.transform.localScale = Vector3.one * Random.Range(0.004f, 0.022f); l.Add((g.transform, 0f, Random.Range(-300f, 300f))); }
            for (float t = 0f; t < 1.6f; t += Time.deltaTime) { for (int i = 0; i < l.Count; i++) { var p = l[i]; if (p.t.position.y <= Suelo + 0.01f) continue; p.v += Time.deltaTime * 9.8f; p.t.position += Vector3.down * p.v * Time.deltaTime; if (p.t.position.y < Suelo + 0.01f) p.t.position = new Vector3(p.t.position.x, Suelo + 0.01f, p.t.position.z); p.t.Rotate(p.giro * Time.deltaTime, 0f, p.giro * Time.deltaTime); l[i] = p; } yield return null; }
            yield return new WaitForSeconds(4f); foreach (var p in l) Destroy(p.t.gameObject);
        }

        // ------------------------------------------------------------------ Lo que se encuentra
        void Oido(int k)
        {
            if (k == Kilos.Matanza) { oidoMatanza = true; StartCoroutine(Luego(0.6f, () => StartCoroutine(TrasMatanza()))); }
            else { oidaIrene = true; StartCoroutine(Luego(0.8f, () => Frase(voz, "n8_irene_mikel", "Mikel: «No decía eso. Decía lo contrario.»"))); }
        }
        IEnumerator TrasMatanza()
        {
            yield return new WaitForSeconds(Frase(voz, "n8_cinta_5", "Mikel: «Eso no son aplausos.»") + 1f);
            Frase(voz, "n8_charla_1", "R. (walkie): «Está vieja, la cinta. Si la fuerzas, se parte. Yo la he partido cuatro veces, siempre en el mismo sitio.»");
        }
        void Impreso() { if (papel != null) papel.SetActive(true); }
        void Recoge() { papel.SetActive(false); diario = enMano = true; Sfx(sfx, "sfx/toggle_0", 0.5f); Frase(voz, "n8_diario", "Mikel: «Esto se viene conmigo. A la libreta.»"); }

        // El 873, de fondo y desde la oscuridad del estudio (solo con la sombra cazada en la noche 4)
        internal bool sangMedia, cantando;
        IEnumerator Canta873()
        {
            cantando = true; var lejos = Fuente("n8_prieto", new Vector3(3.5f, 1.8f, 30f), false, 5f, 40f, 0.75f); var fondo = Fuente("n8_canto", new Vector3(3.5f, 1.8f, 30f), true, 5f, 40f, 0.75f); fondo.clip = Night.Clip("loop/coro_gregoriano"); fondo.volume = 0f;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { Vol(fondo, 0.14f * GameSettings.Music); yield return null; }
            float l = StoryTalk.Voice(lejos, "coro_873"); Say("Prieto (voz media): «El mío va flojo de tensión. Ocho… siete… tres. Ya está. Ya no me pesa.»", 14f);
            yield return new WaitForSeconds(Mathf.Max(l, 5f) + 0.5f); sangMedia = true; cantando = false;
            while (fondo.volume > 0.001f) { Vol(fondo, 0f); yield return null; }
        }

        // ------------------------------------------------------------------ Sentarse y levantarse
        internal float asiento; bool saliendo; Vector3 camPos, camLocal; Quaternion camRot, camGiro; float camFov, mesaAlto; Quaternion miraSuave; bool charlaR;
        /// <summary>Desde dónde se mira cada puesto. El encuadre sale de las medidas del panel y de la forma de la pantalla: siempre cabe entero (fran, 1-1-2027).</summary>
        void Vista(out Vector3 p, out Quaternion r, out float fov)
        {
            float aspecto = Screen.width / Mathf.Max(1f, (float)Screen.height); Puesto(modo, aspecto, out p, out r, out fov);
            asomaSalir = Mathf.Lerp(asomaSalir, EnSalida && !Quieta && !saliendo ? 1f : 0f, Time.deltaTime * 8f); if (modo != Modo.Mesa) { fov += 4f * asomaSalir; r *= Quaternion.Euler(-1.5f * asomaSalir, 0f, 0f); return; }
            // la mesa: con el ratón abajo se ve entera, con el Locutor arriba; con el ratón arriba, el escenario de cerca
            float y = Mathf.Clamp01(Input.mousePosition.y / Mathf.Max(1f, Screen.height)), x = Mathf.Clamp01(Input.mousePosition.x / Mathf.Max(1f, Screen.width)) - 0.5f; if (agarrado < 0 && !Quieta) mesaAlto = Mathf.Lerp(mesaAlto, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.82f, y)), Time.deltaTime * 5f);
            Quaternion escena = Quaternion.LookRotation(new Vector3(0.06f, 1.55f, 22.4f) - p) * Quaternion.Euler(0f, x * 14f, 0f); r = Quaternion.Slerp(r, escena, mesaAlto); fov = Mathf.Lerp(fov, 28f, mesaAlto) + 4f * asomaSalir; r *= Quaternion.Euler(-1.5f * asomaSalir, 0f, 0f);
        }

        // De un puesto se sale con un clic en la franja de arriba de la pantalla, por encima de todo lo del panel (1-1-2027, fran). Sin botón ni texto: al
        // pasar el ratón, la cámara se echa un poco atrás. Para quitarlo de un puesto basta con sacarlo de esta lista.
        internal const float Franja = 0.08f; static readonly HashSet<Modo> SalePorArriba = new HashSet<Modo> { Modo.Ordenador, Modo.Mesa, Modo.Coro };
        float asomaSalir; internal bool EnSalida => SalePorArriba.Contains(modo) && asiento >= 1f && agarrado < 0 && Input.mousePosition.y > Screen.height * (1f - Franja);

        /// <summary>Lo que tiene que verse en cada puesto: las esquinas del panel (y el Locutor, en la mesa).</summary>
        Vector3[] Esquinas(Modo m)
        {
            if (m == Modo.Ordenador) { var b = pantallaPc.bounds; Vector3 a = b.min, c = b.max; const float l = 0.02f, ab = 0.035f, ar = 0.012f; return new[] { new Vector3(a.x - l, a.y - ab, a.z), new Vector3(c.x + l, a.y - ab, a.z), new Vector3(a.x - l, c.y + ar, a.z), new Vector3(c.x + l, c.y + ar, a.z) }; }      // el cristal entero, lo más grande posible; abajo, sitio para el subtítulo
            if (m == Modo.Coro) return new[] { new Vector3(3.14f, Suelo + 0.95f, 35.35f), new Vector3(3.14f, Suelo + 0.95f, 36.85f), new Vector3(3.14f, Suelo + 1.95f, 35.35f), new Vector3(3.14f, Suelo + 1.95f, 36.85f), new Vector3(2.7f, Suelo + 1.735f, 35.44f), new Vector3(2.7f, Suelo + 1.735f, 36.2f), new Vector3(2.82f, Suelo + 1.1f, 35.44f) };
            var q = Quaternion.Euler(14f, 0f, 0f); var cen = new Vector3(1.37f, Suelo + 0.95f, 33.91f);
            return new[] { cen + q * new Vector3(-1.49f, 0f, 0.45f), cen + q * new Vector3(1.49f, 0f, 0.45f), cen + q * new Vector3(-1.49f, 0.04f, -0.45f), cen + q * new Vector3(1.49f, 0.04f, -0.45f), new Vector3(-0.5f, 0.5f, 22.35f), new Vector3(0.6f, 0.5f, 22.35f), new Vector3(-0.5f, 2.55f, 22.35f), new Vector3(0.6f, 2.55f, 22.35f) };
        }

        void Puesto(Modo m, float aspecto, out Vector3 p, out Quaternion r, out float fov)
        {
            var e = Esquinas(m); float abajo = 0.9f; const float arriba = 1f - 2f * Franja - 0.04f;   // arriba queda libre la franja de salir, con un poco de aire
            if (m == Modo.Ordenador) { p = new Vector3((e[0].x + e[1].x) / 2f, (e[0].y + e[2].y) / 2f, e[0].z - 0.55f); r = Quaternion.identity; abajo = 0.95f; }
            else if (m == Modo.Coro) { p = new Vector3(1.35f, Suelo + 1.55f, 36.1f); r = Quaternion.Euler(0f, 90f, 0f); abajo = 0.84f; }
            else { p = new Vector3(1.37f, Suelo + 2.02f, 35.95f); r = Quaternion.LookRotation(new Vector3(1.2f, Suelo + 1f, 33f) - p); abajo = 0.8f; }   // abajo queda sitio para los subtítulos
            float t = 0.5f;
            for (int i = 0; i < 8; i++)
            {
                float lo = 9f, hi = -9f, iz = 9f, de = -9f; var inv = Quaternion.Inverse(r); foreach (var x in e) { var v = inv * (x - p); float ty = v.y / v.z, tx = v.x / v.z; lo = Mathf.Min(lo, ty); hi = Mathf.Max(hi, ty); iz = Mathf.Min(iz, tx); de = Mathf.Max(de, tx); }
                t = Mathf.Max((hi - lo) / (abajo + arriba), (de - iz) / (2f * 0.93f * aspecto)); float c = (lo + hi) / 2f - t * (arriba - abajo) / 2f;
                var ang = r.eulerAngles; r = Quaternion.Euler(ang.x - Mathf.Atan(c) * Mathf.Rad2Deg, ang.y + Mathf.Atan((iz + de) / 2f) * Mathf.Rad2Deg, 0f);
            }
            fov = Mathf.Min(2f * Mathf.Atan(t * 1.01f) * Mathf.Rad2Deg, 95f);
        }

        /// <summary>Para la prueba: hasta dónde llega el panel por arriba (0 = abajo del todo, 1 = borde de arriba).</summary>
        internal float Alto(Modo m, float aspecto)
        {
            Puesto(m, aspecto, out var p, out var r, out float fov); float t = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), hi = 0f; var inv = Quaternion.Inverse(r); foreach (var x in Esquinas(m)) { var v = inv * (x - p); hi = Mathf.Max(hi, 0.5f + 0.5f * v.y / v.z / t); } return hi;
        }

        /// <summary>Para la prueba: lo más que se acerca al borde alguna esquina (1 = justo en el borde).</summary>
        internal float Borde(Modo m, float aspecto)
        {
            Puesto(m, aspecto, out var p, out var r, out float fov); float t = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), peor = 0f; var inv = Quaternion.Inverse(r);
            foreach (var x in Esquinas(m)) { var v = inv * (x - p); if (v.z <= 0f) return 9f; peor = Mathf.Max(peor, Mathf.Abs(v.y / v.z / t), Mathf.Abs(v.x / v.z / (t * aspecto))); } return peor;
        }

        internal void Siente(Modo m)
        {
            if (modo != Modo.Libre || asiento > 0f || cazado) return;
            modo = m; saliendo = false; mesaAlto = 0f; camPos = cam.transform.position; camRot = cam.transform.rotation; camLocal = cam.transform.localPosition; camGiro = cam.transform.localRotation; camFov = cam.fieldOfView; walker.enabled = false; if (walker.Flashlight != null) walker.Flashlight.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (m == Modo.Ordenador) kilos.Enciende();
            if (m == Modo.Ordenador && !charlaR) { charlaR = true; StartCoroutine(Luego(1.6f, () => { if (modo == Modo.Ordenador && Time.time > subUntil) Frase(voz, "n8_charla_0", "R. (walkie): «Estás en mi silla. La oigo crujir.»"); })); }
        }
        internal void Levanta() { if (modo == Modo.Libre || saliendo) return; saliendo = true; kilos.Levantarse(); agarrado = -1; camPos = cam.transform.parent.TransformPoint(camLocal); camRot = cam.transform.parent.rotation * camGiro; }

        void TickAsiento(float dt)
        {
            if (modo == Modo.Libre) return;
            asiento = Mathf.MoveTowards(asiento, saliendo ? 0f : 1f, dt / 0.7f); Vista(out var p, out var r, out float fov); float k = Mathf.SmoothStep(0f, 1f, asiento);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(camPos, p, k), Quaternion.Slerp(camRot, r, k)); cam.fieldOfView = Mathf.Lerp(camFov, fov, k);
            if (saliendo && asiento <= 0f) { modo = Modo.Libre; saliendo = false; if (!cazado && phase != Phase.Dead) walker.enabled = true; return; }
            bool juega = modo == Modo.Ordenador && kilos.Jugando; if (saliendo || Quieta || CodeNotebook.IsOpen) return;
            if (!(juega && kilos.Bosque.Encerrado) && EnSalida && Input.GetMouseButtonDown(0)) { AmbienceController.PlayClick(0.4f); Levanta(); return; }
            if (!juega && (Input.GetMouseButtonDown(1) || Mathf.Abs(Input.GetAxisRaw("Horizontal")) + Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.3f)) { Levanta(); return; }
            if (modo == Modo.Coro && asiento >= 1f)
            {   // en el panel del Coro el botón se pulsa con el cursor
                var s = cosas.Find(q => q.id == "sobrecarga"); bool sobre = false; if (s != null) { var rayo = cam.ScreenPointToRay(Input.mousePosition); foreach (var c in s.col) sobre |= c.Raycast(rayo, out _, 6f); s.linea.Set(sobre, true); if (sobre && Input.GetMouseButtonDown(0)) Sobrecarga(); }
            }
            if (modo == Modo.Ordenador && asiento >= 1f)
            {
                var b = pantallaPc.bounds; Vector3 a = cam.WorldToScreenPoint(new Vector3(b.min.x, b.min.y, b.min.z)), c = cam.WorldToScreenPoint(new Vector3(b.max.x, b.max.y, b.min.z));
                kilos.Marco = GuiKit.ScreenToVirtual(Rect.MinMaxRect(Mathf.Min(a.x, c.x), Screen.height - Mathf.Max(a.y, c.y), Mathf.Max(a.x, c.x), Screen.height - Mathf.Min(a.y, c.y)));
                kilos.Raton(kilos.EnImagen(GuiKit.Mouse), Input.GetMouseButtonDown(0), Input.GetMouseButton(0)); Cursor.visible = !kilos.Marco.Contains(GuiKit.Mouse);      // dentro manda la flecha de KILOS
            }
        }

        void TickMira()
        {
            Cosa m = null; bool puede = modo == Modo.Libre && !cazado && !Quieta && !CodeNotebook.IsOpen && (phase == Phase.Walk || phase == Phase.Sala);
            if (puede)
            {
                var ray = new Ray(cam.transform.position, cam.transform.forward); float tapa = 9f; foreach (var h in Physics.RaycastAll(ray, 3f, ~0, QueryTriggerInteraction.Ignore)) if (h.distance < tapa && h.collider.GetComponentInParent<FirstPersonWalker>() == null) tapa = h.distance;
                float mejor = 9f; foreach (var c in cosas) if (c.vale()) foreach (var col in c.col) if (col.Raycast(ray, out var h, c.hasta) && h.distance < mejor && h.distance < tapa + 0.4f) { mejor = h.distance; m = c; }
            }
            if (modo != Modo.Coro || asiento < 1f) foreach (var c in cosas) c.linea.Set(c == m, true);
            mirando = m; if (m != null && Input.GetMouseButtonDown(0)) m.clic();
        }

        // ------------------------------------------------------------------ Cada fotograma
        void Update()
        {
            if (PauseMenu.Paused) return;
            float dt = Time.deltaTime; phaseT += dt; MuevePuerta(dt);
            if (phase == Phase.Dead || phase == Phase.Won)
            {
                if (phaseT > 2.5f && Input.GetMouseButtonDown(0) && !CodeNotebook.IsOpen) { if (!Flow.Active) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); else if (phase == Phase.Won) Flow.NightWon(); else Flow.RetryNight(); }
                return;
            }
            bool libreta = CodeNotebook.IsOpen;
            if (modo == Modo.Libre && !cazado && walker != null)
            {   // con la libreta abierta no se anda, y el cursor hace falta para pasar las hojas del diario
                bool andar = !libreta; if (walker.enabled != andar) { walker.enabled = andar; if (!andar) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }
            }
            if (pollo != Pollo.Lanza) TickAsiento(dt); if (fin1 != Fin1.No) return; LuzSentado(); TickMira();
            if (phase == Phase.Walk) { CierraSola(dt); return; }
            kilos.Tick(dt, Quieta || cantando || modo != Modo.Ordenador);
            walker.Fallo = Mathf.MoveTowards(walker.Fallo, pollo == Pollo.Asoma && kila.activeSelf ? 0.07f : 1f, dt * 7f);      // de cerca, la linterna le quemaba la cara: se tienen que ver las grietas y las lágrimas
            TickKila(dt); TickMesa(dt); if (!Quieta && !libreta) TickLocutor(dt); TickCoro(libreta ? 0f : dt);
            if (phase != Phase.Sala || fatal || kilaEsta || pollo == Pollo.Aviso) return;
            bool calma = Time.time > subUntil + 0.6f && !kilos.Sonando && !sinLuz && loc != Loc.Baja;
            if (calma && !sangMedia && !cantando && SombraCazada && Hallazgos >= 2) StartCoroutine(Canta873());
            else if (calma && TodoHecho && !cantando && (sangMedia || !SombraCazada) && modo != Modo.Ordenador) StartCoroutine(Final());
        }

        IEnumerator Final()
        {
            phase = Phase.Final; phaseT = 0f; coroOn = false; loc = Loc.Nada; pide = -1; if (camCoro != null) camCoro.enabled = false; Vol(coroSrc, 0f); coroSrc.Stop(); Levanta();
            yield return new WaitForSeconds(1.2f); aplausoFijo = 0.45f;
            yield return new WaitForSeconds(Frase(locSrc, "n8_loc_adios", "Locutor: «Se nos ha hecho tarde. Buenas noches, Kilohercio. Mañana, a la misma hora, los mismos de siempre.»") + 0.4f);
            aplausoFijo = 0f;
            for (int i = 2; i >= 0; i--) { focosOn = i; Sfx(locSrc, "sfx/sala_luz_apaga", 0.8f); yield return new WaitForSeconds(0.7f); }
            while (telon > 0f) { telon = Mathf.MoveTowards(telon, 0f, Time.deltaTime * 0.45f); PonTelon(); yield return null; }
            Sfx(puertaSrc, "sfx/n8_puerta_abre", 0.85f); yield return new WaitForSeconds(0.25f); puertaMeta = -98f;   // primero cede el pomo y luego se mueve la hoja
            yield return new WaitForSeconds(2.6f); while (CodeNotebook.IsOpen) yield return null;
            Win();
        }

        void Muere(string texto, string golpe)
        {
            if (phase != Phase.Sala) return;
            phase = Phase.Dead; phaseT = 0f; deathText = texto; StopAllCoroutines(); Calla(); enMano = false; if (golpe != null) Sfx(sfx, golpe, 1f); walker.enabled = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void Calla() { kilos.Callar(); foreach (var s in new[] { voz, locSrc, coroSrc, kilaSrc, puertaSrc, techoSrc, pitidoSrc, aplausoSrc, zumboSrc }) if (s != null) s.Stop(); }

        void Win()
        {
            phase = Phase.Won; phaseT = 0f; Calla(); Sfx(sfx, "sfx/chime", 0.8f); walker.enabled = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (!Flow.Active || AutoShot.Active) return;
            Flow.SetFlag("n8_cara_a"); Flow.SetFlag("n8_irene"); Flow.SetFlag("n8_diario"); Flow.SetFlag("n8_planos"); if (sangMedia) Flow.SetFlag("coro_media");
        }

        void OnDestroy() { kilos?.Suelta(); DFBrightness.ExtraEV = 0f; DFBrightness.Blackout = 0f; enMano = false; if (rtCoro != null) rtCoro.Release(); if (kila != null) Destroy(kila); if (coro != null) Destroy(coro); }

        /// <summary>Punto al que apunta una linterna: el primer choque que no sea un cristal. Lo usan ControlNight (6) y AntenaNight (7 y 9).</summary>
        internal static Vector3 LampHit(Ray ray, float max)
        {
            var hits = Physics.RaycastAll(ray, max); System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits) { string n = h.transform.name.ToLowerInvariant(); if (n.Contains("glass") || n.Contains("cristal")) continue; return h.point; }
            return ray.GetPoint(max * 0.5f);
        }

        // ------------------------------------------------------------------ Pantalla
        float pcAt;
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (fin1 == Fin1.Negro) { GuiKit.BeginVirtual(); GuiKit.Fill(GuiKit.FullScreen, Color.black); return; }
            if (phase == Phase.Sala && (fin1 != Fin1.No || pollo == Pollo.Lanza)) return;
            GuiKit.BeginVirtual(); Color ink = GuiKit.Hex("#e8e2c8"), dim = GuiKit.Hex("#8f8a76"); float cx = GuiKit.W / 2f;
            if (phase == Phase.Dead || phase == Phase.Won)
            {
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, Mathf.Clamp01(phaseT)));
                if (phase == Phase.Dead) DeathScreen.Draw(deathText, phaseT, "noche8"); else GuiKit.Text("6 AM", cx, GuiKit.H / 2f - 30f, 42, ink, 1, true);
                if (phaseT > 2.5f) GuiKit.Text("Haz clic para " + (phase == Phase.Won ? "continuar" : "reintentar la noche"), cx, GuiKit.Bottom - 48f, 18, dim, 1);
                return;
            }
            if (phase == Phase.Walk && metaT > 30f) Objetivo.Pintar("Ve a la sala de control, al fondo del Estudio A");   // solo si tarda en encontrarla
            bool pc = modo == Modo.Ordenador && asiento >= 1f && !saliendo; if (pc || Time.time > pcAt && modo != Modo.Mesa && modo != Modo.Coro && (pantallaPc.bounds.center - cam.transform.position).sqrMagnitude < 64f) { pcAt = Time.time + 0.25f; kilos.Dibuja(pc); GuiKit.BeginVirtual(); }
            bool juega = pc && kilos.Jugando; if (juega && kilos.Bosque.Negro) GuiKit.Fill(GuiKit.FullScreen, Color.black);      // a oscuras todo, no solo la pantalla
            if (pc) kilos.Muestrate(); if (juega) return;
            if (modo == Modo.Libre && !cazado && !CodeNotebook.IsOpen) GuiKit.Fill(new Rect(cx - 1.5f, GuiKit.H / 2f - 1.5f, 3f, 3f), new Color(0.9f, 0.87f, 0.76f, mirando != null ? 0.95f : 0.35f));
            if (Time.time < subUntil && !string.IsNullOrEmpty(sub) && !(pc && kilos.LetraEnVentana)) { if (pc) GuiKit.Fill(new Rect(cx - 430f, GuiKit.Bottom - 70f, 860f, 34f), new Color(0f, 0f, 0f, 0.8f)); GuiKit.Wrapped(sub, cx - 420f, GuiKit.Bottom - (pc ? 46f : 96f), 840f, 20, ink, 1f, 1); }
            if (Time.time < kilaSubUntil) GuiKit.Text(kilaSub, cx, GuiKit.Bottom - 236f, 24, ink, 1);
            if (!LoadingScreen.Busy) PintaMeta(pc);
        }

        // ------------------------------------------------------------------ Las pruebas (fran, 1-1-2027: «en mayúsculas, solo en grande al empezar la noche, y arriba solo las pruebas encontradas»)
        internal int Pruebas => (oidoMatanza ? 1 : 0) + (oidaIrene ? 1 : 0) + (diario ? 1 : 0);
        int pruebasAntes; float pruebaAt = -99f; internal float metaT;      // metaT: segundos desde que Mikel se puede mover
        internal const float MetaDura = 5.4f;
        void PintaMeta(bool pc)
        {
            metaT += Time.deltaTime; float g = Mathf.Clamp01((metaT - 0.6f) / 0.7f) * Mathf.Clamp01((MetaDura - metaT) / 0.7f);
            if (g > 0f) GuiKit.Text("ENCUENTRA LAS TRES PRUEBAS", GuiKit.W / 2f, GuiKit.H * 0.42f, Mathf.RoundToInt(Mathf.Min(54f, GuiKit.W * 0.05f)), new Color(0.91f, 0.90f, 0.84f, Mathf.SmoothStep(0f, 1f, g)), 1, true);
            if (Pruebas != pruebasAntes) { pruebasAntes = Pruebas; pruebaAt = Time.time; }
            float hace = Time.time - pruebaAt, a = pc ? Mathf.Clamp01(hace / 0.4f) * Mathf.Clamp01(5f - hace) : Mathf.Clamp01((metaT - MetaDura) / 0.6f); if (a <= 0f) return;      // en el ordenador, solo un momento al encontrar una
            float x = GuiKit.Right - 36f, y = GuiKit.Top + 48f; if (pc) GuiKit.Fill(new Rect(x - 190f, y - 32f, 206f, 46f), new Color(0f, 0f, 0f, 0.8f * a));
            float late = hace < 2.4f ? 0.5f - 0.5f * Mathf.Cos(hace * Mathf.PI * 2.5f) : 0f; Color letra = Color.Lerp(new Color(0.91f, 0.90f, 0.84f), new Color(1f, 0.78f, 0.30f), hace < 2.4f ? 0.35f + 0.65f * late : Mathf.Clamp01(0.35f - (hace - 2.4f)));
            letra.a = a; GuiKit.Text($"PRUEBAS {Pruebas}/3", x, y, 26, letra, 2, true);
        }
    }
}
