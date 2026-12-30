// Pantalla de carga (04-12-2026, versión 1.2): precarga la noche (o el sótano) en segundo plano y tapa los primeros
// fotogramas de la escena nueva (compilación de sombreadores, horneados) con una carátula de VHS de terror de los 80:
// fondo negro con ruido rojizo, sangre que chorrea desde arriba y que va llenando la barra, título de la noche,
// contador de cinta y una frase inquietante. En las pruebas automáticas se carga como siempre, sin pantalla.
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class LoadingScreen : MonoBehaviour
    {
        public static bool Busy { get; private set; }
        const float MinShow = 2.6f, HoldAfter = 0.9f, FadeOut = 0.8f;

        static readonly string[] Lines =
        {
            "NO APAGUES LA RADIO.",
            "ALGUIEN SIGUE ESCUCHANDO EN EL 1030.",
            "LA EMISIÓN DEBE CONTINUAR.",
            "SI OYES TU NOMBRE POR LA RADIO, NO CONTESTES.",
            "NO TE FÍES DE LA VOZ DE LAS SEIS Y DOS.",
            "NADIE VOLVIÓ A CASA EN EL 83.",
            "LAS CINTAS NO SE REBOBINAN SOLAS.",
        };

        static bool TestMode
        {
            get
            {
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfconcarga") >= 0) return false;   // prueba con la pantalla de carga de verdad
                foreach (var a in System.Environment.GetCommandLineArgs())
                    if (a == "-dfshot" || a == "-dfmute" || a.StartsWith("-dfmode") || a == "-dfsotano") return true;
                return false;
            }
        }

        /// <summary>Carga una escena con la pantalla de carga. title: «NOCHE 3», «SÓTANO»...; vacío = solo negro, sin carátula ni zumbido.</summary>
        public static void Go(string scene, string title)
        {
            if (Busy) return;
            AsyncOperation ready = null;
            if (pre != null) { if (preScene == scene) { ready = pre; pre = null; Application.backgroundLoadingPriority = prePriority; } else DropPreload(); }
            if ((TestMode && testDir == null) || !Application.CanStreamedLevelBeLoaded(scene)) { if (ready != null) ready.allowSceneActivation = true; else SceneManager.LoadScene(scene); return; }
            var go = new GameObject("PantallaCarga");
            DontDestroyOnLoad(go);
            var ls = go.AddComponent<LoadingScreen>();
            ls.scene = scene; ls.title = title; ls.op = ready;
        }

        // ---- Carga de fondo (30-12-2026, fran): mientras se ve una película, la escena de después se va cargando, despacio
        // para que el vídeo no dé tirones, y se queda lista sin activarse hasta que Go() la pide.
        static AsyncOperation pre;
        static string preScene;
        static ThreadPriority prePriority;
        /// <summary>De 0 a 1; −1 si no hay nada cargándose de fondo.</summary>
        public static float PreloadProgress => pre == null ? -1f : Mathf.Clamp01(pre.progress / 0.9f);

        public static void Preload(string scene)
        {
            if (Busy || pre != null || !Application.CanStreamedLevelBeLoaded(scene)) return;
            prePriority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = ThreadPriority.Low;
            pre = SceneManager.LoadSceneAsync(scene);
            if (pre == null) { Application.backgroundLoadingPriority = prePriority; return; }
            pre.allowSceneActivation = false; preScene = scene;
        }

        /// <summary>Ya no hace falta. Unity no deja anular una carga: se la deja acabar para que no bloquee la siguiente.</summary>
        public static void DropPreload()
        {
            if (pre == null) return;
            Application.backgroundLoadingPriority = prePriority;
            pre.allowSceneActivation = true; pre = null;
        }

        // ---- prueba: -dfcarga <carpeta> carga el sótano con la pantalla y hace capturas (carga_1 a los 1,5 s, carga_2 al activar)
        static string testDir;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TestBoot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfcarga");
            if (i < 0 || i + 1 >= a.Length) return;
            testDir = a[i + 1];
            System.IO.Directory.CreateDirectory(testDir);
            Go(Flow.CellarScene, "EL SÓTANO");
        }

        class Runner : MonoBehaviour { }

        IEnumerator TestShots()
        {
            while (alpha < 1f) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(testDir, "carga_1.png"));
            while (!activated) yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(testDir, "carga_2.png"));
            while (alpha > 0f) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(testDir, "carga_3_escena.png"));
            yield return new WaitForSecondsRealtime(0.5f);
            bool ok = SceneManager.GetActiveScene().name == scene;
            System.IO.File.WriteAllText(System.IO.Path.Combine(testDir, "estado.txt"),
                (ok ? "PASS" : "FAIL") + $"  pantalla de carga «{title}» → escena {SceneManager.GetActiveScene().name} (mostrada {shown:F1} s)\n");
            Application.Quit();
        }

        bool Plain => title == "";
        string scene, title, line;
        AsyncOperation op;   // la que ya venía cargándose de fondo
        float t, progress, alpha = 0f, shown;
        bool activated, fading;
        Texture2D noise, drip;
        float[] dripLen, dripX, dripSpeed;
        AudioSource hum;
        int counter;

        IEnumerator Start()
        {
            Busy = true;
            line = Lines[Random.Range(0, Lines.Length)];
            if (testDir != null) { var h = new GameObject("PruebaCarga"); DontDestroyOnLoad(h); h.AddComponent<Runner>().StartCoroutine(TestShots()); }
            MakeTextures();
            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = MakeHum(); hum.loop = true; hum.volume = Plain ? 0f : 0.18f; hum.spatialBlend = 0f; hum.ignoreListenerPause = true;
            hum.Play();
            // fundido a negro desde lo que hubiera
            bool ready = op != null && op.progress >= 0.9f;
            if (Plain && ready) alpha = 1f;   // la película ya acaba en negro
            while (alpha < 1f) { alpha = Mathf.Min(1f, alpha + Time.unscaledDeltaTime / 0.35f); yield return null; }
            if (op == null) { op = SceneManager.LoadSceneAsync(scene); op.allowSceneActivation = false; }
            float min = Plain ? (ready ? 0f : 0.5f) : ready ? 1.5f : MinShow;   // con todo cargado, la carátula solo el tiempo de leer la noche
            while (op.progress < 0.9f || shown < min)
            {
                progress = Mathf.Max(progress, Mathf.Min(op.progress / 0.9f, shown / MinShow) * 0.9f);
                yield return null;
            }
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            activated = true;
            // la escena ya está: unos fotogramas tapados mientras arranca
            float h0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - h0 < HoldAfter) { progress = Mathf.MoveTowards(progress, 1f, Time.unscaledDeltaTime * 0.4f); yield return null; }
            progress = 1f;
            fading = true;
            while (alpha > 0f)
            {
                alpha = Mathf.Max(0f, alpha - Time.unscaledDeltaTime / FadeOut);
                hum.volume = Plain ? 0f : 0.18f * alpha;
                yield return null;
            }
            Busy = false;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Busy = false;
            if (noise != null) Destroy(noise);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt; shown += dt;
            counter = Mathf.FloorToInt(t * 25f);
            // ruido de vídeo: se regenera a saltos (como una cinta gastada)
            if (noise != null && (Time.frameCount % 3) == 0)
            {
                var px = noise.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    byte v = (byte)Random.Range(0, 60);
                    px[i] = new Color32((byte)(v + 10), (byte)(v / 3), (byte)(v / 4), 255);
                }
                noise.SetPixels32(px); noise.Apply(false);
            }
            if (dripLen != null)
                for (int i = 0; i < dripLen.Length; i++)
                    dripLen[i] = Mathf.Min(0.12f + (i * 37 % 50) / 100f, dripLen[i] + dt * dripSpeed[i] * (0.4f + progress));
        }

        void MakeTextures()
        {
            noise = new Texture2D(160, 90, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            drip = HorrorFx.Drip;   // compartida con el menú (no se destruye)
            int n = 20;
            dripLen = new float[n]; dripX = new float[n]; dripSpeed = new float[n];
            for (int i = 0; i < n; i++) { dripX[i] = (i + Random.Range(0.1f, 0.9f)) / n; dripLen[i] = Random.Range(0.02f, 0.12f); dripSpeed[i] = Random.Range(0.05f, 0.32f); }
        }

        static AudioClip MakeHum()
        {
            int sr = 22050, len = sr * 2;
            var d = new float[len];
            var rng = new System.Random(83);
            for (int i = 0; i < len; i++)
            {
                float tt = i / (float)sr;
                d[i] = (Mathf.Sin(2 * Mathf.PI * 50f * tt) * 0.25f + Mathf.Sin(2 * Mathf.PI * 100f * tt) * 0.12f
                        + (float)(rng.NextDouble() * 2 - 1) * 0.08f) * 0.6f;
            }
            var c = AudioClip.Create("zumbido_carga", len, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        void OnGUI()
        {
            GUI.depth = -2000;   // tiene que ponerse también en Layout, si no el menú se pinta encima
            if (Event.current.type != EventType.Repaint || alpha <= 0f) return;
            GuiKit.BeginVirtual();
            var fs = GuiKit.FullScreen;
            var keep = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GuiKit.Fill(fs, Color.black);
            if (Plain) { GUI.color = keep; return; }
            if (noise != null) { GUI.color = new Color(1f, 1f, 1f, alpha * 0.55f); GUI.DrawTexture(fs, noise, ScaleMode.StretchToFill, false); }
            // líneas de barrido
            for (float y = fs.yMin; y < fs.yMax; y += 3f) GuiKit.Fill(new Rect(fs.x, y, fs.width, 1f), new Color(0f, 0f, 0f, 0.35f * alpha));
            // banda de tracking que baja
            float band = Mathf.Repeat(t * 0.35f, 1.4f) - 0.2f;
            GuiKit.Fill(new Rect(fs.x, fs.yMin + band * fs.height, fs.width, 26f), new Color(1f, 0.85f, 0.85f, 0.06f * alpha));

            // sangre que chorrea desde arriba (más larga según la carga)
            if (drip != null)
                for (int i = 0; i < dripLen.Length; i++)
                {
                    float L = dripLen[i] * fs.height * (0.35f + 0.65f * progress);
                    float w = 6f + (i * 7 % 9);
                    GUI.color = new Color(0.42f, 0.02f, 0.03f, alpha * 0.95f);
                    GUI.DrawTexture(new Rect(fs.x + dripX[i] * fs.width - w / 2, fs.yMin - 4f, w, L), drip, ScaleMode.StretchToFill, true);
                }
            GuiKit.Fill(new Rect(fs.x, fs.yMin, fs.width, 10f), new Color(0.32f, 0.01f, 0.02f, alpha));

            // título con temblor y aberración
            float j = Mathf.Sin(t * 31f) > 0.93f ? Random.Range(-5f, 5f) : 0f;
            string ttl = string.IsNullOrEmpty(title) ? "CARGANDO" : title;
            GuiKit.Text(ttl, 640f + j - 3f, 330f, 72, new Color(0.1f, 0.8f, 1f, 0.35f * alpha), 1, true);
            GuiKit.Text(ttl, 640f - j + 3f, 330f, 72, new Color(1f, 0.1f, 0.15f, 0.45f * alpha), 1, true);
            GuiKit.Text(ttl, 640f, 330f, 72, new Color(0.86f, 0.05f, 0.06f, alpha), 1, true, true);
            GuiKit.Text(line, 640f, 392f, 18, new Color(0.9f, 0.86f, 0.8f, 0.75f * alpha), 1, false, true);

            // barra: un tubo que se llena de sangre
            var bar = new Rect(440f, 500f, 400f, 14f);
            GuiKit.Stroke(bar, new Color(0.7f, 0.65f, 0.6f, 0.6f * alpha), 1.5f);
            GuiKit.Fill(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * progress, bar.height - 4), new Color(0.55f, 0.02f, 0.03f, alpha));
            GuiKit.Fill(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * progress, 3f), new Color(0.9f, 0.3f, 0.3f, 0.5f * alpha));

            // menú de vídeo: PLAY y contador de cinta
            int s = counter / 25, ff = counter % 25;
            var osd = new Color(0.94f, 1f, 0.94f, 0.85f * alpha);
            if (t % 1f < 0.7f) GuiKit.Text("▶ PLAY", fs.xMax - 40f, fs.yMin + 60f, 28, osd, 2, true, true);
            GuiKit.Text($"0:{s / 60:00}:{s % 60:00}:{ff:00}", fs.xMax - 40f, fs.yMin + 92f, 20, osd, 2, true, true);
            GuiKit.Text(activated ? (fading ? "" : "SINTONIZANDO...") : "CARGANDO CINTA...", fs.xMin + 40f, fs.yMax - 40f, 18, osd, 0, true, true);
            GUI.color = keep;
        }
    }
}
