// Vídeo de referencia de la noche 8 (31-12-2026, fran: «dame un pequeño vídeo de esto para ver la referencia»).
// -dfcabina -dfcabinavideo <carpeta>: graba a 30 fps, desde los ojos de Mikel, 1) el clic que pone la cinta en la consola y
// 2) el momento en que se para, en las puertas. El sonido es el del juego: AudioRenderer lo guarda en sonido.wav sin pasar
// por los altavoces. Luego lo monta herramientas\noche8_cinta_video.py.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DeadFrequency
{
    public class CabinaVideo : MonoBehaviour
    {
        string dir; int frames, clickAt = -1, stopAt = -1, cutAt;
        readonly List<float[]> sound = new List<float[]>();   // un trozo por fotograma guardado
        CabinaNight n;

        internal static bool Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfcabinavideo");
            if (i < 0 || i + 1 >= a.Length) return false;
            if (FindAnyObjectByType<CabinaVideo>() != null) return true;
            Input.ForceVirtual = true; Flow.TestNight(8);     // ratón virtual y partida sin guardar
            new GameObject("CabinaVideo").AddComponent<CabinaVideo>().dir = a[i + 1];
            return true;
        }

        float[] Audio()
        {
            int c = AudioRenderer.GetSampleCountForCaptureFrame() * Channels;
            var b = new Unity.Collections.NativeArray<float>(c, Unity.Collections.Allocator.Temp);
            AudioRenderer.Render(b); var r = b.ToArray(); b.Dispose(); return r;
        }
        static int Channels => AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : AudioSettings.speakerMode == AudioSpeakerMode.Mode5point1 ? 6 : AudioSettings.speakerMode == AudioSpeakerMode.Mode7point1 ? 8 : AudioSettings.speakerMode == AudioSpeakerMode.Quad ? 4 : 2;

        IEnumerator Frame(bool save)
        {
            yield return new WaitForEndOfFrame();
            float[] s = Audio();
            if (!save) yield break;
            var t = DFFpsLog.ShotTex(); File.WriteAllBytes(Path.Combine(dir, "frames", $"f{frames:0000}.jpg"), t.EncodeToJPG(92)); Destroy(t);
            sound.Add(s); frames++;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Path.Combine(dir, "frames"));
            foreach (var f in Directory.GetFiles(Path.Combine(dir, "frames"), "*.jpg")) File.Delete(f);
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 60f && (n == null || n.phase != CabinaNight.Phase.Static || LoadingScreen.Busy); ) { n = FindAnyObjectByType<CabinaNight>(); yield return null; }
            Input.VMouse(new Vector3(Screen.width * 0.5f, Screen.height * 0.4f));
            yield return new WaitForSeconds(5f);              // que termine la frase de Mikel
            Time.captureFramerate = 30;
            AudioRenderer.Start();
            var mudo = FindAnyObjectByType<DFTestMute>(); if (mudo != null) DestroyImmediate(mudo.gameObject);   // -dfmute: hasta aquí, en silencio
            AudioListener.pause = false; AudioListener.volume = 1f;  // desde aquí el sonido va al archivo, no a los altavoces
            for (int i = 0; i < 10; i++) yield return Frame(false);

            // 1 · el clic en la consola
            for (int i = 0; i < 45; i++) yield return Frame(true);
            Input.VMouse(n.MarkRect().center);
            for (int i = 0; i < 15; i++) yield return Frame(true);
            Input.VButton(0, true); clickAt = frames;
            for (int i = 0; i < 3; i++) yield return Frame(true);
            Input.VButton(0, false);
            for (int i = 0; i < 100; i++) yield return Frame(true);
            bool puesta = n.tapeOn;
            cutAt = frames;

            // 2 · las puertas: la cinta se para detrás de la última frase del Locutor
            n.SaltarAlFinal();
            for (int i = 0; i < 30 * 60 && !n.emitido.Contains("n8_em_16"); i++) yield return Frame(false);
            for (int i = 0; i < 30 * 20 && n.TapePlaying; i++) yield return Frame(true);
            stopAt = frames;
            for (int i = 0; i < 60; i++) yield return Frame(true);

            AudioListener.volume = 0f; AudioListener.pause = true; AudioRenderer.Stop(); Time.captureFramerate = 0;
            Wav(Path.Combine(dir, "sonido.wav"));
            File.WriteAllText(Path.Combine(dir, "estado.txt"), $"puesta={puesta}\nfotogramas={frames}\nclic={clickAt}\ncorte={cutAt}\nparada={stopAt}\ncanales={Channels}\nhz={AudioSettings.outputSampleRate}\n");
            Application.Quit();
        }

        void Wav(string path)
        {
            int ch = Channels, hz = AudioSettings.outputSampleRate, len = 0; foreach (var s in sound) len += s.Length;
            using var w = new BinaryWriter(File.Create(path));
            w.Write(0x46464952); w.Write(36 + len * 2); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16);
            w.Write((short)1); w.Write((short)ch); w.Write(hz); w.Write(hz * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16);
            w.Write(0x61746164); w.Write(len * 2);
            foreach (var s in sound) foreach (float v in s) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }
    }
}
