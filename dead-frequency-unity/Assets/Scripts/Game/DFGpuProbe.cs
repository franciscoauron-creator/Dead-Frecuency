// Sonda de tirones (05-12-2026, fran: «que siempre como mínimo esté en 40 fps»; la sonda es solo para buscarlos).
// Solo en la versión de DESARROLLO (Build/WindowsDev, DFDevBuild) y con -dfgpuprobe. En cada fotograma lee:
//  - el tiempo de CPU de todos los marcadores del Profiler de Unity (ProfilerRecorder), y
//  - el tiempo de GPU y de CPU de cada paso de HDRP (ProfilingSampler de HDProfileId, como la ventana de depuración).
// Cuando un fotograma tarda más de 25 ms, unos fotogramas después (la GPU llega con retraso) apunta en el registro
// «[GPUPROBE]» los marcadores que más se han pasado de su media en esos fotogramas.
#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class DFGpuProbe : MonoBehaviour
    {
        const int Hist = 10;
        class Ch
        {
            public string name; public ProfilerRecorder rec; public ProfilingSampler ps; public bool gpu;
            public float[] h = new float[Hist]; public float avg = -1f;
        }
        readonly List<Ch> chans = new List<Ch>();
        static readonly System.Text.RegularExpressions.Regex Noise = new System.Text.RegularExpressions.Regex(
            @"Job|Wait|Idle|Present|Swap|Semaphore|Frame Time|Main Thread|Render Thread|PlayerLoop|Object\.Register|Object\.Unregister|Component\.SetGameObject|Object\.SetName|GfxResource\.|ReadValue|Sleep|Thread\.");
        int head; float last, sceneStart; int pendingFrame = -1; float pendingMs, pendingAt; int started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dfgpuprobe") < 0) return;
            var go = new GameObject("DFGpuProbe"); DontDestroyOnLoad(go);
            go.AddComponent<DFGpuProbe>();
        }

        void Start()
        {
            SceneManager.activeSceneChanged += (a, b) => { sceneStart = Time.realtimeSinceStartup; };
            sceneStart = Time.realtimeSinceStartup;
            // marcadores de CPU (todos los que miden tiempo)
            var hs = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(hs);
            foreach (var h in hs)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                if (Noise.IsMatch(d.Name)) continue;   // esperas, trabajos y totales: no dicen qué pasó
                try
                {
                    var r = new ProfilerRecorder(h, 1, ProfilerRecorderOptions.Default);
                    r.Start();
                    chans.Add(new Ch { name = d.Name, rec = r });
                }
                catch { }
            }
            int cpuN = chans.Count;
            // pasos de HDRP con su tiempo de GPU
            int gpuN = 0;
            try
            {
                var t = Type.GetType("UnityEngine.Rendering.HighDefinition.HDProfileId, Unity.RenderPipelines.HighDefinition.Runtime");
                MethodInfo get = null;
                foreach (var m in typeof(ProfilingSampler).GetMethods(BindingFlags.Public | BindingFlags.Static))
                    if (m.Name == "Get" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1) get = m;
                if (t != null && get != null)
                {
                    var g = get.MakeGenericMethod(t);
                    foreach (var v in Enum.GetValues(t))
                    {
                        var ps = g.Invoke(null, new[] { v }) as ProfilingSampler;
                        if (ps == null) continue;
                        ps.enableRecording = true;
                        chans.Add(new Ch { name = "HDRP " + ps.name, ps = ps, gpu = true });
                        gpuN++;
                    }
                }
            }
            catch (Exception e) { Debug.Log("[GPUPROBE] sin pasos de HDRP: " + e.Message); }
            Debug.Log($"[GPUPROBE] activa: {cpuN} marcadores de CPU, {gpuN} pasos de HDRP (GPU), recorder de GPU {(SystemInfo.supportsGpuRecorder ? "sí" : "no")}");
            last = Time.realtimeSinceStartup;
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup, dt = (now - last) * 1000f; last = now;
            started++;
            // apuntar los valores del fotograma anterior
            head = (head + 1) % Hist;
            foreach (var c in chans)
            {
                float v;
                if (c.ps != null) v = c.ps.gpuElapsedTime + 0f;   // ms
                else v = c.rec.Valid ? c.rec.LastValue * 1e-6f : 0f;
                if (c.ps != null && c.ps.gpuElapsedTime <= 0f) v = 0f;
                c.h[head] = v;
            }
            bool counting = now - sceneStart > 2f && started > 30 && Time.captureFramerate == 0;
            if (counting && dt > 25f && pendingFrame < 0) { pendingFrame = Time.frameCount; pendingMs = dt; pendingAt = now - sceneStart; }
            if (pendingFrame >= 0 && Time.frameCount >= pendingFrame + 6) { Report(); pendingFrame = -1; }
            else if (pendingFrame < 0)
                foreach (var c in chans) { float v = c.h[head]; c.avg = c.avg < 0f ? v : c.avg + (v - c.avg) * 0.05f; }
        }

        void Report()
        {
            var top = new List<(float ex, string s)>();
            foreach (var c in chans)
            {
                float mx = 0f; foreach (var v in c.h) mx = Mathf.Max(mx, v);
                float ex = mx - Mathf.Max(0f, c.avg);
                if (ex > 0.8f && mx < 5000f) top.Add((ex, $"{(c.gpu ? "GPU " : "")}{c.name} {mx:F1} ms (media {Mathf.Max(0f, c.avg):F1})"));
            }
            top.Sort((a, b) => b.ex.CompareTo(a.ex));
            var parts = new List<string>();
            for (int i = 0; i < Mathf.Min(16, top.Count); i++) parts.Add(top[i].s);
            Debug.Log($"[GPUPROBE] {SceneManager.GetActiveScene().name} tirón {pendingMs:F0} ms a los {pendingAt:F1} s: " + string.Join(" | ", parts));
        }

        void OnDestroy() { foreach (var c in chans) if (c.ps == null) c.rec.Dispose(); }
    }
}
#endif
