// Calentado de estados gráficos (PSO) para DirectX 12 (05-12-2026, fran: «que siempre como mínimo esté en 40 fps»).
// Los tirones de 25-180 ms la primera vez que se ve algo (abrir la radio, bajar el monitor, la cinta, el vídeo de la
// intro) eran el hilo de render creando estados de la tarjeta (PSO) en ese momento: la sonda DFGpuProbe los vio como
// GfxDeviceD3D12.ExecuteCommandList largo y la GPU esperando dentro de HDRenderPipelineRenderCamera.
// · Grabar: con -dfpsotrace <archivo> el juego apunta todos los estados que usa (GraphicsStateCollection.BeginTrace)
//   y al salir los guarda. Lo hace herramientas\grabar_pso.ps1 con cada prueba automática.
// · Usar: al arrancar se cargan todos los StreamingAssets/PSO/*.graphicsstate y se calientan en segundo plano
//   (WarmUp con un job), mientras se ve el menú o la pantalla de carga. -dfnopso lo desactiva (para comparar).
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadFrequency
{
    public class DFPsoWarm : MonoBehaviour
    {
        static DFPsoWarm inst;
        static GraphicsStateCollection trace;
        static string tracePath;
        public static int Warmed { get; private set; }
        public static bool Done { get; private set; }
        readonly List<(GraphicsStateCollection c, JobHandle h)> jobs = new List<(GraphicsStateCollection, JobHandle)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (inst != null) return;
            var a = Environment.GetCommandLineArgs();
            int ti = Array.IndexOf(a, "-dfpsotrace");
            var go = new GameObject("DFPsoWarm"); DontDestroyOnLoad(go);
            inst = go.AddComponent<DFPsoWarm>();
            if (ti >= 0 && ti + 1 < a.Length)
            {
                tracePath = a[ti + 1];
                trace = new GraphicsStateCollection();
                bool ok = trace.BeginTrace();
                Debug.Log("[PSO] grabando estados gráficos en " + tracePath + (ok ? "" : " (NO se pudo empezar)"));
                return;   // grabando no se calienta: se quiere apuntar todo lo que el juego crea
            }
            if (Array.IndexOf(a, "-dfnopso") >= 0) { Debug.Log("[PSO] sin calentar (-dfnopso)"); Done = true; return; }
            // en cada escena que se carga (sus shaders ya están en memoria); lo ya creado no cuesta casi nada
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (inst != null) inst.WarmAll(); };
        }

        void WarmAll()
        {
            string dir = Path.Combine(Application.streamingAssetsPath, "PSO");
            if (!Directory.Exists(dir)) { Debug.Log("[PSO] no hay estados grabados en " + dir); Done = true; return; }
            float t0 = Time.realtimeSinceStartup;
            Done = false; Warmed = 0;
            foreach (var j in jobs) j.h.Complete();
            jobs.Clear();
            foreach (var f in Directory.GetFiles(dir, "*.graphicsstate"))
            {
                try
                {
                    var c = new GraphicsStateCollection();
                    if (!c.LoadFromFile(f)) { Debug.Log("[PSO] no se pudo leer " + Path.GetFileName(f)); continue; }
                    if (c.graphicsDeviceType != SystemInfo.graphicsDeviceType) continue;   // grabado con otra API (DX11/Vulkan)
                    Warmed += c.totalGraphicsStateCount;
                    jobs.Add((c, c.WarmUp(default)));
                }
                catch (Exception e) { Debug.Log("[PSO] " + Path.GetFileName(f) + ": " + e.Message); }
            }
            Debug.Log($"[PSO] calentando {Warmed} estados de {jobs.Count} archivos ({(Time.realtimeSinceStartup - t0) * 1000f:F0} ms en lanzarlo)");
            startAt = Time.realtimeSinceStartup;
            if (jobs.Count == 0) Done = true;
        }
        float startAt;

        void Update()
        {
            if (Done || jobs.Count == 0) return;
            foreach (var j in jobs) if (!j.h.IsCompleted) return;
            foreach (var j in jobs) j.h.Complete();
            Done = true;
            Debug.Log($"[PSO] calentado terminado en {(Time.realtimeSinceStartup - startAt) * 1000f:F0} ms");
        }

        void OnApplicationQuit()
        {
            if (trace == null) return;
            trace.EndTrace();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(tracePath));
                bool ok = trace.SaveToFile(tracePath);
                Debug.Log($"[PSO] guardados {trace.totalGraphicsStateCount} estados ({trace.variantCount} variantes) en {tracePath} {(ok ? "" : "(FALLÓ)")}");
            }
            catch (Exception e) { Debug.Log("[PSO] no se pudo guardar: " + e.Message); }
        }
    }
}
