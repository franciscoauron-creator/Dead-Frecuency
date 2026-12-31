// Charla por el walkie en las noches 3D (29-12-2026, historia nueva; textos en Dialogos.md): frases que pasan solas y, al
// final, respuestas que se eligen con clic. La usan ControlNight (6), SalaControlNight (8) y AntenaNight (9).
// Espera mientras haya una amenaza encima (busy): R. nunca tapa un aviso. Voces: Resources/Audio/voice/<id>_<línea> y
// <id>_c<opción>_<línea>; sin audio, la frase dura lo que se tarda en leerla.
using System;
using UnityEngine;

namespace DeadFrequency
{
    public class StoryTalk
    {
        public class Option
        {
            public string Label;
            public string[] Reply;
            public Option(string label, params string[] reply) { Label = label; Reply = reply; }
        }

        const float ChoiceTime = 25f;
        readonly string id;
        readonly string[] lines;
        readonly Option[] options;
        readonly Action<string, float> say;
        readonly AudioSource src;
        string[] current;
        string prefix;
        int next;
        float wait;
        bool replying;
        public bool Choosing { get; private set; }
        public bool Done { get; private set; }

        public StoryTalk(GameObject host, string id, float delay, Action<string, float> say, string[] lines, params Option[] options)
        {
            this.id = id; this.say = say; this.lines = lines; this.options = options;
            src = StationFind.MakeSource(host, 0f, false);
            current = lines; prefix = id + "_"; wait = delay;
        }

        /// <summary>Suena la voz grabada de una frase, si existe. Devuelve lo que dura (0 si no hay).</summary>
        public static float Voice(AudioSource src, string voiceId)
        {
            AudioClip c = Night.Clip("voice/" + voiceId);
            if (c == null || src == null) return 0f;
            StationFind.PlayOneShot(src, c, Mathf.Clamp01(1.1f * GameSettings.Voices));
            return c.length;
        }

        /// <summary>Lo que debe durar una frase en pantalla.</summary>
        public static float Seconds(string text, float voice) => Mathf.Max(voice + 0.5f, text.Length / 15f + 1.5f);

        public void Tick(float dt, bool busy)
        {
            if (Done) return;
            if (busy && Choosing) return;   // con una amenaza encima no corre el tiempo de contestar
            if (wait > 0f) { wait -= dt; return; }
            if (busy) return;
            if (Choosing) { Done = true; Choosing = false; return; }   // se acabó el tiempo de contestar
            if (next < current.Length)
            {
                string t = current[next];
                wait = Seconds(t, Voice(src, prefix + next));
                say(t, wait);
                next++;
                return;
            }
            if (!replying && options != null && options.Length > 0) { Choosing = true; wait = ChoiceTime; return; }
            Done = true;
        }

        static Rect OptRect(int i) => new Rect(GuiKit.Right - 420f, GuiKit.Top + 392f + i * 44f, 330f, 38f);

        /// <summary>Clic en una respuesta. Devuelve true si lo ha usado.</summary>
        public bool Click(Vector2 m)
        {
            if (!Choosing) return false;
            for (int i = 0; i < options.Length; i++)
                if (OptRect(i).Contains(m)) { Choose(i); return true; }
            return false;
        }

        public void Choose(int i)
        {
            Choosing = false; replying = true; wait = 0f; next = 0;
            current = options[i].Reply; prefix = id + "_c" + i + "_";
            if (current.Length == 0) Done = true;
        }

        public void Stop() { Done = true; Choosing = false; src.Stop(); }

        /// <summary>Pruebas: dice todas las frases seguidas hasta las respuestas (o el final).</summary>
        public bool TestRun() { for (int i = 0; i < 60 && !Choosing && !Done; i++) Tick(99f, false); return Choosing; }
        public static Vector2 TestOption(int i) => OptRect(i).center;

        /// <summary>Respuestas en pantalla (tras GuiKit.BeginVirtual, en Repaint).</summary>
        public void Draw()
        {
            if (!Choosing) return;
            for (int i = 0; i < options.Length; i++) GuiKit.MinimalButton(OptRect(i), options[i].Label, 15, OptRect(i).Contains(GuiKit.Mouse));
        }
    }
}
