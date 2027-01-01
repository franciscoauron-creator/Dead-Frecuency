// Libreta de Mikel (02-12-2026). Pedido de fran: la libreta está SIEMPRE disponible y se abre con la tecla T (excepción
// aprobada a «solo ratón»; el resto de la noche sigue solo con ratón). En ella el jugador APUNTA A MANO, con el teclado,
// lo que quiera; en especial los códigos que canta el Coro (p. ej. «baja 612»). Esos apuntes se usan al final: el
// panel del Estudio A solo abre («El sótano») si en la libreta están 612, 873 y 1404 en ese orden (HasCodesInOrder).
// También se abre con un clic en la tablilla de la mesa (OfficeClicks, mando «Libreta»).
// Se cierra con T, con clic derecho o con un clic fuera de la página. Lo escrito se guarda aparte de la partida
// (PlayerPrefs «deadfrequency.libreta.v1»; las pruebas automáticas no lo tocan).
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class CodeNotebook : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            bool night = FindAnyObjectByType<OfficeController>() != null
                         || ControlNight.ShouldRun() || SalaControlNight.ShouldRun() || AntenaNight.ShouldRun() || ArchivoNight.ShouldRun();
            if (!night || FindAnyObjectByType<CodeNotebook>() != null) return;
            new GameObject("CodeNotebook").AddComponent<CodeNotebook>();
        }

        const string Key = "deadfrequency.libreta.v1";
        const int MaxChars = 600;
        static CodeNotebook instance;
        static string text;            // lo escrito (líneas separadas por \n)
        public static bool IsOpen => instance != null && instance.open;
        bool open;
        float openedAt;

        public static string Text { get { Load(); return text; } }

        static void Load()
        {
            if (text != null) return;
            text = "";
            if (AutoShot.Active || Input.Virtual) return;
            try { text = PlayerPrefs.GetString(Key, ""); } catch { text = ""; }
        }

        static void Save()
        {
            if (AutoShot.Active || Input.Virtual) return;   // las pruebas no tocan lo apuntado
            try { PlayerPrefs.SetString(Key, text); PlayerPrefs.Save(); } catch { }
        }

        // El diario de R. (noche 8): una pestaña aparte. No es parte de lo apuntado, así que no cuenta para los tres números.
        bool diario; int hoja;
        static Rect Pestana(int i) => new Rect(Page.x + 58f + i * 176f, Page.y + 16f, 168f, 28f);
        static Rect Hoja(int i) => new Rect(i == 0 ? Page.x + 66f : Page.xMax - 166f, Page.yMax - 48f, 146f, 30f);

        void Awake() { instance = this; Load(); }
        void OnDestroy() { if (instance == this) instance = null; }

        public static void Toggle()
        {
            if (instance == null) return;
            instance.open = !instance.open;
            instance.openedAt = Time.unscaledTime;
            AmbienceController.PlayClick(0.8f);
            if (!instance.open) Save();
        }

        public static void Close() { if (instance != null && instance.open) { instance.open = false; Save(); } }

        /// <summary>Antes la libreta se escribía sola; desde el 02-12 la escribe el jugador. Se deja por compatibilidad.</summary>
        public static void Wrote(string flag) { }

        /// <summary>Números apuntados en la libreta (en el orden escrito).</summary>
        public static System.Collections.Generic.List<string> Numbers(string s)
        {
            var list = new System.Collections.Generic.List<string>();
            var cur = new StringBuilder();
            foreach (char ch in (s ?? "") + " ")
            {
                if (char.IsDigit(ch)) cur.Append(ch);
                else if (cur.Length > 0) { list.Add(cur.ToString()); cur.Clear(); }
            }
            return list;
        }

        /// <summary>¿Están 612, 873 y 1404 apuntados, en ese orden (puede haber otras cosas en medio)?</summary>
        public static bool HasCodesInOrder(string s)
        {
            string[] want = { "612", "873", "1404" };
            int k = 0;
            foreach (string n in Numbers(s)) if (k < want.Length && n == want[k]) k++;
            return k == want.Length;
        }

        /// <summary>Solo pruebas: escribe como si se tecleara (\b borra, \n salta de línea).</summary>
        public static void DebugType(string s) { foreach (char ch in s) TypeChar(ch); }

        static void TypeChar(char ch)
        {
            Load();
            if (ch == '\b') { if (text.Length > 0) text = text.Substring(0, text.Length - 1); return; }
            if (ch == '\n' || ch == '\r') { if (text.Length < MaxChars) text += "\n"; return; }
            if (char.IsControl(ch) || text.Length >= MaxChars) return;
            text += ch;
        }

        void Update()
        {
            if (PauseMenu.Paused) return;
            var office = Night.Office as OfficeController;
            if (open && office != null && (office.Locked || office.IsDisabled)) { Close(); return; }
            // T abre y cierra (la única tecla de la noche, aprobada por fran). Con la libreta abierta, la T se escribe.
            if (!open && Input.GetKeyDown(KeyCode.T)) { if (!KilaBosque.SinLibreta) Toggle(); return; }
            if (!open) return;
            if (Time.unscaledTime - openedAt < 0.1f) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { Toggle(); return; }
            if (Input.GetMouseButtonDown(0) && !Page.Contains(GuiKit.Mouse)) { Toggle(); return; }
            if (!SalaControlNight.TieneDiario) diario = false;
            else if (Input.GetMouseButtonDown(0))
            {
                Vector2 m = GuiKit.Mouse;
                for (int i = 0; i < 2; i++) if (Pestana(i).Contains(m) && diario != (i == 1)) { diario = i == 1; AmbienceController.PlayClick(0.6f); return; }
                if (diario) for (int i = 0; i < 2; i++) if (Hoja(i).Contains(m)) { int h = Mathf.Clamp(hoja + (i == 0 ? -1 : 1), 0, Kilos.PaginasDiario().Length - 1); if (h != hoja) { hoja = h; AmbienceController.PlayClick(0.6f); } return; }
            }
            if (diario) { if (Input.GetKeyDown(KeyCode.T)) Toggle(); return; }
            foreach (char ch in Input.inputString) TypeChar(ch);
        }

        static Rect Page => new Rect(GuiKit.W / 2f - 230f, GuiKit.H / 2f - 260f, 460f, 520f);

        void PintaDiario(Rect page, Color ink)
        {
            var p = Kilos.PaginasDiario(); hoja = Mathf.Clamp(hoja, 0, p.Length - 1);
            GuiKit.Fill(new Rect(page.x + 20f, page.y + 52f, page.width - 40f, page.height - 72f), GuiKit.Hex("#e6e2d2"));   // la hoja impresa, pegada encima
            var st = new GUIStyle(GuiKit.Style(17, false, TextAnchor.UpperLeft, true)) { richText = false }; st.normal.textColor = GuiKit.Hex("#23282a");
            GUI.Label(new Rect(page.x + 40f, page.y + 70f, page.width - 80f, page.height - 136f), p[hoja], st);
            for (int i = 0; i < 2; i++) if (i == 0 ? hoja > 0 : hoja < p.Length - 1) GuiKit.Text(i == 0 ? "< anterior" : "siguiente >", Hoja(i).center.x, Hoja(i).y + 5f, 17, ink, 1, Hoja(i).Contains(GuiKit.Mouse), false);
            GuiKit.Text((hoja + 1) + " / " + p.Length, page.center.x, page.yMax - 43f, 15, GuiKit.Hex("#23324a", 0.7f), 1, false, false);
        }

        void OnGUI()
        {
            if (!open || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            GUI.depth = -40;   // por encima de la cinta y de los avisos
            GuiKit.Fill(new Rect(GuiKit.Left, GuiKit.Top, GuiKit.W, GuiKit.H), new Color(0f, 0f, 0f, 0.45f));
            Rect page = Page;
            GuiKit.Fill(new Rect(page.x + 6, page.y + 8, page.width, page.height), new Color(0f, 0f, 0f, 0.5f));
            GuiKit.Fill(page, GuiKit.Hex("#d8cfb4"));
            GuiKit.Fill(new Rect(page.center.x - 60f, page.y - 14, 120, 30), GuiKit.Hex("#6b655c"));   // pinza
            Color rule = GuiKit.Hex("#9fb0c0", 0.6f), ink = GuiKit.Hex("#23324a");
            for (float y = page.y + 70; y < page.yMax - 20; y += 34f) GuiKit.Fill(new Rect(page.x + 20, y, page.width - 40, 1f), rule);
            GuiKit.Fill(new Rect(page.x + 58, page.y + 40, 1f, page.height - 60), GuiKit.Hex("#c06060", 0.5f));
            if (SalaControlNight.TieneDiario)
                for (int i = 0; i < 2; i++) { bool on = diario == (i == 1); GuiKit.Fill(Pestana(i), on ? GuiKit.Hex("#c4b892") : GuiKit.Hex("#8f866c", 0.55f)); GuiKit.Text(i == 0 ? "APUNTES" : "DIARIO DE R.", Pestana(i).center.x, Pestana(i).y + 9f, 15, ink, 1, on, false); }
            if (diario) { PintaDiario(page, ink); return; }
            string[] lines = (text ?? "").Split('\n');
            int first = Mathf.Max(0, lines.Length - 13);
            for (int i = first; i < lines.Length; i++)
            {
                string l = lines[i];
                if (i == lines.Length - 1 && Mathf.FloorToInt(Time.time * 2f) % 2 == 0) l += "|";
                GuiKit.Text(l, page.x + 72, page.y + 66 + 34f * (i - first + 1) - 8f, 22, ink, 0, false, false);
            }
        }
    }
}
