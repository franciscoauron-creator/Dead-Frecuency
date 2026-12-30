// Prueba -dfacecho <carpeta> (30-12-2026): en el paseo, desde varios sitios, cada personaje se asoma, se le mira y huye; en la mitad
// de los casos se le persigue corriendo. Comprueba que no sale ni desaparece a la vista, que corre de verdad, que en la noche 2 no
// hay ninguno y que al empezar la noche se retiran. Con -dfmitad 1 o 2, medio mapa cada una; 3 = la noche 3 de verdad, sin forzar nada. Capturas de cada asomo y de cada carrera. No toca la partida guardada.
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class AcechoTest : MonoBehaviour
    {
        string dir; readonly StringBuilder log = new StringBuilder(); int errores;

        internal static void Boot()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dfacecho");
            if (i < 0 || i + 1 >= a.Length) return;
            var g = new GameObject("AcechoTest"); DontDestroyOnLoad(g);
            var t = g.AddComponent<AcechoTest>(); t.dir = a[i + 1]; Directory.CreateDirectory(t.dir);
        }

        void Check(string n, bool b) { string l = (b ? "PASS  " : "FAIL  ") + n; log.AppendLine(l); Debug.Log("[Acecho] " + l); }

        IEnumerator Carga(int night)
        {
            DeformaTest.SinMenu();            // que un clic en el menú no se cuele
            Flow.Save.currentNight = night;   // solo en memoria
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Flow.WalkScene);
            yield return new WaitForSecondsRealtime(1f);
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { errores++; log.AppendLine("error: " + m); } };
            AcechoPaseo.Manual = true;
            var a = Environment.GetCommandLineArgs(); int im = Array.IndexOf(a, "-dfmitad"), mitad = 0;
            if (im >= 0 && im + 1 < a.Length) int.TryParse(a[im + 1], out mitad);
            if (mitad == 3) { yield return Real(); Fin(); yield break; }
            if (mitad != 2)
            {
            yield return Carga(2);
            Check("noche 2: no acecha nadie", FindAnyObjectByType<AcechoPaseo>() == null);
            yield return Carga(3);
            yield return Espera();
            var a3 = FindAnyObjectByType<AcechoPaseo>();
            Check("noche 3: Locutor y Kila", a3 != null && a3.Cuantos == 2);
            }
            yield return Carga(4);
            yield return Espera();
            var ac = FindAnyObjectByType<AcechoPaseo>();
            Check("noche 4: los tres", ac != null && ac.Cuantos == 3);
            if (ac != null)
            {
                Check("marcos de puertas encontrados (" + ac.Marcos + ")", ac.Marcos >= 8);
                Check("suelo medido (" + ac.Celdas + " celdas)", ac.Celdas > 2500);
                var w = FindAnyObjectByType<FirstPersonWalker>(); var cc = w.GetComponent<CharacterController>();
                w.mouseSensitivity = 0f;
                string[] sitios = { "vestibulo_s", "vestibulo", "vestibulo_n", "vestibulo_ne", "pasillo_e_s", "pasillo_e_n", "pasillo_o_n", "pasillo_o_c", "pasillo_o_s", "control_puerta", "estudio_e", "estudio_entrada", "estudio_butacas", "antena" };
                int salen = 0, enMarco = 0, bien = 0, n = 0, num = 0, giros = 0, peorGiro = 0; bool pendiente = false;
                foreach (string s in sitios)
                {
                    if (mitad != 0 && num++ / 7 != mitad - 1) continue;
                    Transform sp = StationFind.Find("Spawn_" + s);
                    if (sp == null) { log.AppendLine("(sin " + s + ")"); continue; }
                    bool ok = false; int who = n % 3; bool sigue = n % 3 == 1, gira = n % 3 == 2 || pendiente; if (gira) sigue = false; n++;
                    for (int k = 0; k < 8 && !ok; k++)
                    {
                        cc.enabled = false; w.transform.SetPositionAndRotation(sp.position + Vector3.up * 0.05f, Quaternion.Euler(0f, k * 45f, 0f)); cc.enabled = true;
                        yield return new WaitForSeconds(0.4f);
                        int antes = AcechoPaseo.Asomados;
                        ac.StartCoroutine(ac.Uno(who)); yield return null;
                        while (ac.Ocupado && AcechoPaseo.Asomados == antes) yield return null;
                        if (AcechoPaseo.Asomados == antes) continue;
                        ok = true; salen++; if (ac.EnElMarco) enMarco++; string mc = ac.MarcoActual;
                        string id = s + "_" + who + (sigue ? "_sigue" : gira ? "_gira" : "");
                        float t0 = Time.time, tr = -1f, dist = Vector3.Distance(w.transform.position, ac.ActualPos); int fotos = 0; bool foto = false;
                        while (ac.Ocupado && Time.time - t0 < 45f)
                        {
                            Vector3 d = StationFind.Flat(ac.ActualPos - w.transform.position);
                            if (d.sqrMagnitude > 0.01f && ac.Actual != null) w.transform.rotation = Quaternion.RotateTowards(w.transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 220f);
                            if (!foto && ac.Asomado && ac.ActualALaVista)
                            {
                                foto = true; yield return new WaitForSeconds(0.55f); yield return Foto(id + "_asoma");
                                if (gira && ac.Actual != null && ac.Actual.activeSelf)
                                {
                                    // Mira a otro lado: tiene que haber desaparecido en el acto, y no volver al mirar otra vez.
                                    var mu = ac.Actual; giros++; int f = 0;
                                    w.transform.Rotate(0f, 180f, 0f);
                                    while (mu.activeSelf && f < 60) { yield return null; f++; }
                                    peorGiro = Mathf.Max(peorGiro, f); w.transform.Rotate(0f, 180f, 0f);
                                    yield return null; if (mu.activeSelf) peorGiro = 99;
                                }
                            }
                            if (ac.Huyendo)
                            {
                                if (tr < 0f) tr = Time.time;
                                if (sigue) cc.Move(d.normalized * 2.9f * Time.deltaTime);
                                if (fotos < 3 && Time.time - tr > 0.35f + fotos * 0.4f) { fotos++; if (ac.ActualALaVista) yield return Foto(id + "_corre" + fotos); }
                            }
                            yield return null;
                        }
                        pendiente = gira && !foto;   // no dio tiempo a mirar a otro lado: en el siguiente
                        if (AcechoPaseo.UltimoFin == "tapado" || AcechoPaseo.UltimoFin == "perdido de vista") bien++;
                        log.AppendLine($"{id}: a {dist:F1} m, giro {k * 45}, puerta {mc}, visto={foto}, fin={AcechoPaseo.UltimoFin}, {Time.time - t0:F1} s");
                    }
                    if (!ok) log.AppendLine(s + ": ninguna puerta a la vista");
                }
                Check($"se asoman en casi todos los sitios ({salen} de {n})", salen >= n * 3 / 4);
                Check($"siempre en el marco de una puerta ({enMarco} de {salen})", enMarco == salen);
                Check($"huyen por el otro lado de la puerta ({AcechoPaseo.Cruces} fotogramas por el tuyo)", AcechoPaseo.Cruces == 0);
                Check($"se les llega a ver ({AcechoPaseo.Vistos})", AcechoPaseo.Vistos >= salen * 2 / 3);
                Check($"todos acaban fuera de la vista ({bien} de {salen}; echaron a correr {AcechoPaseo.Huidas})", bien == salen && AcechoPaseo.Huidas >= salen - giros - 2);
                Check($"al mirar a otro lado desaparecen al momento ({giros} veces, {peorGiro} fotogramas como mucho)", giros > 0 && peorGiro <= 2);
                Check("ninguno desaparece a la vista (" + AcechoPaseo.Esfumados + ")", AcechoPaseo.Esfumados == 0);
                Check($"corren más que tú ({AcechoPaseo.MaxVel:F1} m/s)", AcechoPaseo.MaxVel > 3.3f && AcechoPaseo.MaxVel < 7f);
                Check($"sin saltos (paso más largo {Marcha.MaxJump:F2} m)", Marcha.MaxJump < 0.5f);
                w.enabled = false; yield return new WaitForSeconds(0.3f);
                Check("al empezar la noche se retiran", FindAnyObjectByType<AcechoPaseo>() == null);
            }
            Fin();
        }

        /// <summary>La noche 3 tal como se juega: camino del archivo, sale uno él solo, y al entrar en el archivo se acaba.</summary>
        IEnumerator Real()
        {
            AcechoPaseo.Manual = false;
            DeformaTest.SinMenu(); Flow.Save.currentNight = 3; Flow.StartNight();   // solo en memoria
            yield return Espera();
            var ac = FindAnyObjectByType<AcechoPaseo>(); var w = FindAnyObjectByType<FirstPersonWalker>();
            Check("noche 3 de verdad: preparado y con la noche en marcha", ac != null && FindAnyObjectByType<ArchivoNight>() != null);
            if (ac == null || w == null) yield break;
            w.mouseSensitivity = 0f;
            float t0 = Time.time; bool foto = false;
            while (AcechoPaseo.Huidas == 0 && Time.time - t0 < 60f)
            {
                if (ac.Actual != null) { Vector3 d = StationFind.Flat(ac.ActualPos - w.transform.position); w.transform.rotation = Quaternion.RotateTowards(w.transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 90f); }
                if (!foto && ac.Asomado && ac.ActualALaVista) { foto = true; yield return new WaitForSeconds(0.5f); yield return Foto("real_asoma"); }
                yield return null;
            }
            Check($"sale uno solo a los {Time.time - t0:F0} s, y huye", AcechoPaseo.Asomados >= 1 && AcechoPaseo.Huidas >= 1);
            while (ac != null && ac.Ocupado) yield return null;
            Check("no desaparece a la vista", AcechoPaseo.Esfumados == 0);
            var cc = w.GetComponent<CharacterController>();
            cc.enabled = false; w.transform.position = new Vector3(0f, 0.05f, 17f); cc.enabled = true;
            yield return new WaitForSeconds(1f);
            Check("al entrar en el archivo se retiran", !w.enabled && FindAnyObjectByType<AcechoPaseo>() == null);
        }

        void Fin()
        {
            Check("sin errores (" + errores + ")", errores == 0);
            log.AppendLine("errores/excepciones en el log: " + errores);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            Application.Quit();
        }

        IEnumerator Espera()
        {
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f) { var a = FindAnyObjectByType<AcechoPaseo>(); if (a != null && a.Listo) yield break; yield return null; }
        }

        IEnumerator Foto(string n)
        {
            if (Application.isBatchMode) yield break;   // sin tarjeta gráfica (-Extra -batchmode,-nographics) no hay fotos
            yield return new WaitForEndOfFrame();
            var tex = DFFpsLog.ShotTex(); File.WriteAllBytes(Path.Combine(dir, n + ".jpg"), tex.EncodeToJPG(88)); Destroy(tex);
        }
    }
}
