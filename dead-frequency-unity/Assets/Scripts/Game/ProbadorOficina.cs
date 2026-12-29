// Probador, parte de la oficina (29-12-2026): clics de verdad en el monitor de cámaras y la llegada andando tras la intro.
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public partial class Probador
    {
        /// <summary>El botón BAJAR MONITOR, con el puntero y el clic pasando por todo el juego (la prueba «mandos» llama a la
        /// función del botón y por eso no vio que el mismo clic volvía a subir el monitor).</summary>
        IEnumerator MonitorClicks()
        {
            NightInMemory(1);
            Flow.StartNight();
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 60f && !(Night.Office is OfficeController)) yield return null;
            Mouse(new Vector2(GuiKit.W / 2f, GuiKit.H / 2f));   // en un borde, la vista gira y la tele sale de la pantalla
            yield return WaitReal(6f);
            var office = Night.Office as OfficeController;
            var cctv = FindAnyObjectByType<CctvController>();
            Check("arranca la oficina", office != null && cctv != null);
            if (office == null || cctv == null) yield break;
            Debug.Log($"[Probador] puesto: ojo {office.EyePosition:F3}, cámara {office.ViewCamera.transform.position:F3} {office.ViewCamera.transform.eulerAngles:F1} campo {office.ViewCamera.fieldOfView:F0}");
            int ok = 0; const int N = 6;
            for (int i = 0; i < N; i++)
            {
                Transform tv = StationFind.Find("tv_screen");
                Vector3 px = Vector3.zero;
                for (float w = Time.time + 6f; Time.time < w && tv != null && !OnScreen(office.ViewCamera, tv.GetComponent<Renderer>().bounds.center, out px);)
                {   // girar hacia la tele, como haría cualquiera
                    float side = Vector3.Dot(office.ViewCamera.transform.right, tv.GetComponent<Renderer>().bounds.center - office.ViewCamera.transform.position);
                    Mouse(new Vector2(side > 0f ? GuiKit.W - 20f : 20f, GuiKit.H / 2f)); yield return null;
                }
                if (tv == null || !OnScreen(office.ViewCamera, tv.GetComponent<Renderer>().bounds.center, out px)) { Check("la tele está a la vista", false); yield break; }
                Input.VMouse(px); yield return ClickHere();
                yield return WaitGame(1.2f);
                if (!office.CamerasUp) { Check("un clic en la tele abre las cámaras", false); yield break; }
                if (i == 0) yield return Photo("monitor_abierto");
                Vector2 b = cctv.LowerButtonScreenPoint;
                Input.VMouse(b + new Vector2((i % 3 - 1) * 60f, 0f)); yield return ClickHere();
                if (i >= 3) yield return ClickHere();   // con doble clic tampoco se vuelve a subir
                yield return WaitGame(1.2f);
                if (!office.CamerasUp && office.TabletRaise <= 0f) ok++;
                else { office.SetTablet(false); yield return WaitGame(1.2f); }
                if (i == 0) yield return Photo("monitor_cerrado");
            }
            Check($"BAJAR MONITOR cierra las cámaras con un clic de verdad ({ok} de {N})", ok == N);
        }

        /// <summary>Desde donde acaba la película, andando hasta la oficina.</summary>
        IEnumerator ArrivalWalk(bool film)
        {
            NightInMemory(1);
            LlegadaOficina ll = null;
            float t = Time.realtimeSinceStartup;
            if (film)
            {
                Flow.StartNightWithStory();
                yield return null; yield return null;
                Check("la partida nueva empieza por la intro", SceneManager.GetActiveScene().name == Flow.IntroScene);
                var intro = FindAnyObjectByType<IntroDirector>();
                bool shot = false; float lastV = 0f;
                while (intro != null && SceneManager.GetActiveScene().name == Flow.IntroScene && Time.realtimeSinceStartup - t < 200f)
                {
                    lastV = Mathf.Max(lastV, Get<float>(intro, "_v"));
                    if (Str(intro, "_phase") == "Hold") { yield return WaitReal(1f); Mouse(new Vector2(640f, 360f)); yield return ClickHere(); yield return WaitReal(1f); }
                    if (!shot && lastV > 88.5f) { shot = true; yield return Photo("0_final_pelicula"); }
                    yield return null;
                }
                Check($"la película llega al final ({lastV:F0} s)", lastV > 88f);
                t = Time.realtimeSinceStartup;
            }
            else Flow.StartArrival();
            while (Time.realtimeSinceStartup - t < 60f && (ll = FindAnyObjectByType<LlegadaOficina>()) == null) yield return null;
            Check("tras la intro se empieza en el vestíbulo, no en la oficina", ll != null && SceneManager.GetActiveScene().name == Flow.WalkScene);
            if (ll == null) yield break;
            yield return WaitReal(0.5f);
            walker = ll.Walker;
            Vector3 d = StationFind.Flat(walker.transform.position - LlegadaOficina.FilmEye);
            Check($"empieza donde acaba la película (a {d.magnitude:F2} m)", d.magnitude < 0.15f);
            yield return WaitReal(3.5f);
            yield return Photo("1_empieza");
            BuildGrid(walker.transform.position);
            abortWalk = () => ll == null || ll.Arrived;
            walked = 0f; float t0 = Time.time;
            Vector3[] stops = { new Vector3(-8.44f, 0f, 14.67f), new Vector3(-8.24f, 0f, 8f), new Vector3(-8.24f, 0f, 0.4f), new Vector3(-4.6f, 0f, -0.95f), new Vector3(-1.6f, 0f, -0.95f) };
            for (int i = 0; i < stops.Length && !abortWalk(); i++) { yield return WalkTo(NearestReach(stops[i]), false); yield return Photo("2_camino" + (i + 1)); }
            abortWalk = null;
            Check($"se llega andando a la oficina ({walked:F0} m, {Time.time - t0:F0} s, {stuckCount} atascos)", (ll == null || ll.Arrived) && stuckCount == 0 && teleports == 0);
            yield return WaitGame(1.9f);
            yield return Photo("3_se_sienta");
            t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 60f && !(SceneManager.GetActiveScene().name == Flow.NightScene && Night.Office is OfficeController)) yield return null;
            yield return WaitReal(3f);
            Check("al entrar en la oficina empieza la noche 1", SceneManager.GetActiveScene().name == Flow.NightScene && Flow.CurrentNight == 1 && Night.Office is OfficeController);
            yield return Photo("4_noche");
        }
    }
}
