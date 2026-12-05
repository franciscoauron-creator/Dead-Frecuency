// Escena "Interlude": muestra Flow.PendingInterlude (NarrativeData) y al acabar llama a Flow.InterludeFinished().
// Abierta suelta en pruebas (Flow.Active false o sin interludio pendiente): recorre after1, after2, ...,
// ending_good, ending_bad, beta_end en bucle (TAB salta al siguiente).
using UnityEngine;

namespace DeadFrequency
{
    [RequireComponent(typeof(StoryAudio))]
    public class InterludeDirector : MonoBehaviour
    {
        StoryAudio _audio;
        InterludePlayer _player;
        bool _standalone, _finished;
        int _testIndex;
        string _id;

        void Awake() { _audio = GetComponent<StoryAudio>(); }

        void Start()
        {
            Flow.Boot(); // volúmenes guardados aunque la escena se abra suelta
            Time.timeScale = 1f;
            if (Flow.Active && string.IsNullOrEmpty(Flow.PendingInterlude)) { _finished = true; Flow.InterludeFinished(); return; }
            _standalone = !Flow.Active;
            if (_standalone) Debug.Log("[Interlude] Escena abierta suelta: recorriendo los interludios de prueba.");
            Begin(_standalone ? NarrativeData.TestOrder[0] : Flow.PendingInterlude);
        }

        ComicPlayer _comic;   // historieta de fin de noche (04-12-2026): va antes de las páginas de "afterN"

        /// <summary>"after3" → "noche3"; null si el interludio no es de fin de noche.</summary>
        static string ComicFor(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith("after")) return null;
            return int.TryParse(id.Substring(5), out int n) ? "noche" + n : null;
        }

        void Begin(string id)
        {
            _id = id;
            _player?.Exit();
            _player = null;
            string sec = ComicFor(id);
            if (sec != null && TestDir() == null && ComicPlayer.Has(sec)) { _comic = new ComicPlayer(sec, _audio, null); return; }
            BeginPages(id);
        }

        void BeginPages(string id)
        {
            var pages = NarrativeData.Get(id);
            if (pages == null || pages.Length == 0) { OnDone(); return; }
            _player = new InterludePlayer(pages, OnDone, "i_" + id, _audio, true);
            _player.Enter();
        }

        void OnDone()
        {
            _player?.Exit();
            if (_standalone)
            {
                _testIndex = (_testIndex + 1) % NarrativeData.TestOrder.Length;
                Begin(NarrativeData.TestOrder[_testIndex]);
                return;
            }
            if (_finished) return;
            _finished = true;
            _player = null;
            Flow.InterludeFinished();
        }

        // Prueba: -dfinterludio <carpeta> abre esta escena suelta (desde el menú) y graba el primer interludio (after1)
        // entero a 30 fps en <carpeta>/frames, con las voces en sonidos.txt (para encode.py); pasa de página solo y sale al acabar.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TestBoot()
        {
            if (TestDir() != null && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Interlude")
                UnityEngine.SceneManagement.SceneManager.LoadScene("Interlude");
        }

        static string TestDir()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfinterludio");
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        System.Collections.IEnumerator RecordTest(string dir)
        {
            string frames = System.IO.Path.Combine(dir, "frames");
            System.IO.Directory.CreateDirectory(frames);
            var sounds = new System.Text.StringBuilder();
            int n = 0;
            InterludePlayer.VoicePlayed = clip => sounds.Append(n).Append(";../Story/Voice/").Append(clip).Append(";1\n");
            Time.captureFramerate = 30;
            float idle = 0f;
            while (_testIndex == 0 && n < 30 * 240)
            {
                yield return new WaitForEndOfFrame();
                var tex = DeadFrequency.DFFpsLog.ShotTex();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(frames, "f" + n.ToString("0000") + ".jpg"), tex.EncodeToJPG(88));
                Destroy(tex);
                n++;
                idle = _player != null && _player.PageIdle ? idle + 1f / 30f : 0f;
                if (idle > 2.5f) { idle = 0f; _player.Advance(); }   // como un clic al terminar cada página
            }
            Time.captureFramerate = 0;
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "sonidos.txt"), sounds.ToString());
            Debug.Log("[Interlude] prueba grabada: " + n + " fotogramas");
            Application.Quit();
        }

        bool _recording;

        void Update()
        {
            string dir = _standalone ? TestDir() : null;
            if (dir != null && !_recording) { _recording = true; StartCoroutine(RecordTest(dir)); }
            if (_comic != null)
            {
                _comic.Update(Mathf.Min(0.1f, Time.unscaledDeltaTime));
                if (_comic.Done) { _comic = null; BeginPages(_id); }
                return;
            }
            if (_finished || _player == null) return;
            _player.Update(_recording ? Time.deltaTime : Mathf.Min(0.1f, Time.unscaledDeltaTime));   // grabando: 1/30 s exacto por fotograma
        }

        void OnDestroy() { _player?.Exit(); _comic?.Stop(); }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_comic != null) { GuiKit.BeginVirtual(); _comic.Draw(); return; }
            if (_player == null) return;
            GuiKit.BeginVirtual();
            _player.Draw();
            if (_standalone) StoryGui.Text("PRUEBA · " + _id, 40, 36, 14, StoryGui.Hex("#4d4a40"));
        }
    }
}
