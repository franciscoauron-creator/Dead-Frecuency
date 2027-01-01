// Prueba -dfpanelpaseo <carpeta> (30-12-2026): en el paseo, el cuadro de cámaras de la oficina está donde en la noche, sin usarse
// ni hacer de cuadro de verdad (CamPanel.Current). Capturas en la noche 2 (sin corriente) y en la 4. No toca la partida guardada.
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class PanelPaseoTest : MonoBehaviour
    {
        string dir; readonly StringBuilder log = new StringBuilder(); int errores;

        internal static void Boot()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dfpanelpaseo");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<PanelPaseoTest>() != null) return;
            var g = new GameObject("PanelPaseoTest"); DontDestroyOnLoad(g);
            var t = g.AddComponent<PanelPaseoTest>(); t.dir = a[i + 1]; Directory.CreateDirectory(t.dir);
        }

        void Check(string n, bool b) { string l = (b ? "PASS  " : "FAIL  ") + n; log.AppendLine(l); Debug.Log("[PanelPaseo] " + l); }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { errores++; log.AppendLine("error: " + m); } };
            foreach (int night in new[] { 2, 4 })
            {
                Flow.Save.currentNight = night;   // solo en memoria
                DeformaTest.SinMenu();
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Flow.WalkScene);
                yield return new WaitForSecondsRealtime(2f);
                var p = CamPanel.Decorado;
                bool ok = p != null && p.DebugBuilt;
                Check("noche " + night + ": hay cuadro en el paseo", ok);
                if (!ok) continue;
                Vector3 at = p.DebugRoot.position;
                Check("en el mismo sitio que de noche " + at.ToString("F2"), Vector3.Distance(at, new Vector3(-0.16f, 1.15f, 1.41f)) < 0.03f);
                float off = p.DebugOffset(); Check("cada pulsador en su casilla (" + (off * 1000f).ToString("F1") + " mm)", off < 0.004f);
                Check("el tubo de abajo llega al suelo (acaba a " + p.DebugTubeEnd.ToString("0.00") + " m)", Mathf.Abs(p.DebugTubeEnd) < 0.08f);
                Check("es solo decorado", CamPanel.Current == null);
                var w = FindAnyObjectByType<FirstPersonWalker>();
                w.mouseSensitivity = 0f;
                yield return Foto(w, new Vector3(-0.16f, 0.05f, -0.1f), at, night + "_frente");
                yield return Foto(w, new Vector3(1.7f, 0.05f, -0.6f), at, night + "_lado");
            }
            Check("sin errores (" + errores + ")", errores == 0);
            log.AppendLine("errores/excepciones en el log: " + errores);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            Application.Quit();
        }

        IEnumerator Foto(FirstPersonWalker w, Vector3 pos, Vector3 look, string n)
        {
            var cc = w.GetComponent<CharacterController>(); cc.enabled = false;   // solo para moverlo de golpe
            w.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(StationFind.Flat(look - pos)));
            cc.enabled = true;
            yield return new WaitForSecondsRealtime(1.5f);
            yield return new WaitForEndOfFrame();
            var tex = DFFpsLog.ShotTex(); File.WriteAllBytes(Path.Combine(dir, n + ".jpg"), tex.EncodeToJPG(88)); Destroy(tex);
        }
    }
}
